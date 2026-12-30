import { Action } from "../common/Action";
import type { AddonMessage } from "../common/AddonMessage";
import { FerryURL } from "../common/FerryURL";
import type { SubmittedData } from "../common/SubmittedData";
import type { LoginCandidate, SubmittedLoginMatch } from "../common/submittedLogin";
import { diag } from "./ferryDiag";
import { ferry } from "./KF";
import type { PersistentDataItem } from "./PersistentDataItem";

/*
submissions.ts: Abgeschickte, noch nicht gespeicherte Zugangsdaten eines Tabs.
KeePass gesperrt oder noch beim Öffnen: als "unchecked" gemerkt, ohne Hinweis, Symbol und Popup-Angebot. Sobald alle
Datenbanken offen sind, wird gegen die Einträge geprüft: bekannt -> verwerfen, anderes Passwort -> "aktualisieren?",
sonst "speichern?". Ein gezeigter Hinweis bleibt stehen, auch wenn später noch eine Datenbank dazukommt; beim Klick auf
"Speichern" wird dann noch einmal geprüft.
*/

// Nur ohne Meldung von KeeLiveSync (fehlt oder älter): Wartezeit nach der letzten geöffneten Datenbank
export const SUBMISSION_RECHECK_DELAY_MS = 1500;
const MAX_AGE_MS = 3600000;
let recheckRun = 0;

export function submissionOf(tabId: number): PersistentDataItem {
    return ferry.persistentTabStates.get(tabId)?.items?.find(i => i.itemType === "submittedData");
}

export function removeSubmission(tabId: number, item: PersistentDataItem) {
    const state = ferry.persistentTabStates.get(tabId);
    if (!state) return;
    state.items = state.items.filter(i => i !== item);
    ferry.configureBrowserActionIcon();
    try {
        ferry.tabStates.get(tabId)?.framePorts?.get(0)?.postMessage({ action: Action.WithdrawSaveNotice } as AddonMessage);
    } catch (e) {
        // Seite lädt gerade neu
    }
}

// "Nicht jetzt" im Hinweis der Seite: Zugangsdaten ganz verwerfen, auch Symbol und Angebot im Popup (#90).
// Gerade im Popup bearbeitete Daten (Hinweis nicht über die Seite, NetworkAuth.ts) bleiben
export function dismissSubmission(tabId: number) {
    const item = submissionOf(tabId);
    if (!item || item.noticeDismissed) return;
    removeSubmission(tabId, item);
    updatePopup(tabId);
}

// Vorhandener Eintrag in einer schreibgeschützten Datenbank (z. B. nur lesend geteilt): Aktualisieren ginge nicht
export function updateImpossible(match: SubmittedLoginMatch): boolean {
    return (
        match?.kind === "passwordChanged" &&
        !!ferry.store.state.KeePassDatabases.find(db => db.fileName === match.entry.dbFileName)?.readOnly
    );
}

// Abgeschickte Daten mit dem Eintrag, dessen Passwort sich geändert hat (target null: neuer Eintrag)
export function withUpdateTarget(submitted: SubmittedData, target: LoginCandidate): SubmittedData {
    if (!target) return { ...submitted, updateTarget: undefined };
    // Bezeichnung im Hinweis nie leer (sonst zeigt die Seite "speichern?" statt "aktualisieren?")
    const label = target.username || target.title || FerryURL.fromString(submitted.url ?? "")?.domainOrIPAddress || "?";
    return { ...submitted, updateTarget: { uuid: target.uuid, dbFileName: target.dbFileName, label, passwordFrom: target.passwordFrom } };
}

// Läuft von der Seite gerade eine Passkey-Anfrage, wartet der Hinweis auf deren Ergebnis
const passkeyPorts = new Set<chrome.runtime.Port>();

export function beginPasskeyRequest(port: chrome.runtime.Port) {
    passkeyPorts.add(port);
}

export function endPasskeyRequest(port: chrome.runtime.Port) {
    if (!passkeyPorts.delete(port)) return;
    const tabId = port.sender.tab.id;
    const item = submissionOf(tabId);
    if (item?.port !== port || item.unchecked) return;
    ferry.configureBrowserActionIcon();
    if (!item.noticeShown) ferry.offerSaveNotice(tabId);
    updatePopup(tabId);
}

// Darf angeboten werden (Hinweis, Symbol, Popup): geprüft und keine Passkey-Anfrage derselben, noch offenen Seite
export function submissionReady(tabId: number, item: PersistentDataItem): boolean {
    if (item.unchecked) return false;
    if (item.noticeShown || !item.port || !passkeyPorts.has(item.port)) return true;
    return ferry.tabStates.get(tabId)?.framePorts?.get(item.port.sender.frameId) !== item.port;
}

// Speichern oder Bearbeiten im Popup begonnen: dessen Daten nicht austauschen
function popupEditing(): boolean {
    const ss = ferry.store.state.saveState;
    return ferry.editInProgress() || !!(ss?.pendingCreate && ss.lastActiveAt);
}

// Offenes Popup zeigt den neuen Stand
function updatePopup(tabId: number) {
    if (tabId !== ferry.foregroundTabId || popupEditing()) return;
    const item = submissionOf(tabId);
    ferry.store.updateSubmittedData(item && submissionReady(tabId, item) ? item.submittedData : null);
}

function uncheckedTabs(): number[] {
    return [...ferry.persistentTabStates.keys()].filter(tabId => submissionOf(tabId)?.unchecked);
}

// Datenbank geöffnet: ungeprüfte Daten prüfen, sobald alle offen sind. Ein neuer Aufruf löst einen wartenden ab
export async function scheduleSubmissionRecheck() {
    const run = ++recheckRun;
    if (uncheckedTabs().length === 0) return;
    if ((await ferry.waitForAllDatabases()) === "unknown") {
        await new Promise(resolve => setTimeout(resolve, SUBMISSION_RECHECK_DELAY_MS));
    }
    if (run !== recheckRun) return;
    await Promise.all(uncheckedTabs().map(recheckSubmission));
    // Während der Prüfung hat KeeLiveSync weitere Datenbanken zu öffnen begonnen
    if (run === recheckRun && ferry.store.state.KeePassDatabases.length > 0 && uncheckedTabs().length > 0) scheduleSubmissionRecheck();
}

async function recheckSubmission(tabId: number) {
    const item = submissionOf(tabId);
    const submittedAt = new Date(item.creationDate).getTime();
    if (submittedAt < Date.now() - MAX_AGE_MS) {
        removeSubmission(tabId, item);
        return;
    }
    const match = await ferry.classifySubmittedData(item.submittedData, tabId, submittedAt);
    // Wieder gesperrt: nach dem nächsten Entsperren; inzwischen verworfen oder ersetzt: nichts mehr zu tun
    if (match.kind === "unchecked" || submissionOf(tabId) !== item) return;
    diag("hintergrund", "abgeschickte daten nach dem entsperren geprüft", { ergebnis: match.kind });
    if (match.kind === "known" || updateImpossible(match)) {
        removeSubmission(tabId, item);
        return;
    }
    item.submittedData = withUpdateTarget(item.submittedData, match.kind === "passwordChanged" ? match.entry : null);
    item.unchecked = false;
    ferry.configureBrowserActionIcon();
    ferry.offerSaveNotice(tabId);
    updatePopup(tabId);
}

// Klick auf "Speichern" bzw. "Aktualisieren": noch einmal prüfen, seit dem Hinweis kann eine Datenbank dazugekommen sein.
// known: schon in KeePass, die Seite zeigt das an. newTarget: es gibt doch einen Eintrag, nur mit anderem Passwort
export async function checkSubmissionBeforeSave(tabId: number): Promise<{ known: boolean; newTarget?: SubmittedData["updateTarget"] }> {
    const item = submissionOf(tabId);
    if (!item) return { known: false };
    const match = await ferry.classifySubmittedData(item.submittedData, tabId, new Date(item.creationDate).getTime());
    if (submissionOf(tabId) !== item) return { known: false };
    if (match.kind === "known") {
        diag("hintergrund", "beim speichern schon in keepass gefunden");
        removeSubmission(tabId, item);
        ferry.store.updateSubmittedData(null);
        try {
            ferry.tabStates.get(tabId)?.framePorts?.get(0)?.postMessage({
                action: Action.ShowSavedNotice,
                alreadySaved: true,
                savedEntryTitle: FerryURL.fromString(item.submittedData.url ?? "")?.domainOrIPAddress
            } as AddonMessage);
        } catch (e) {
            // Seite lädt gerade neu
        }
        return { known: true };
    }
    if (match.kind === "passwordChanged" && !item.submittedData.updateTarget && !updateImpossible(match)) {
        item.submittedData = withUpdateTarget(item.submittedData, match.entry);
        ferry.store.updateSubmittedData(item.submittedData);
        return { known: false, newTarget: item.submittedData.updateTarget };
    }
    return { known: false };
}

// Mit Passkey angemeldet: Der Klick auf den Passkey-Knopf zählt als Absenden des Formulars, das Passwort darin wurde aber
// nicht benutzt. Nur für dieselbe geladene Seite (Port): ein Passkey als zweiter Schritt auf der Folgeseite einer
// Passwort-Anmeldung lässt das Angebot stehen. Ein schon gezeigtes "speichern?" bleibt; "aktualisieren?" wartet in der
// Seite, bis das Formular weg ist, und würde sonst das richtige Passwort ersetzen
export function dropSubmissionAfterPasskey(port: chrome.runtime.Port) {
    const tabId = port.sender.tab.id;
    const item = submissionOf(tabId);
    if (!item || item.port !== port || (item.noticeShown && !item.submittedData.updateTarget)) return;
    diag("hintergrund", "passkey-anmeldung, abgeschickte daten verworfen");
    removeSubmission(tabId, item);
    updatePopup(tabId);
}
