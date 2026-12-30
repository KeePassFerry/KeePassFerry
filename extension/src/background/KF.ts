import { APP_NAME, IS_PRERELEASE } from "../common/edition";
import { hasPendingOtpSetup, offerPendingOtpSetup, otpSetupViewing, recheckPendingOtpSetups } from "./otpSetup";
import { selectionViewing } from "./selectionSave";
import { scheduleSubmissionRecheck, submissionReady } from "./submissions";
import { sameSite } from "../common/relatedDomains";
import { LoginCandidate, SubmittedLoginCheck, matchSubmittedLogin, submittedCredentials } from "../common/submittedLogin";
import { expiryState } from "../common/expiry";
import { diag } from "./ferryDiag";
import { pageMutationOf, pageStateOf } from "./pageState";
import { setToolbarIcon } from "./toolbarIcon";
import { FerryURL } from "../common/FerryURL";
import { PersistentTabState } from "./PersistentTabState";
import { jsonrpcClient } from "./jsonrpcClient";
import { NetworkAuth } from "./NetworkAuth";
import { NativeNotification } from "./NativeNotification";
import { commandManager } from "./commands";
import {
    browserPopupMessageHandler,
    pageMessageHandler,
    iframeMessageHandler
} from "./messageHandlers";
import { TabState } from "../common/TabState";
import { Utils, utils } from "../common/utils";
import { SearcherAll } from "../common/SearcherAll";
import { OPTIONS_DIALOG_FEATURE } from "../common/FeatureFlags";
import { configManager } from "../common/ConfigManager";
import { FerryLog } from "../common/Logger";
import type { AddonMessage } from "../common/AddonMessage";
import { FrameState } from "../common/FrameState";
import { foreignEmbedding } from "../common/foreignEmbedding";
import type { Embedding } from "../common/Embedding";
import { FerryNotification } from "../common/FerryNotification";
import { SessionType } from "../common/SessionType";
import { Action } from "../common/Action";
import { Database } from "../common/model/Database";
import { Entry } from "../common/model/Entry";
import { SaveEntryResult } from "../common/SaveEntryResult";
import BackgroundStore from "~/store/BackgroundStore";
import { Mutation } from "~/store/Mutation";
import { FerryBrowserActionIconConfiguration } from "../common/FerryBrowserActionIconConfiguration";
import { manualRecoveryPromptTimeMs } from "../common/Timings";
import { takePanelToken } from "./panelTokens";
import { httpsEntryOnHttpPage } from "../common/insecurePage";

// Speichern-Hinweis auf einer anderen Website nur so lange nach dem Absenden (Weiterleitung nach der Anmeldung)
const CROSS_SITE_SAVE_NOTICE_MS = 2 * 60 * 1000;
const SAVE_BADGE_COLOR = "#16a34a";
// Windows-Benachrichtigung zu einem Hinweis im Popup: ein Klick darauf öffnet das Popup (main.ts)
export const OPEN_POPUP_NOTIFICATION_PREFIX = "keepassferry-note-";


// Domain des Frames für das Seitenskript (dort keine Public Suffix List). Host wie in ConfigManager (url.host)
function pageDomainOf(url: string): { host: string; domain: string } {
    try {
        const host = new URL(url).host;
        return { host, domain: host ? utils.psl.getDomain(host) : null };
    } catch (e) {
        return null;
    }
}

// Kommt die Verbindung laut Browser von einer Seite der Erweiterung in diesem Ordner? Den Namen wählt der Absender selbst
// (verglichen mit der festen Grundadresse: getURL("dist/panels/") liefert in Chromium die wechselnde, use_dynamic_url)
function isExtensionPage(sender: chrome.runtime.MessageSender | undefined, folder: string): boolean {
    return !!sender?.url?.startsWith(chrome.runtime.getURL("") + folder);
}

class Ferry {
    tabStates: Map<number, TabState>;
    persistentTabStates: Map<number, PersistentTabState>;
    utils: Utils;
    search: SearcherAll;
    foregroundTabId: number;
    currentSearchTermTimer: number;

    // Our link to the JSON-RPC objects required for communication with KeePass
    rpc: jsonrpcClient;

    _installerTabLoaded: boolean;

    processingCallback: boolean;
    pendingCallback: string;
    urlToOpenOnStartup: string;

    browserPopupPort: Partial<chrome.runtime.Port>;
    onPortConnected: (p: chrome.runtime.Port) => void;

    networkAuth: NetworkAuth;
    store: BackgroundStore;

    private static instance: Ferry;

    public static getInstance(): Ferry {
        if (!Ferry.instance) {
            Ferry.instance = new Ferry();
        }
        return Ferry.instance;
    }

    private constructor() {
        this.store = new BackgroundStore((mutation: Mutation, excludedPort: chrome.runtime.Port) => {

            function tryPostMessage(port: Partial<chrome.runtime.Port>, mutationObj: any): boolean {
                try {
                    port.postMessage({ mutation: mutationObj } as AddonMessage);
                    return true;
                } catch (e) {
                    FerryLog.warn("Dead port found", e);
                    // Sometimes dead ports are left lying around by the browser (especially
                    // during upgrades, etc.). We can do nothing about this except try to
                    // tidy up our reference to it and must not let it cause a failure to post to any valid ports.
                    return false;
                }
            }
            //TODO:f: Find a way to more efficiently distribute Pinia Patch objects / Vue3 Proxy objects without this additional JSON mapping / manipulation
            const json = JSON.stringify(mutation);
            FerryLog.debug("New background mutation for distribution");
            const mutationObj = JSON.parse(json);

            //TODO:f: Maybe try to tidy up these ports too? Should already be dealt with elsewhere and they are a bit more complex because some things expect them to always exist as at least a stub.
            if (this.browserPopupPort !== excludedPort) tryPostMessage(this.browserPopupPort, mutationObj);

            const foregroundTabState = this.tabStates.get(this.foregroundTabId);
            if (foregroundTabState) {
                // Inhaltsskripte in Webseiten: nur Verbindung und Datenbank-Kennungen (siehe pageState.ts)
                const pageMutation = pageMutationOf(mutationObj);
                for (const [id, port] of foregroundTabState.framePorts) {
                    if (pageMutation && port !== excludedPort && !tryPostMessage(port, pageMutation)) {
                        foregroundTabState.framePorts.delete(id);
                    }
                }
                for (const [id, port] of foregroundTabState.ourIframePorts) {
                    if (port !== excludedPort && !tryPostMessage(port, mutationObj)) {
                        foregroundTabState.ourIframePorts.delete(id);
                    }
                }
            }
        });

        this.tabStates = new Map<number, TabState>();
        this.persistentTabStates = new Map<number, PersistentTabState>();

        this.foregroundTabId = -1;

        this.utils = utils;

        this.search = new SearcherAll(this.store.state, {
            version: 1,
            searchAllDatabases: configManager.current.searchAllOpenDBs
        });

        // eslint-disable-next-line @typescript-eslint/no-empty-function
        this.browserPopupPort = { postMessage: _msg => { } };
        this.onPortConnected = async function (p: chrome.runtime.Port) {
            if (FerryLog && FerryLog.debug) FerryLog.debug(p.name + " port connected");
            let name = p.name;
            let parentFrameId: number;
            if (name.startsWith("iframe")) {
                // "iframe_<Frame>_<Schlüssel>": ohne gültigen Schlüssel für diesen Tab keine Daten (panelTokens.ts)
                const [, frame, token] = name.split("_");
                if (!p.sender?.tab || !isExtensionPage(p.sender, "dist/panels/") || !takePanelToken(token, p.sender.tab.id)) {
                    FerryLog.warn("Panel ohne gültigen Schlüssel oder von einer fremden Seite abgewiesen");
                    p.disconnect();
                    return;
                }
                parentFrameId = parseInt(frame);
                name = "iframe";
            }
            switch (name) {
                case "browserPopup": {
                    if (!isExtensionPage(p.sender, "dist/popup/")) {
                        FerryLog.warn("Popup-Verbindung von einer fremden Seite abgewiesen");
                        p.disconnect();
                        return;
                    }
                    const popupStart = Date.now();
                    clearTimeout(this.currentSearchTermTimer);
                    p.onMessage.addListener(browserPopupMessageHandler.bind(p));
                    p.onDisconnect.addListener(() => {
                        this.browserPopupPort = {
                            // eslint-disable-next-line @typescript-eslint/no-empty-function
                            postMessage: _msg => { }
                        };
                        this.currentSearchTermTimer = self.setTimeout(() => {
                            this?.store?.updateCurrentSearchTerm(null);
                            this?.store?.updateSearchResults(null);
                        }, configManager.current.currentSearchTermTimeout * 1000);
                        // Popup zu, z. B. weil das Fenster gewechselt wurde: ein begonnener neuer Eintrag hebt das Symbol hervor
                        this.configureBrowserActionIcon();
                    });

                    let submittedData: any = null;
                    let loginsFound = false;

                    if (this.persistentTabStates.get(this.foregroundTabId)) {
                        this.persistentTabStates
                            .get(this.foregroundTabId)
                            .items.forEach(item => {
                                if (item.itemType === "submittedData" && submissionReady(this.foregroundTabId, item)) {
                                    submittedData = item.submittedData;
                                }
                            });
                    }

                    const matchedLogins: any = {};
                    if (this.tabStates.has(this.foregroundTabId)) {
                        const frames = this.tabStates.get(this.foregroundTabId).frames;
                        const matchedFrameID = this.frameIdWithMatchedLogins(frames);
                        if (matchedFrameID >= 0) {
                            loginsFound = true;
                            matchedLogins.entries = frames.get(matchedFrameID).entries;
                            matchedLogins.frameId = matchedFrameID;
                            matchedLogins.tabId = this.foregroundTabId;
                        }
                    }

                    this.store.updateSubmittedData(submittedData);
                    this.store.updateLoginsFound(loginsFound);

                    const connectMessage = {
                        initialState: this.store.state
                    } as AddonMessage;
                    // Begonnener neuer Eintrag in diesem Tab (#54): das Popup geht zurück in dasselbe Fenster
                    const pendingCreate = this.store.state.saveState?.pendingCreate;
                    if (pendingCreate && pendingCreate.tabId === this.foregroundTabId && this.store.state.saveState.lastActiveAt) {
                        connectMessage.resumeCreate = pendingCreate.kind;
                    } else if (otpSetupViewing(this.foregroundTabId)) {
                        // Auswahl war offen, Popup hat sich von selbst geschlossen: dorthin zurück
                        connectMessage.resumeCreate = "otp";
                    } else if (selectionViewing(this.foregroundTabId)) {
                        connectMessage.resumeCreate = "selection";
                    }

                    if (matchedLogins.entries) {
                        connectMessage.entries = matchedLogins.entries;
                        connectMessage.frameId = matchedLogins.frameId;
                        connectMessage.tabId = matchedLogins.tabId;
                        connectMessage.embedding = this.foreignEmbeddingOf(matchedLogins.tabId, matchedLogins.frameId);
                    } else {
                        const siteEntries = await this.siteEntriesForPopup(this.foregroundTabId);
                        if (siteEntries.length > 0) (connectMessage as any).siteEntries = siteEntries;
                    }
                    diag("hintergrund", "popup verbunden", {
                        ms: Date.now() - popupStart,
                        treffer: connectMessage.entries?.length ?? 0,
                        seitenEintraege: (connectMessage as any).siteEntries?.length ?? 0
                    });

                    try {
                        p.postMessage(connectMessage);
                    } catch (e) {
                        FerryLog.error("postMessage error", e);
                    }
                    this.browserPopupPort = p;

                    // Ein offener Hinweis bleibt am Symbol sichtbar, bis er erledigt ist (nicht nur gesehen)
                    this.configureBrowserActionIcon();
                    break;
                }
                case "page": {
                    p.onMessage.addListener(pageMessageHandler.bind(p));

                    const tabId = p.sender.tab.id;
                    const frameId = p.sender.frameId;
                    const frameState = new FrameState();
                    if (frameId !== 0) frameState.embedding = foreignEmbedding(p.sender.url, p.sender.tab.url);
                    const connectMessage = {
                        initialState: pageStateOf(this.store.state),
                        pageDomain: pageDomainOf(p.sender.url),
                        embedding: frameState.embedding,
                        frameId,
                        tabId,
                        isForegroundTab: tabId === this.foregroundTabId
                    } as AddonMessage;

                    //TODO:f: This may be a potential performance improvement but, at least
                    // in Firefox, it isn't guaranteed that a reloading page has its port
                    // disconnected before the new one is connected. Since we may have the
                    // same tab and frame ids, we could end up breaking the new port instead.
                    // p.onDisconnect.addListener(() => {
                    //     const states = this.tabStates.get(tabId);
                    //     states.frames.delete(frameId);
                    //     states.framePorts.delete(frameId);
                    // });
                    this.createTabStateIfMissing(tabId);

                    if (frameId === 0) {
                        this.tabStates.get(tabId).url = p.sender.tab.url;

                        if (this.persistentTabStates.get(tabId)?.items?.length > 0) {
                            this.persistentTabStates.get(
                                tabId
                            ).items = this.persistentTabStates
                                .get(tabId)
                                .items.filter(
                                    item =>
                                        item.itemType !== "submittedData" ||
                                        item.creationDate > new Date(Date.now() - 3600000)
                                );
                        }
                    }
                    this.tabStates.get(tabId).frames.set(frameId, frameState);
                    this.tabStates.get(tabId).framePorts.set(frameId, p);
                    p.postMessage(connectMessage);
                    if (frameId === 0) {
                        this.offerSaveNotice(tabId);
                        offerPendingOtpSetup(tabId, p.sender.url ?? p.sender.tab.url, (p.sender as any).documentId);
                        // Neue Seite im aktiven Tab: Kontextmenü auch ohne Anmeldeformular mit den Treffern der Adresse
                        if (tabId === this.foregroundTabId) commandManager.scheduleContextMenuUpdate();
                    }
                    break;
                }
                case "iframe": {
                    p.onMessage.addListener(iframeMessageHandler.bind(p));
                    p.onDisconnect.addListener(() => {
                        this.tabStates
                            .get(p.sender.tab.id)
                            ?.ourIframePorts?.delete(p.sender.frameId);
                    });

                    const connectMessage = {
                        initialState: this.store.state,
                        frameState: this.tabStates
                            .get(p.sender.tab.id)
                            .frames.get(parentFrameId),
                        frameId: p.sender.frameId,
                        tabId: p.sender.tab.id,
                        isForegroundTab: p.sender.tab.id === this.foregroundTabId
                    } as AddonMessage;

                    p.postMessage(connectMessage);
                    this.tabStates
                        .get(p.sender.tab.id)
                        .ourIframePorts.set(p.sender.frameId, p);
                    break;
                }
            }
        };
    }

    frameIdWithMatchedLogins(frames: Map<number, FrameState>) {
        let frameId = -1;
        frames.forEach((frame, i) => {
            if (frameId == -1 && frame && frame.entries && frame.entries.length > 0) frameId = i;
        });
        return frameId;
    }

    async init(): Promise<boolean> {
        this._browserStartup();

        // Edges eigene Passwortspeicherung nur abschalten, wenn gewünscht (Einstellung, Standard an)
        try {
            if (configManager.current.ferryDisableBrowserPasswordSaving !== false) {
                await chrome.privacy.services.passwordSavingEnabled.set({ value: false });
            } else {
                await chrome.privacy.services.passwordSavingEnabled.clear({});
            }
        } catch (e) {
            FerryLog.warn("Could not change the browser's password saving setting: " + e);
        }

        if (chrome.runtime.lastError != null) {
            FerryLog.warn(
                "KeePassFerry was unable to disable built-in password manager saving - confusion may ensue! " +
                chrome.runtime.lastError.message
            );
        }
        return true;
    }

    // osNotification false: der Aufrufer zeigt schon eine eigene Windows-Benachrichtigung (z. B. Kopplungscode)
    // Plugin hat einen Wert mit KeePass-Platzhalter abgelehnt: Hinweis im Popup statt stillem Fehlschlag
    notifyPlaceholderRejected() {
        this.notifyUser(
            new FerryNotification("ferry-placeholder-rejected", [], utils.newGUID(), [$STR("ferry_placeholder_rejected")], "High")
        );
    }

    // Plugin hat eine Änderung abgelehnt, weil die Datenbank schreibgeschützt ist
    notifyDatabaseReadOnly() {
        this.notifyUser(
            new FerryNotification("ferry-database-read-only", [], utils.newGUID(), [$STR("ferry_save_read_only")], "High")
        );
    }

    notifyUser(notification: FerryNotification, nativeNotification?: NativeNotification, osNotification = true) {
        this.removeUserNotifications((n: FerryNotification) => n.name != notification.name);
        this.store.addNotification(notification);
        this.configureBrowserActionIcon();
        if (nativeNotification) {
            chrome.notifications.create({
                type: "basic",
                iconUrl: chrome.runtime.getURL("/assets/images/128.png"),
                title: nativeNotification.title,
                message: nativeNotification.message
            });
        } else if (osNotification) {
            if (configManager.current.notificationCountGeneric < 5) {
                // Der eigentliche Hinweis statt eines allgemeinen Texts; ein Klick öffnet das Popup mit dem ganzen Hinweis
                chrome.notifications.create(OPEN_POPUP_NOTIFICATION_PREFIX + notification.id, {
                    type: "basic",
                    iconUrl: chrome.runtime.getURL("/assets/images/128.png"),
                    title: "KeePassFerry",
                    message: notification.messages?.[0] ?? $STR("notification_raised_title"),
                    contextMessage: $STR("ferry_notification_click_to_open")
                });
                configManager.setASAP({
                    notificationCountGeneric: configManager.current.notificationCountGeneric + 1
                });
            }
        }
    }

    // Vorwarnung vor dem Ablaufdatum: Einstellung in KeePass (KeePassFerry-Optionen); hier nur für die Hinweise gemerkt
    syncExpiryWarnDays() {
        if (!(this.rpc.pluginClient.nativeSessionManager.features() ?? []).includes(OPTIONS_DIALOG_FEATURE)) return;
        this.rpc.getExpiryWarnDays().then(days => {
            if (days !== null && days !== configManager.current.ferryExpiryWarnDays) configManager.setASAP({ ferryExpiryWarnDays: days });
        }, () => undefined);
    }

    removeUserNotifications(unlessTrue: (notification: FerryNotification) => boolean) {
        this.store.updateNotifications(this.store.state.notifications.filter(unlessTrue));
        // Meldung weg (z. B. Plugin aktualisiert): Symbol sofort wieder normal
        this.configureBrowserActionIcon();
    }

    // Im Tab ist etwas zu speichern, bis es gespeichert oder verworfen ist (Öffnen des Popups allein erledigt nichts):
    // weggeklickte Zugangsdaten, ein gefundener Zwei-Faktor-Schlüssel oder ein begonnener neuer Eintrag (#54)
    hasOpenSaveItem(tabId: number): boolean {
        if (this.persistentTabStates.get(tabId)?.items?.some(i => i.itemType === "submittedData" && submissionReady(tabId, i))) return true;
        if (hasPendingOtpSetup(tabId)) return true;
        const ss = this.store?.state?.saveState;
        const pc = ss?.pendingCreate;
        if (pc) return pc.tabId === tabId && !!ss.lastActiveAt;
        // Angefangenes Bearbeiten gilt wie die Suche in jedem Tab
        return this.editInProgress();
    }

    // Angefangenes Bearbeiten im normalen Popup, weder gespeichert noch abgebrochen: das Popup stellt es wieder her
    // (bis 2 Minuten direkt, bis 1 Stunde auf Nachfrage), so lange gilt es als offen
    editInProgress(): boolean {
        const ss = this.store?.state?.saveState;
        if (!ss?.lastActiveAt) return false;
        const lastActive = new Date(ss.lastActiveAt).getTime();
        if (!(lastActive > Date.now() - manualRecoveryPromptTimeMs)) return false;
        // Gespeichert (das Popup setzt den Zustand erst beim nächsten Öffnen zurück)
        const saved = this.store.state.saveEntryResult;
        if ((saved?.result === "created" || saved?.result === "updated") && new Date(saved.receivedAt).getTime() >= lastActive) return false;
        return true;
    }

    configureBrowserActionIcon() {
        const actionConfig = new FerryBrowserActionIconConfiguration();

        actionConfig.saveAvailable = this.hasOpenSaveItem(this.foregroundTabId);

        actionConfig.matchedEntries = 0;
        //TODO:f: Support number of matched entries on the icon if we can find a way to ensure the data in the store or
        // tabState is up to date and relevant for the current tab when this function runs.
        // if (this.tabStates.has(this.foregroundTabId)) {
        //     const frames = this.tabStates.get(this.foregroundTabId).frames;
        //     const matchedFrameID = this.frameIdWithMatchedLogins(frames);
        //     if (matchedFrameID >= 0) {
        //         actionConfig.matchedEntries = frames.get(matchedFrameID).entries.length;
        //     }
        // }

        actionConfig.connectionAvailable = this.store.state.connected;
        actionConfig.dbAvailable = this.store.state.KeePassDatabases.length > 0;
        actionConfig.notificationAvailable = this.store.state.notifications.length > 0;

        const offline = !actionConfig.connectionAvailable || !actionConfig.dbAvailable;
        const showSave = !offline && actionConfig.saveAvailable;
        // Gesperrt: Schloss im Symbol selbst (wie am Feld), kein Textabzeichen
        const text = !actionConfig.connectionAvailable ? "OFF" : !actionConfig.dbAvailable ? "" : showSave ? "+" : (actionConfig.matchedEntries > 0 ? actionConfig.matchedEntries.toString() : "");
        const color = !actionConfig.connectionAvailable ? "red" : !actionConfig.dbAvailable ? "orange" : showSave ? SAVE_BADGE_COLOR : "blue";
        const notRunning = !actionConfig.connectionAvailable;
        const noDatabase = actionConfig.connectionAvailable && !actionConfig.dbAvailable && this.store.state.noDatabaseLoaded;
        const locked = actionConfig.connectionAvailable && !actionConfig.dbAvailable && !noDatabase;
        const title = notRunning
            ? $STR("action_keepass_not_running")
            : noDatabase
                ? $STR("action_open_keepass")
            : locked
                ? $STR("action_unlock_keepass")
                : showSave
                    ? $STR("saveNotice_title")
                    : "";
        setToolbarIcon({
            save: actionConfig.saveAvailable,
            // Immer nur ein Zusatz am Symbol: OFF, Schloss oder Strich gehen dem Punkt vor
            notice: actionConfig.notificationAvailable && !offline,
            glyph: locked ? "lock" : noDatabase ? "dash" : null
        });
        chrome.action.setBadgeText({ text: text });
        chrome.action.setBadgeBackgroundColor({ color: color });
        // Text beim Überfahren: Zustand, bei der Prerelease immer mit ihrem Namen
        chrome.action.setTitle({ title: !title ? APP_NAME : IS_PRERELEASE ? APP_NAME + ": " + title : title });
    }

    private unlockGlobalPauseUntil = 0;
    private unlockDomainPauseUntil = new Map<string, number>();
    private unlockAttempt: { domain: string; at: number } = null;

    // KeePass ist verbunden, aber gesperrt, und eine Seite braucht Zugangsdaten: im Hintergrund entsperren
    // lassen (KeePassWinHello zeigt dabei nur die Windows-Hello-Abfrage). Bremsen: nur aktiver Tab im
    // fokussierten Fenster, nie zwei Abfragen gleichzeitig; nach Abbruch 1 min insgesamt und 10 min je Seite Ruhe.
    async requestBackgroundUnlock(tabId: number, url: string, manual = false): Promise<string> {
        diag("hintergrund", "entsperren gewünscht", {
            manuell: manual,
            verbunden: this.store.state.connected,
            offeneDbs: this.store.state.KeePassDatabases.length,
            letzterVersuchVorSek: this.unlockAttempt ? Math.round((Date.now() - this.unlockAttempt.at) / 1000) : null
        });
        if (!this.store.state.connected || this.store.state.KeePassDatabases.length > 0) return "notLocked";
        const domain = FerryURL.fromString(url ?? "")?.domainOrIPAddress ?? "";
        const now = Date.now();
        if (!manual) {
            if (now < this.unlockGlobalPauseUntil) return "paused";
            if (domain && now < (this.unlockDomainPauseUntil.get(domain) ?? 0)) return "paused";
            try {
                const tab = await chrome.tabs.get(tabId);
                const win = await chrome.windows.get(tab.windowId);
                if (!tab.active || !win.focused) return "background";
            } catch (e) {
                return "background";
            }
        }
        // Bewusster Klick: immer an KeePass weitergeben (holt ggf. den offenen Dialog nach vorne)
        if (!manual && this.unlockAttempt && now - this.unlockAttempt.at < 30000) return "busy";

        const result = await this.rpc.requestUnlock();
        diag("hintergrund", "entsperren angestoßen", { manuell: manual, ergebnis: result });
        // KeePass ist schon entsperrt, wir zeigen aber keine Datenbank: Stand neu abfragen
        if (result === "notLocked") this.getAllDatabases();
        if (result !== "started") return result;
        const attempt = { domain, at: now };
        this.unlockAttempt = attempt;
        // Bleibt die Datenbank gesperrt, wurde die Abfrage wohl abgebrochen: eine Weile nicht erneut fragen
        self.setTimeout(() => {
            if (this.unlockAttempt !== attempt) return;
            this.unlockAttempt = null;
            if (this.store.state.KeePassDatabases.length === 0) {
                this.unlockGlobalPauseUntil = Date.now() + 60 * 1000;
                if (attempt.domain) this.unlockDomainPauseUntil.set(attempt.domain, Date.now() + 10 * 60 * 1000);
            }
        }, 45000);
        return result;
    }

    private unlockCancelListeners = new Set<() => void>();

    private allOpenedListeners = new Set<() => void>();

    // Nach dem Entsperren warten, bis KeeLiveSync alle Datenbanken geöffnet hat, mit Windows Hello oder Masterpasswort
    // (Signal 14 oder Verbindungsende, ohne Zeitlimit). "unknown": KeeLiveSync fehlt oder meldet es nicht
    async waitForAllDatabases(): Promise<"done" | "unknown"> {
        for (;;) {
            let opened: () => void;
            const signal = new Promise<void>(resolve => (opened = resolve));
            // Vor der Abfrage anmelden, damit das Signal nicht dazwischen verloren geht
            this.allOpenedListeners.add(opened);
            try {
                const status = await this.rpc.getUnlockStatus().catch(() => "unknown" as const);
                if (status !== "opening") return status;
                diag("hintergrund", "warte auf weitere datenbanken");
                await signal;
                if (!this.store.state.connected) return "unknown";
            } finally {
                this.allOpenedListeners.delete(opened);
            }
        }
    }

    // Wie waitForAllDatabases, aber höchstens maxMs: für Fenster, die währenddessen nur laden
    async waitBrieflyForAllDatabases(maxMs = 10000): Promise<void> {
        await Promise.race([this.waitForAllDatabases().catch(() => undefined), new Promise(r => setTimeout(r, maxMs))]);
    }

    // Entsperren anstoßen und warten, bis alle Datenbanken offen sind (ohne KeeLiveSync: bis eine offen ist). false nach Abbruch in KeePass
    // (Plugin meldet ihn ab 1.0.28 sofort, ältere Plugins erst nach timeoutMs)
    // openIfNotStarted: KeePass nach vorne holen, wenn es keine Abfrage zeigen kann
    async unlockAndWait(tabId: number, url: string, timeoutMs = 45000, openIfNotStarted = false): Promise<boolean> {
        if (!(await this.unlockFirstDatabase(tabId, url, timeoutMs, openIfNotStarted))) return false;
        await this.waitForAllDatabases();
        return this.store.state.connected;
    }

    private async unlockFirstDatabase(tabId: number, url: string, timeoutMs: number, openIfNotStarted: boolean): Promise<boolean> {
        if (!this.store.state.connected) return false;
        if (this.store.state.KeePassDatabases.length > 0) return true;
        let cancelled = false;
        const onCancel = () => (cancelled = true);
        this.unlockCancelListeners.add(onCancel);
        try {
            const result = await this.requestBackgroundUnlock(tabId, url, true);
            if (result !== "started" && !result?.startsWith("busy") && !result?.startsWith("focused")) {
                if (openIfNotStarted && this.store.state.KeePassDatabases.length === 0) this.openKeePass();
                return this.store.state.KeePassDatabases.length > 0;
            }
            const until = Date.now() + timeoutMs;
            while (Date.now() < until) {
                if (this.store.state.KeePassDatabases.length > 0) return true;
                if (cancelled) break;
                await new Promise(r => setTimeout(r, 250));
            }
            // Zeitlimit und Abbruch gelten der ersten Abfrage: KeeLiveSync kann noch beim Öffnen sein
            if ((await this.waitForAllDatabases()) === "done") await this.rpc.getAllDatabases().catch(() => undefined);
            return this.store.state.KeePassDatabases.length > 0;
        } finally {
            this.unlockCancelListeners.delete(onCancel);
        }
    }

    // Schickt den Speichern-Hinweis an den obersten Frame des Tabs, falls dort einer gezeigt werden soll
    offerSaveNotice(tabId: number) {
        const item = this.persistentTabStates
            .get(tabId)
            ?.items?.find(i => i.itemType === "submittedData");
        if (!item || item.noticeDismissed || !submissionReady(tabId, item)) return;
        if (!this.store.state.connected || this.store.state.KeePassDatabases.length === 0) return;
        const top = this.tabStates.get(tabId)?.framePorts?.get(0);
        // Auf derselben Website anbieten; auf einer anderen nur kurz nach dem Absenden (Weiterleitung nach einer
        // Anmeldung über einen fremden Anmeldedienst, z. B. mvg.de → login.muenchen.de → mvg.de), dann mit dem Namen
        // der Anmeldeseite. Nicht auf einer Seite, die später im selben Tab geöffnet wird.
        const site = (url: string) => FerryURL.fromString(url ?? "")?.domainOrIPAddress;
        const loginSite = site(item.submittedData?.url);
        const foreign = !sameSite(loginSite, site(top?.sender?.url ?? top?.sender?.tab?.url));
        if (foreign && !(Date.now() - new Date(item.creationDate).getTime() < CROSS_SITE_SAVE_NOTICE_MS)) return;
        if (foreign) diag("hintergrund", "speichern-hinweis nach weiterleitung", { anmeldeseite: loginSite });
        try {
            // Passwort eines vorhandenen Eintrags geändert: Hinweis "aktualisieren?" mit Benutzername bzw. Titel
            top?.postMessage({
                action: Action.ShowSaveNotice,
                saveNoticeUpdateFor: item.submittedData?.updateTarget?.label,
                saveNoticeUpdateFrom: item.submittedData?.updateTarget?.passwordFrom,
                saveNoticeLoginSite: foreign ? loginSite : undefined
            } as AddonMessage);
            if (top) item.noticeShown = true;
        } catch (e) {
            // Seite lädt gerade neu; der Hinweis kommt beim nächsten Verbinden
        }
    }

    // Sucht den passenden Eintrag mit TOTP für eine Seite und liefert den aktuellen Code.
    // Ist der zuletzt im Tab ausgefüllte Eintrag bekannt (gleiche Domain, < 15 min), zählt nur dieser.
    // Sonst nur, wenn genau ein passender Eintrag der Seite ein TOTP hat. Nicht eindeutig (mehrere Konten, oder der zuletzt
    // ausgefüllte Eintrag hat keines, andere schon): choices zur Auswahl in der Liste am Codefeld statt eines Codes.
    // insecurePage: Seite über http, Eintrag aber nur für https gespeichert (wie beim Passwort, insecurePage.ts)
    async findTotpCode(
        tabId: number,
        url: string
    ): Promise<{ code?: string; remainingSeconds?: number; period?: number; insecurePage?: boolean; choices?: Entry[] }> {
        const domain = FerryURL.fromString(url)?.domainOrIPAddress;
        if (!domain) return null;

        const getTotp = async (candidate: { uuid: string; dbFileName: string }) => {
            try {
                const result = await this.rpc.getTotp(candidate.uuid, candidate.dbFileName);
                diag("hintergrund", "otp eintrag geprüft", { uuid: candidate.uuid, hatOtp: !!result?.code });
                return result?.code ? result : null;
            } catch (e) {
                diag("hintergrund", "otp abfrage fehlgeschlagen", { uuid: candidate.uuid, db: candidate.dbFileName, fehler: String(e) });
                return null;
            }
        };

        const findCandidates = async () => {
            const found = (await this.rpc.findLogins(url, null, null, null, null, null, true)) ?? [];
            const withTotp: { entry: Entry; result: typeof result }[] = [];
            for (const entry of found.filter(e => e.hasOtp).slice(0, 20)) {
                const r = await getTotp({ uuid: entry.uuid, dbFileName: entry.database.fileName });
                if (r) withTotp.push({ entry, result: r });
            }
            diag("hintergrund", "otp kandidaten", {
                domain,
                zuletztBenutzt: null,
                seitenTreffer: found.length,
                mitOtp: withTotp.map(w => w.entry.uuid)
            });
            return withTotp;
        };

        let chosen: { uuid: string; dbFileName: string } = null;
        let result: { code: string; remainingSeconds: number; period: number } = null;
        let insecurePage = false;
        const last = this.persistentTabStates.get(tabId)?.lastFilledEntry;
        if (last && sameSite(last.domain, domain) && last.at > Date.now() - 15 * 60 * 1000) {
            chosen = { uuid: last.uuid, dbFileName: last.dbFileName };
            result = await getTotp(chosen);
            if (result && /^http:/i.test(url)) {
                const entries: Entry[] =
                    (await this.rpc.findLogins(null, null, last.uuid, last.dbFileName, null, null, true).catch((): Entry[] => null)) ?? [];
                insecurePage = entries.length === 0 || httpsEntryOnHttpPage(url, entries[0].URLs);
            }
            diag("hintergrund", "otp kandidaten", {
                domain,
                zuletztBenutzt: { uuid: last.uuid, alterSek: Math.round((Date.now() - last.at) / 1000) },
                hatOtp: !!result
            });
            if (!result) {
                const others = await findCandidates();
                return others.length > 0 ? { choices: others.map(o => o.entry) } : null;
            }
        } else {
            const withTotp = await findCandidates();
            if (withTotp.length > 1) return { choices: withTotp.map(w => w.entry) };
            if (withTotp.length === 1) {
                const entry = withTotp[0].entry;
                chosen = { uuid: entry.uuid, dbFileName: entry.database.fileName };
                result = withTotp[0].result;
                insecurePage = httpsEntryOnHttpPage(url, entry.URLs);
            }
        }
        if (!result) return null;

        // Kurz vor dem Wechsel lieber auf den nächsten Code warten
        if (result.remainingSeconds <= 2) {
            await new Promise(resolve => self.setTimeout(resolve, (result.remainingSeconds + 1) * 1000));
            result = await getTotp(chosen);
        }
        return result
            ? { code: result.code, remainingSeconds: result.remainingSeconds, period: result.period || 30, insecurePage }
            : null;
    }


    _browserStartup() {
        FerryLog.debug("KeePassFerry initialising");
        this.rpc = new jsonrpcClient(this.store);
        FerryLog.info(
            "KeePassFerry initialised; the connection to KeePass may not be established yet"
        );
    }

    // Temporarily disable KeePassFerry. Used (for e.g.) when KeePass is shut down.
    _pauseFerry() {
        FerryLog.debug("Pausing KeePassFerry.");
        this.forgetMatchedEntries();
        this.store.updateKeePassDatabases([]);
        this.store.updateActiveKeePassDatabaseIndex(-1);
        this.store.updateConnected(false);
        this.store.updateConnectedNative(false);
        this.allOpenedListeners.forEach(listener => listener());
        this.store.updateCurrentSearchTerm(null);
        this.store.updateSearchResults(null);

        try {
            this.refreshFormStatus(Action.ResetForms);
        } catch (e) {
            FerryLog.error(
                "Uncaught exception posting message in _pauseFerry: " + e.message + " : " + e.stack
            );
        }
        this.configureBrowserActionIcon();

        commandManager.setupContextMenuItems();

        FerryLog.info("KeePassFerry paused.");
    }

    _refreshKPDB() {
        this.syncExpiryWarnDays();
        this.getAllDatabases();
        FerryLog.debug("Refresh of KeePassFerry's view of the KeePass database initiated.");
    }

    // Prüft abgeschickte Formulardaten gegen die Einträge der Seite (siehe submittedLogin.ts): bekannt, Passwort eines
    // vorhandenen Eintrags geändert oder neu. Ohne offene Datenbank oder solange noch welche öffnen: ungeprüft; bei Fehlern: neu.
    // submittedAt: Zeitpunkt des Absendens, wenn erst nach dem Entsperren geprüft wird
    async classifySubmittedData(
        submitted: { url: string; fields: { type: string; value: string }[] },
        tabId: number,
        submittedAt = Date.now()
    ): Promise<SubmittedLoginCheck> {
        const locked = () => !this.store.state.connected || this.store.state.KeePassDatabases.length === 0;
        try {
            if (locked()) return { kind: "unchecked" };
            const { username, password } = submittedCredentials(submitted?.fields ?? []);
            if (!password && !username) return { kind: "new" };
            // KeeLiveSync öffnet noch Datenbanken: der Eintrag kann in einer späteren liegen
            const status = await Promise.race([
                this.rpc.getUnlockStatus(),
                new Promise<string>(resolve => self.setTimeout(() => resolve("unknown"), 2000))
            ]);
            if (status === "opening") return { kind: "unchecked" };
            const entries: Entry[] =
                (await Promise.race([
                    this.rpc.findLogins(submitted.url, null, null, null, null, null),
                    new Promise<Entry[]>(resolve => self.setTimeout(() => resolve(null), 2000))
                ])) ?? [];
            // Während der Abfrage gesperrt: das Ergebnis sagt nichts aus
            if (locked()) return { kind: "unchecked" };
            const candidates: LoginCandidate[] = entries.map(e => ({
                uuid: e.uuid,
                dbFileName: e.database?.fileName,
                title: e.title,
                username: Entry.getUsernameField(e)?.value ?? "",
                password: Entry.getPasswordField(e)?.value ?? "",
                passwordFrom: e.passwordFrom ?? undefined,
                passwordComputed: e.passwordComputed || undefined
            }));
            // Gerade in diesem Tab ausgefüllter Eintrag derselben Website (für Formulare ohne Benutzerfeld)
            const last = this.persistentTabStates.get(tabId)?.lastFilledEntry;
            const domain = FerryURL.fromString(submitted.url)?.domainOrIPAddress;
            const recent = last && sameSite(last.domain, domain) && last.at <= submittedAt && last.at > submittedAt - 5 * 60 * 1000 ? last : null;
            return matchSubmittedLogin(submitted.fields ?? [], candidates, recent);
        } catch (e) {
            FerryLog.debug("classifySubmittedData failed: " + e);
            return { kind: locked() ? "unchecked" : "new" };
        }
    }

    // Listen des Popups für den Vordergrund-Tab wie beim Öffnen: Treffer der Seite, sonst Einträge der Website
    // Fremde Einbettung eines Frames (null = keine)
    foreignEmbeddingOf(tabId: number, frameId: number): Embedding {
        return this.tabStates.get(tabId)?.frames.get(frameId)?.embedding ?? null;
    }

    async popupEntries(): Promise<{ entries?: Entry[]; frameId?: number; siteEntries?: Entry[]; embedding?: Embedding }> {
        const frames = this.tabStates.get(this.foregroundTabId)?.frames;
        const frameId = frames ? this.frameIdWithMatchedLogins(frames) : -1;
        if (frameId >= 0) {
            return { entries: frames.get(frameId).entries, frameId, embedding: this.foreignEmbeddingOf(this.foregroundTabId, frameId) };
        }
        return { siteEntries: await this.siteEntriesForPopup(this.foregroundTabId) };
    }

    // Popup auf Seiten ohne Anmeldeformular (z. B. Zwei-Faktor-Abfrage): Einträge dieser Website, der im Tab
    // zuletzt benutzte zuerst, dann direkte Treffer, dann über zugehörige Domains. Höchstens 2,5 s warten
    // (mit zugehörigen Domains sind es zwei Suchen), damit das Popup nicht hängt.
    async siteEntriesForPopup(tabId: number): Promise<Entry[]> {
        try {
            if (!this.store.state.connected || this.store.state.KeePassDatabases.length === 0) return [];
            const tab = await chrome.tabs.get(tabId);
            if (!tab?.url || !/^https?:/.test(tab.url)) return [];
            const timeout = <T>(p: Promise<T>) =>
                Promise.race([p, new Promise<T>(resolve => self.setTimeout(() => resolve(null), 2500))]);

            const result: Entry[] = [];
            const last = this.persistentTabStates.get(tabId)?.lastFilledEntry;
            const domain = FerryURL.fromString(tab.url)?.domainOrIPAddress;
            if (last && sameSite(last.domain, domain)) {
                const lastEntries: Entry[] = (await timeout(this.rpc.findLogins(tab.url, null, last.uuid, last.dbFileName, null, null, true))) ?? [];
                // Abfrage über die ID filtert im Plugin nicht: abgelaufene bei "Ausblenden" hier aussortieren
                const expired = (e: Entry) => expiryState(e.expiryTime, 0)?.kind === "expired";
                const hideExpired = lastEntries.some(expired) && (await this.rpc.getHideExpired().catch(() => false));
                result.push(...lastEntries.filter(e => e.uuid === last.uuid && !(hideExpired && expired(e))));
            }
            const found: Entry[] = (await timeout(this.rpc.findLogins(tab.url, null, null, null, null, null, true))) ?? [];
            for (const e of found) if (!result.some(r => r.uuid === e.uuid)) result.push(e);
            // Seiten großer Anbieter (z. B. Microsoft) passen mit zugehörigen Domains zu vielen Einträgen; die Liste scrollt
            return result.slice(0, 30);
        } catch (e) {
            FerryLog.debug("siteEntriesForPopup failed: " + e);
            return [];
        }
    }

    // Keine offene Datenbank: erst klären, ob gesperrt oder gar keine geladen (Seiten bekommen den Zustand vor der Liste)
    // Fertig, sobald der Store den neuen Stand hat (ohne Datenbank erst nach der Abfrage gesperrt/geschlossen)
    updateKeePassDatabases(newDatabases: Database[]): Promise<void> {
        if (newDatabases.length > 0) {
            this.store.updateNoDatabaseLoaded(false);
            this.applyKeePassDatabases(newDatabases);
            return Promise.resolve();
        }
        return this.rpc.getWorkspaceState()
            .catch(() => "locked")
            .then(state => {
                this.store.updateNoDatabaseLoaded(state === "closed");
                this.applyKeePassDatabases(newDatabases);
            });
    }

    private applyKeePassDatabases(newDatabases: Database[]) {
        // Antwort kam erst nach dem Trennen (KeePass beendet): verwerfen, sonst stünde die Erweiterung wieder auf
        // „verbunden“ und das Popup zeigte „Entsperren“ statt „KeePass starten“
        if (!this.rpc.nativeSessionIsActive) {
            diag("hintergrund", "antwort nach dem trennen verworfen", { offeneDbs: newDatabases.length });
            return;
        }
        //TODO:5: To improve performance we might need to determine if anything
        // has actually changed before doing the dispatches and poking the
        // current tab frames to find entries
        let newDatabaseActiveIndex = -1;
        for (let i = 0; i < newDatabases.length; i++) {
            if (newDatabases[i].active) {
                newDatabaseActiveIndex = i;
                break;
            }
        }
        // In KeePass ist ein gesperrter Tab vorne: die erste offene Datenbank gilt als aktiv
        if (newDatabaseActiveIndex < 0 && newDatabases.length > 0) newDatabaseActiveIndex = 0;
        // Bleiben dieselben Datenbanken offen (z. B. nach dem Speichern eines Eintrags), Suche im Popup behalten:
        // mit gleichem Suchbegriff neu ausführen und bereits geladene Details aufgeklappter Einträge übernehmen
        const previousTerm = this.store.state.currentSearchTerm;
        const becameAvailable = this.store.state.KeePassDatabases.length === 0 && newDatabases.length > 0;
        const previousResults = this.store.state.searchResults ?? [];
        const sameDatabases =
            this.store.state.KeePassDatabases.map(db => db.fileName).join("|") ===
            newDatabases.map(db => db.fileName).join("|");
        if (newDatabases.length === 0 && this.store.state.KeePassDatabases.length > 0) this.forgetMatchedEntries();

        this.store.updateConnected(true);
        this.store.updateConnectedNative(this.rpc.nativeSessionIsActive);
        this.store.updateKeePassDatabases(newDatabases);
        this.store.updateActiveKeePassDatabaseIndex(newDatabaseActiveIndex);
        if (newDatabases.length > 0) this.unlockAttempt = null;
        if (sameDatabases && previousTerm) {
            const fresh = (this.search.execute(previousTerm, undefined, []) ?? []) as any[];
            const merged = fresh.map(r => {
                const old = previousResults.find(o => o.uuid === r.uuid && o.dbFileName === r.dbFileName);
                return old?.fullDetails ? { ...r, fullDetails: old.fullDetails } : r;
            });
            this.store.updateSearchResults(merged);
            // Übernommene Details können veraltet sein (z. B. Benutzername gerade geändert): frisch aus KeePass nachladen
            for (const r of merged) {
                if (!r.fullDetails) continue;
                this.rpc.findLogins(null, null, r.uuid, r.dbFileName, null, null)
                    .then((found: Entry[]) => {
                        const current = found?.find(e => e.uuid === r.uuid);
                        if (current) this.store.updateSearchResultWithFullDetails(current);
                    })
                    .catch(() => undefined);
            }
        } else {
            this.store.updateSearchResults(null);
            this.store.updateCurrentSearchTerm(null);
        }

        FerryLog.info("Number of databases open: " + newDatabases.length);

        this.configureBrowserActionIcon();

        try {
            this.refreshFormStatus(Action.DetectForms);
        } catch (e) {
            FerryLog.error(
                "Uncaught exception posting message in updateKeePassDatabases: " +
                e.message +
                " : " +
                e.stack
            );
        }

        commandManager.setupContextMenuItems();

        // Nach dem Entsperren die Seite im aktiven Tab sofort neu durchsuchen (damit gleich ausgefüllt wird)
        if (becameAvailable) this.rescanActiveTab();
        // Ohne offene Datenbank gefundene Zwei-Faktor-Schlüssel nachprüfen (schon gespeichert -> Hinweis weg)
        if (becameAvailable) recheckPendingOtpSetups();
        // Bei gesperrtem KeePass abgeschickte Zugangsdaten prüfen, sobald alle Datenbanken offen sind
        if (newDatabases.length > 0 && !sameDatabases) scheduleSubmissionRecheck();
    }

    private async rescanActiveTab() {
        try {
            const [tab] = await chrome.tabs.query({ active: true, lastFocusedWindow: true });
            if (!tab || tab.id == null) return;
            this.foregroundTabId = tab.id;
            this.tabStates.get(tab.id)?.framePorts?.forEach(port => {
                try {
                    port.postMessage({ action: Action.DetectForms, resetState: pageStateOf(this.store.state) } as AddonMessage);
                } catch (e) {
                    // Frame gibt es nicht mehr
                }
            });
        } catch (e) {
            FerryLog.debug("Rescan after unlock failed: " + e);
        }
    }

    // Alle offenen Tabs suchen erneut nach Treffern (z. B. nach einer Einstellung, die ändert, welche Einträge das
    // Plugin liefert; refreshFormStatus erreicht nur den Vordergrund-Tab, beim Umschalten ist das die Einstellungsseite)
    redetectFormsInAllTabs() {
        this.tabStates.forEach(ts => {
            ts.framePorts.forEach(port => {
                try {
                    port.postMessage({ action: Action.DetectForms } as AddonMessage);
                } catch (e) {
                    // Tab ist weg
                }
            });
        });
    }

    // KeePass gesperrt, alle Datenbanken geschlossen oder getrennt (#56): die für Seiten geholten Einträge (mit
    // Passwörtern) im Hintergrund und in allen Tabs und Frames verwerfen. Nach dem Entsperren sucht die Seite neu.
    // Abgeschickte, noch nicht gespeicherte Anmeldungen bleiben: das sind Eingaben des Nutzers, kein Datenbankinhalt
    forgetMatchedEntries() {
        this.tabStates.forEach(ts => {
            ts.frames.forEach(frame => {
                frame.entries = [];
                frame.urlEntries = [];
                frame.otpEntries = [];
            });
            ts.framePorts.forEach(port => {
                try {
                    port.postMessage({ action: Action.ForgetMatches } as AddonMessage);
                } catch (e) {
                    // Frame ist weg
                }
            });
        });
    }

    private refreshFormStatus(action: Action) {
        this.tabStates.forEach((ts, tabId) => {
            //TODO:5: This should be equivalent but much faster than testing in the inner
            // loop. Unless tabId does not equal port.sender.tab.id?
            //if (tabId !== this.foregroundTabId) return;

            ts.framePorts.forEach((port, key, map) => {
                try {
                    if (port.sender.tab.id === this.foregroundTabId) {
                        port.postMessage({ action } as AddonMessage);
                    }
                } catch (e) {
                    if (FerryLog && FerryLog.info) {
                        FerryLog.info(
                            "failed to request form field reset/update on tab " +
                            tabId +
                            ". Assuming port is broken (possible browser bug) and deleting the port. " +
                            "KeePassFerry may no longer work in the affected tab, if indeed the tab even " +
                            "exists any more. The exception that caused this is: " +
                            e.message +
                            " : " +
                            e.stack
                        );
                    }
                    map.delete(key);
                }
            }, this);
        }, this);
    }

    // if the MRU database is known, open that but otherwise send empty string which will cause user
    // to be prompted to choose a DB to open
    getKeePassFileNameToOpen() {
        // Keine eigene Liste zuletzt benutzter Dateien: Ob eine Datei gemerkt wird, entscheidet KeePass (#30)
        return configManager.current.keePassDBToOpen || "";
    }

    openKeePass() {
        const hasNativeDBs = this.store.state.KeePassDatabases.some(
            db => db.sessionType === SessionType.Native
        );
        const supportsNativeFocus = this.store.state.KeePassDatabases.some(
            db =>
                db.sessionType === SessionType.Native &&
                db.sessionFeatures.indexOf("KEEPASSFERRY_OPEN_AND_FOCUS_DATABASE") >= 0
        );

        if (hasNativeDBs && !supportsNativeFocus) {
            FerryLog.warn(
                "Can't open KeePass because the plugin version does not support KEEPASSFERRY_OPEN_AND_FOCUS_DATABASE"
            );
            return;
        }

        this.selectDatabase(
            this.getKeePassFileNameToOpen(),
            // Keine Datenbank geladen: Der Nutzer will in KeePass eine wählen, KeePass bleibt vorne
            !hasNativeDBs && !this.store.state.noDatabaseLoaded,
            SessionType.Native
        );
    }

    async loginToPasswordManager() {
        await this.selectAndFocusDatabase(this.getKeePassFileNameToOpen());
    }

    recordEntrySaveResult(saveType: "updated" | "created", entry?: Entry) {
        if (!entry) {
            this.store.updateSaveEntryResult({
                result: "error",
                receivedAt: new Date()
            } as SaveEntryResult);
            return false;
        } else {
            this.store.updateSaveEntryResult({
                result: saveType,
                receivedAt: new Date(),
                fileName: entry.database.fileName,
                uuid: entry.uuid
            } as SaveEntryResult);
            // Bearbeiten ist damit erledigt: Symbol nicht mehr hervorheben
            this.configureBrowserActionIcon();
            return true;
        }
    }

    /*******************************************
    / These functions are essentially wrappers for the actions that
    / KeePassFerry takes against KeePass via the plugin connection.
    /*******************************************/

    getDatabaseName(index) {
        if (index == undefined) index = this.store.state.ActiveKeePassDatabaseIndex;
        if (
            this.store.state.KeePassDatabases.length > 0 &&
            this.store.state.KeePassDatabases[index] != null &&
            this.store.state.KeePassDatabases[index].root != null
        ) {
            return this.store.state.KeePassDatabases[index].name;
        } else return null;
    }


    selectDatabase(fileName, requestReturnFocus, sessionType?: SessionType) {
        try {
            this.rpc.selectDB(fileName, requestReturnFocus, sessionType);
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    selectAndFocusDatabase(keepassFilename: string) {
        try {
            return this.rpc.selectAndFocusDatabase(keepassFilename);
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    async addLogin(
        entry: Entry,
        parentUUID: string,
        dbFileName: string,
        onSaved: (saved: Entry) => void
    ) {
        try {
            const newEntry = await this.rpc.addLogin(entry, parentUUID, dbFileName);
            const success = this.recordEntrySaveResult("created", newEntry);
            if (success) {
                onSaved(newEntry);
                await this.refreshAfterEntryChange();
            }
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    async updateLogin(
        entry: Entry,
        oldLoginUUID: string,
        dbFileName: string,
        onSaved: (saved: Entry) => void
    ) {
        try {
            const changedEntry = await this.rpc.updateLogin(entry, oldLoginUUID, dbFileName);
            const success = this.recordEntrySaveResult("updated", changedEntry);
            if (success) {
                onSaved(changedEntry);
                await this.refreshAfterEntryChange();
            }
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    // Nach dem Ändern eines Eintrags: Datenbankansicht neu laden und die Seite neu nach passenden Einträgen
    // suchen lassen (sonst zeigen Popup und Feldsymbole die beim Laden der Seite gefundenen, alten Daten)
    async refreshAfterEntryChange() {
        try {
            await this.rpc.getAllDatabases();
        } catch (e) {
            FerryLog.debug("Refresh after entry change failed: " + e);
        }
        this.refreshFormStatus(Action.DetectForms);
    }

    getAllDatabases() {
        try {
            return this.rpc.getAllDatabases();
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    async findLogins(fullURL, httpRealm, uuid, dbFileName, freeText, username, withoutSecrets = false) {
        try {
            return this.rpc.findLogins(
                fullURL,
                httpRealm,
                uuid,
                dbFileName,
                freeText,
                username,
                withoutSecrets
            );
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    launchLoginEditor(uuid, dbFileName) {
        try {
            this.rpc.launchLoginEditor(uuid, dbFileName);
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    launchGroupEditor(uuid, dbFileName) {
        try {
            this.rpc.launchGroupEditor(uuid, dbFileName);
        } catch (e) {
            FerryLog.error(
                "Unexpected exception while talking to the KeePassFerry plugin: " +
                e
            );
            throw e;
        }
    }

    // Could use multiple callback functions but just one keeps the plugin simpler
    // this is only called once no matter how many windows are open. so functions
    // within need to handle all open windows for now, that just means every
    // window although in future maybe there could be a need to store a list of
    // relevant windows and call those instead
    FerryListener(sig) {
        const sigTime = Date();

        FerryLog.debug("Signal received by FerryListener (" + sig + ") @" + sigTime);

        let refresh = false;

        switch (sig) {
            case "0":
                FerryLog.warn("The plugin is requesting authentication [deprecated].");
                break;
            case "3":
                FerryLog.info("KeePass' currently active DB is about to be opened.");
                break;
            case "4":
                FerryLog.info("KeePass' currently active DB has just been opened.");
                refresh = true;
                // Zur Sicherheit kurz danach noch einmal abfragen (direkt nach dem Öffnen kam schon 0 zurück)
                self.setTimeout(() => {
                    if (this.store.state.connected && this.store.state.KeePassDatabases.length === 0) this._refreshKPDB();
                }, 1500);
                break;
            case "5":
                FerryLog.info("KeePass' currently active DB is about to be closed.");
                break;
            case "6":
                FerryLog.info("KeePass' currently active DB has just been closed.");
                refresh = true;
                break;
            case "7":
                FerryLog.info("KeePass' currently active DB is about to be saved.");
                break;
            case "8":
                FerryLog.info("KeePass' currently active DB has just been saved.");
                refresh = true;
                break;
            case "9":
                FerryLog.info("KeePass' currently active DB is about to be deleted.");
                break;
            case "10":
                FerryLog.info("KeePass' currently active DB has just been deleted.");
                break;
            case "11":
                FerryLog.info("KeePass' active DB has been changed/selected.");
                refresh = true;
                break;
            case "12":
                FerryLog.info(
                    "KeePass is shutting down. [deprecated: Now inferred from connection loss]"
                );
                break;
            case "13":
                FerryLog.info("KeePass unlock prompt was cancelled.");
                this.unlockCancelListeners.forEach(listener => listener());
                break;
            case "14":
                FerryLog.info("All databases have been opened.");
                this.allOpenedListeners.forEach(listener => listener());
                refresh = true;
                break;
            case "15":
                FerryLog.info("A newer plugin version is installed; KeePass needs a restart.");
                this.rpc.pluginClient.refreshPluginNotice();
                break;
            default:
                FerryLog.error("Invalid signal received by FerryListener (" + sig + ")");
                break;
        }

        if (!refresh) return;
        diag("hintergrund", "keepass signal", { signal: sig });

        const now = new Date().getTime();
        if (refresh) {
            this.store.updateLastRpcRefresh(now);
            this._refreshKPDB();
        }

        FerryLog.debug("Signal handled. @" + sigTime);
    }

    createTabStateIfMissing(tabId: number) {
        if (!this.tabStates.has(tabId)) {
            this.tabStates.set(tabId, new TabState());
        }
    }

    deleteTabState(tabId: number) {
        this.tabStates.delete(tabId);
    }

    // Ziel für "Einsetzen" im Passwort-Generator: Frame, in dessen Eingabefeld rechts geklickt wurde
    public generatorInsertTarget: { tabId: number; frameId: number } = null;

    initiatePasswordGeneration(insertTarget: { tabId: number; frameId: number } = null) {
        this.generatorInsertTarget = insertTarget;
        if (this.store.state.connected) {
            const tabState = this.tabStates.get(this.foregroundTabId);
            if (tabState) {
                const framePort = tabState.framePorts.get(0);
                if (framePort) {
                    framePort.postMessage({ action: Action.GeneratePassword, canInsert: !!insertTarget });
                    return;
                }
            }
        }
    }
}

export const ferry = Ferry.getInstance();
