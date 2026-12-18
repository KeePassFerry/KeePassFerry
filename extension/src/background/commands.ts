import { Command } from "./Command";
import { Action } from "../common/Action";
import { FerryLog } from "../common/Logger";
import { ferry } from "./KF";
import { Entry } from "../common/model/Entry";
import { startFieldSave, startSelectionSave } from "./selectionSave";
import { readOtpQrOnRequest } from "./otpSetup";
import { fieldHasValue } from "../common/secrets";

/*
Kontextmenü je passendem Eintrag: "Anmeldung ausfüllen" (wie bisher) und, bei Rechtsklick in ein Eingabefeld,
einzelne Werte gezielt in genau dieses Feld einfügen: Benutzername, Passwort, Einmalcode und eigene Felder des
Eintrags. Das Menü muss vor dem Rechtsklick stehen: es wird sofort mit den bekannten Feldnamen aufgebaut, die
Namen eigener Felder werden danach im Hintergrund geholt und das Menü bei Änderungen neu aufgebaut. Es enthält nur
Feldnamen, Werte eigener Felder, Passwörter (#56) und Codes werden erst beim Klick aus KeePass geholt.
*/

type MenuAction =
    | { kind: "login"; frameId: number; index: number }
    | { kind: "value"; value: string }
    | { kind: "otp" | "custom" | "password"; uuid: string; dbFileName: string; name?: string };

const ALL_CONTEXTS = ["editable", "frame", "image", "link", "page", "password", "selection"];
const PAGES = ["http://*/*", "https://*/*"];
const EXTRAS_REFRESH_MS = 10 * 1000;
const ADD_SELECTION_ID = "kf-add-selection";
const ADD_FIELD_ID = "kf-add-field";
const READ_QR_ID = "kf-read-qr";

export class KFCommands {
    private contextMenuUpdateLock = false;
    private contextMenuUpdatePending = false;
    private menuActions = new Map<string, MenuAction>();
    private extrasCache = new Map<string, { at: number; names: string[] }>();
    private scheduledUpdate: ReturnType<typeof setTimeout> = null;
    // Treffer der Tab-Adresse, wenn die Seite selbst keine meldet (kein Anmeldeformular, z. B. nur ein Suchfeld)
    private tabUrlEntries = new Map<number, { url: string; at: number; entries: Entry[] }>();
    private tabUrlLookups = new Set<number>();

    public init() {
        chrome.commands.onCommand.addListener(command => {
            const store = ferry.store;
            switch (command) {
                case Command.DetectForms:
                    if (store.state.connected && store.state.ActiveKeePassDatabaseIndex >= 0) {
                        ferry.tabStates
                            .get(ferry.foregroundTabId)
                            .framePorts.forEach(port => {
                                port.postMessage({
                                    action: Action.DetectForms
                                });
                            }, this);
                    }
                    break;
                case Command.PrimaryAction:
                    if (store.state.ActiveKeePassDatabaseIndex < 0) {
                        ferry.loginToPasswordManager();
                    } else {
                        ferry.tabStates
                            .get(ferry.foregroundTabId)
                            .framePorts.forEach(port => {
                                port.postMessage({ action: Action.Primary });
                            }, this);
                    }
                    break;
                case Command.GeneratePassword:
                    ferry.initiatePasswordGeneration();
                    break;
            }
        });

        chrome.contextMenus.onClicked.addListener((info, tab) => {
            const id = info.menuItemId as string;
            const store = ferry.store;
            switch (id) {
                case Command.DetectForms:
                    if (store.state.connected && store.state.ActiveKeePassDatabaseIndex >= 0) {
                        ferry.tabStates
                            .get(ferry.foregroundTabId)
                            .framePorts.forEach(port => {
                                port.postMessage({
                                    action: Action.DetectForms
                                });
                            }, this);
                    }
                    break;
                case Command.GeneratePassword:
                    // Rechtsklick in ein Eingabefeld: der Dialog bietet "Einsetzen" in genau dieses Feld an
                    ferry.initiatePasswordGeneration(info.editable && tab?.id != null ? { tabId: tab.id, frameId: info.frameId } : null);
                    break;
                case ADD_SELECTION_ID:
                    // Bewusster Klick: darf eine gesperrte Datenbank entsperren lassen
                    startSelectionSave(tab, info.frameId, info.selectionText);
                    break;
                case ADD_FIELD_ID:
                    startFieldSave(tab, info.frameId);
                    break;
                case READ_QR_ID:
                    readOtpQrOnRequest(tab, info.mediaType === "image" ? info.srcUrl : undefined);
                    break;
            }
            const menuAction = this.menuActions.get(id);
            if (menuAction) this.runMenuAction(menuAction, tab?.id ?? ferry.foregroundTabId, info.frameId);
        });
    }

    private async runMenuAction(a: MenuAction, tabId: number, clickedFrameId: number) {
        const ports = ferry.tabStates.get(tabId)?.framePorts;
        if (!ports) return;
        if (a.kind === "login") {
            // Fremd eingebettet: Liste mit dem Hinweis statt sofort ausfüllen
            if (ferry.foreignEmbeddingOf(tabId, a.frameId)) {
                ports.get(a.frameId)?.postMessage({ action: Action.Primary });
                return;
            }
            ports.get(a.frameId)?.postMessage({ action: Action.ManualFill, selectedEntryIndex: a.index });
            return;
        }
        let value: string = null;
        try {
            if (a.kind === "value") value = a.value;
            else if (a.kind === "otp") value = (await ferry.rpc.getTotp(a.uuid, a.dbFileName))?.code ?? null;
            else if (a.kind === "password") {
                const found: Entry[] = (await ferry.findLogins(null, null, a.uuid, a.dbFileName, null, null)) ?? [];
                value = Entry.getPasswordField(found.find(e => e.uuid === a.uuid))?.value ?? null;
            }
            else value = await ferry.rpc.getEntryFieldValue(a.uuid, a.dbFileName, a.name, true);
        } catch (e) {
            FerryLog.warn("Context menu value failed: " + e);
        }
        if (value == null) return;
        ports.get(clickedFrameId)?.postMessage({ action: Action.FillContextTarget, fillValue: value });
    }

    private static extrasKey(uuid: string, dbFileName: string) {
        return dbFileName + "|" + uuid;
    }

    // Jede Plugin-Anfrage bei gesperrter Datenbank stößt in KeePass die Entsperrabfrage an (EnsureDBisOpen).
    // Das Menü fragt deshalb nur bei offener Datenbank an; entsperrt wird nur durch den Nutzer (z. B. Klick aufs Symbol).
    private static databaseOpen() {
        return ferry.store.state.connected && ferry.store.state.KeePassDatabases.length > 0;
    }

    // Eigene Felder eines Eintrags wurden im Popup geändert: Menü sofort mit den neuen Namen aufbauen
    public entryExtrasChanged(uuid: string, dbFileName: string) {
        this.extrasCache.delete(KFCommands.extrasKey(uuid, dbFileName));
        this.setupContextMenuItems();
    }

    // Namen eigener Felder im Hintergrund holen (Plugin vor 1.0.7: keine); bei Änderungen Menü neu aufbauen
    private async refreshCustomFieldNames(entries: Entry[]) {
        if (!KFCommands.databaseOpen()) return;
        let changed = false;
        await Promise.all(
            entries.map(async e => {
                const key = KFCommands.extrasKey(e.uuid, e.database.fileName);
                const cached = this.extrasCache.get(key);
                if (cached && Date.now() - cached.at < EXTRAS_REFRESH_MS) return;
                let names: string[] = cached?.names ?? [];
                try {
                    const extras = await ferry.rpc.getEntryExtras(e.uuid, e.database.fileName);
                    if (extras) names = (extras.fields ?? []).map(f => f.name).filter(n => !!n);
                } catch (err) {
                    // alter Stand bleibt
                }
                if (!cached || cached.names.join("\n") !== names.join("\n")) changed = true;
                this.extrasCache.set(key, { at: Date.now(), names });
            })
        );
        if (changed) this.setupContextMenuItems();
    }

    // Wie das Popup selbst nach der Adresse suchen; bei geänderten Treffern Menü neu aufbauen
    private async lookupTabEntries(tabId: number, url: string) {
        if (this.tabUrlLookups.has(tabId) || !KFCommands.databaseOpen()) return;
        this.tabUrlLookups.add(tabId);
        try {
            const found: Entry[] = (await ferry.findLogins(url, null, null, null, null, null, true)) ?? [];
            const before = this.tabUrlEntries.get(tabId);
            this.tabUrlEntries.set(tabId, { url, at: Date.now(), entries: found });
            const ids = (list: Entry[]) => list.map(e => e.uuid).join(",");
            if (!before || before.url !== url || ids(before.entries) !== ids(found)) this.setupContextMenuItems();
        } catch (e) {
            FerryLog.warn("Context menu lookup failed: " + e);
        } finally {
            this.tabUrlLookups.delete(tabId);
        }
    }

    // Menüpunkt anlegen; Chrome kennt den Kontext "password" nicht, dann ohne ihn
    private createMenuItem(props: chrome.contextMenus.CreateProperties) {
        const withoutPassword = () =>
            chrome.contextMenus.create({ ...props, contexts: (props.contexts as string[]).filter(c => c !== "password") as any });
        try {
            chrome.contextMenus.create(props, () => {
                if (chrome.runtime.lastError) withoutPassword();
            });
        } catch (e) {
            withoutPassword();
        }
    }

    private addEntryMenus() {
        const state = ferry.tabStates.get(ferry.foregroundTabId);
        if (ferry.foregroundTabId < 0 || !state?.frames) return;
        // Zuerst Einträge eines erkannten Anmeldeformulars (mit "Anmeldung ausfüllen"), dann übrige Treffer der Adresse
        const seen = new Set<string>();
        const entries: { entry: Entry; frameId: number; index: number }[] = [];
        const collect = (list: Entry[], frameId: number, withLogin: boolean) =>
            (list ?? []).forEach((entry, index) => {
                const key = entry.database?.fileName + "|" + entry.uuid;
                if (seen.has(key)) return;
                seen.add(key);
                entries.push({ entry, frameId, index: withLogin ? index : -1 });
            });
        state.frames.forEach((frame, frameId) => collect(frame.entries, frameId, true));
        state.frames.forEach((frame, frameId) => collect(frame.urlEntries, frameId, false));
        if (entries.length === 0 && state.url) {
            const cached = this.tabUrlEntries.get(ferry.foregroundTabId);
            if (cached?.url === state.url) collect(cached.entries, 0, false);
            if (!cached || cached.url !== state.url || Date.now() - cached.at > EXTRAS_REFRESH_MS) {
                this.lookupTabEntries(ferry.foregroundTabId, state.url);
            }
        }
        const customNames = entries.map(
            e => this.extrasCache.get(KFCommands.extrasKey(e.entry.uuid, e.entry.database.fileName))?.names ?? []
        );
        this.refreshCustomFieldNames(entries.map(e => e.entry));

        let n = 0;
        const add = (parentId: string, title: string, contexts: string[], action: MenuAction) => {
            const id = "kf-" + n++;
            this.menuActions.set(id, action);
            this.createMenuItem({ id, parentId, title, contexts: contexts as any, documentUrlPatterns: PAGES });
        };
        entries.forEach(({ entry, frameId, index }, i) => {
            const parentId = "kf-entry-" + i;
            const username = Entry.getUsernameField(entry)?.value ?? "";
            const title = (entry.title || username || "?") + (entry.title && username ? " (" + username + ")" : "");
            // Treffer ohne Passwort (#56): Menüpunkt, wenn eins vorhanden ist; der Wert kommt erst beim Klick aus KeePass
            const hasPassword = fieldHasValue(Entry.getPasswordField(entry));
            const editable = ["editable", "password"];
            // Ohne erkanntes Formular gibt es nur die Einfüge-Punkte, der Eintrag erscheint dann nur in Eingabefeldern
            this.createMenuItem({ id: parentId, title, contexts: (index >= 0 ? ALL_CONTEXTS : editable) as any, documentUrlPatterns: PAGES });
            if (index >= 0) add(parentId, $STR("ferry_menu_fill_login"), ALL_CONTEXTS, { kind: "login", frameId, index });

            const ref = { uuid: entry.uuid, dbFileName: entry.database.fileName };
            if (username || hasPassword || entry.hasOtp || customNames[i].length) {
                this.createMenuItem({ id: parentId + "-sep", parentId, type: "separator", contexts: editable as any, documentUrlPatterns: PAGES });
            }
            if (username) add(parentId, $STR("ferry_menu_insert_username"), editable, { kind: "value", value: username });
            if (hasPassword) add(parentId, $STR("ferry_menu_insert_password"), editable, { kind: "password", ...ref });
            if (entry.hasOtp) add(parentId, $STR("ferry_menu_insert_otp"), editable, { kind: "otp", ...ref });
            for (const name of customNames[i]) add(parentId, name, editable, { kind: "custom", ...ref, name });
        });
    }

    // Treffer einer Seite im aktiven Tab sind da (Laden, Datenbank geändert): Menü neu aufbauen, mehrere Frames gebündelt
    public scheduleContextMenuUpdate() {
        if (this.scheduledUpdate !== null) return;
        this.scheduledUpdate = setTimeout(() => {
            this.scheduledUpdate = null;
            this.setupContextMenuItems();
        }, 150);
    }

    public async setupContextMenuItems() {
        if (commandManager.contextMenuUpdateLock) {
            // Läuft gerade: danach mit dem neuesten Stand wiederholen
            commandManager.contextMenuUpdatePending = true;
            return;
        }
        const store = ferry.store;
        commandManager.contextMenuUpdateLock = true;
        try {
            await chrome.contextMenus.removeAll();
            this.menuActions.clear();
            if (KFCommands.databaseOpen()) {
                this.addEntryMenus();
            } else {
                // Gesperrt: keine Einträge (samt Werten) aus der Zeit vor dem Sperren behalten
                this.tabUrlEntries.clear();
                this.extrasCache.clear();
            }

            // Markierter Text als Feld/Notiz in einen Eintrag; auch gesperrt sichtbar, fragt beim Aufbau nichts an
            if (store.state.connected) {
                chrome.contextMenus.create({
                    id: ADD_SELECTION_ID,
                    title: $STR("ferry_menu_add_selection"),
                    contexts: ["selection"],
                    documentUrlPatterns: PAGES
                });
                // Das Kontextmenü gibt es auch an Feldern, die KeePassFerry nicht erkannt hat (z. B. eine PIN)
                this.createMenuItem({
                    id: ADD_FIELD_ID,
                    title: $STR("ferry_menu_add_field"),
                    contexts: ["editable", "password"] as any,
                    documentUrlPatterns: PAGES
                });
                // QR-Code einer Zwei-Faktor-Einrichtung von Hand übernehmen (Bild, Canvas oder SVG der Seite)
                chrome.contextMenus.create({
                    id: READ_QR_ID,
                    title: $STR("ferry_menu_read_qr"),
                    contexts: ["image", "page", "frame"],
                    documentUrlPatterns: PAGES
                });
            }

            chrome.contextMenus.create({
                type: "separator",
                id: "separator1",
                documentUrlPatterns: ["http://*/*", "https://*/*"]
            });

            if (store.state.connected && store.state.ActiveKeePassDatabaseIndex >= 0) {
                try {
                    chrome.contextMenus.create({
                        id: Command.DetectForms,
                        title: $STR("Menu_Button_fillCurrentDocument_label"),
                        documentUrlPatterns: ["http://*/*", "https://*/*"],
                        contexts: [
                            "editable",
                            "frame",
                            "image",
                            "link",
                            "page",
                            "password",
                            "selection"
                        ] as any
                    });
                } catch (e) {
                    // try again with Chrome-supported contexts
                    chrome.contextMenus.create({
                        id: Command.DetectForms,
                        title: $STR("Menu_Button_fillCurrentDocument_label"),
                        documentUrlPatterns: ["http://*/*", "https://*/*"],
                        contexts: ["editable", "frame", "image", "link", "page", "selection"]
                    });
                }
            }

            if (store.state.connected) {
                try {
                    chrome.contextMenus.create({
                        id: Command.GeneratePassword,
                        title: $STR("Menu_Button_copyNewPasswordToClipboard_label"),
                        documentUrlPatterns: ["http://*/*", "https://*/*"],
                        contexts: [
                            "editable",
                            "frame",
                            "image",
                            "link",
                            "page",
                            "password",
                            "selection"
                        ] as any
                    });
                } catch (e) {
                    // try again with Chrome-supported contexts
                    chrome.contextMenus.create({
                        id: Command.GeneratePassword,
                        title: $STR("Menu_Button_copyNewPasswordToClipboard_label"),
                        documentUrlPatterns: ["http://*/*", "https://*/*"],
                        contexts: ["editable", "frame", "image", "link", "page", "selection"]
                    });
                }
            }

        } finally {
            commandManager.contextMenuUpdateLock = false;
        }
        if (commandManager.contextMenuUpdatePending) {
            commandManager.contextMenuUpdatePending = false;
            await this.setupContextMenuItems();
        }
    }
}

// initialise the command system
export const commandManager = new KFCommands();
commandManager.init();
