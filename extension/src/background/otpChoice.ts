import { Action } from "../common/Action";
import type { AddonMessage } from "../common/AddonMessage";
import { Entry } from "../common/model/Entry";
import { FerryURL } from "../common/FerryURL";
import { ferry } from "./KF";
import { diag } from "./ferryDiag";
import { rememberAutoFill } from "./otpRepeat";

/*
otpChoice.ts: Mehrere Einträge der Seite haben einen Einmalcode, und es ist nicht bekannt, welcher gemeint ist. Das Symbol am
Codefeld zeigt dann die Anzahl, ein Klick öffnet die Liste mit genau diesen Einträgen (wie KeePassXC, fillFromTOTP in fill.js).
*/

// Einträge für die Liste merken und der Seite melden; open: Klick auf das Symbol, Liste gleich öffnen
export function offerOtpChoices(port: chrome.runtime.Port, entries: Entry[], open: boolean) {
    const frame = ferry.tabStates.get(port.sender.tab.id)?.frames.get(port.sender.frameId);
    if (!frame) return;
    frame.otpEntries = entries;
    diag("hintergrund", "otp nicht eindeutig -> auswahl", { eintraege: entries.length, liste: open });
    const texts = entries.flatMap(e => [Entry.getUsernameField(e)?.value ?? "", e.title ?? ""]);
    port.postMessage({
        action: Action.FillOtp,
        otpChoices: { count: entries.length, texts, related: entries.filter(e => e.relatedDomain).length, open }
    } as AddonMessage);
}

// Eintrag ausgewählt: gilt für diesen Tab als zuletzt benutzt (weitere Codefelder nehmen ihn von selbst), Code eintragen
export async function fillChosenOtp(tabId: number, frameId: number, ref: { uuid: string; dbFileName: string }) {
    const state = ferry.tabStates.get(tabId);
    const port = state?.framePorts.get(frameId);
    // Nur ein Eintrag, der für diesen Frame angeboten wurde
    const offered = state?.frames.get(frameId)?.otpEntries?.some(e => e.uuid === ref?.uuid && e.database.fileName === ref.dbFileName);
    const url = port?.sender?.url;
    const domain = FerryURL.fromString(url ?? "")?.domainOrIPAddress;
    state?.framePorts.get(0)?.postMessage({ action: Action.CloseAllPanels } as AddonMessage);
    if (!offered || !domain) return;
    if (!ferry.persistentTabStates.get(tabId)) ferry.persistentTabStates.set(tabId, { items: [] });
    ferry.persistentTabStates.get(tabId).lastFilledEntry = { uuid: ref.uuid, dbFileName: ref.dbFileName, domain, at: Date.now() };
    const totp = await ferry.findTotpCode(tabId, url);
    // Inzwischen neue Seite in diesem Frame: nichts eintragen
    if (!totp?.code || state.framePorts.get(frameId) !== port) return;
    // Lädt die Seite nach dem Absenden neu (z. B. "ungültig"), denselben Code nicht noch einmal von selbst eintragen
    await rememberAutoFill(tabId, domain, totp.code);
    port.postMessage({
        action: Action.FillOtp,
        otpCode: totp.code,
        otpRemaining: totp.remainingSeconds,
        otpPeriod: totp.period,
        otpPicked: true
    } as AddonMessage);
}
