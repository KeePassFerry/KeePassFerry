// Kopierte Passwörter, geschützte Werte und Einmalcodes nach der eingestellten Zeit aus der Zwischenablage löschen
// (Einstellung ferryClearClipboardSeconds, 0 = nie). Wie Bitwarden (libs/common/src/platform/services/system.service.ts):
// geleert wird nur, wenn noch genau der kopierte Wert drinsteht. Dafür ist die Berechtigung clipboardRead nötig; ohne sie
// wird nichts geleert. Gemerkt wird nur der Hashwert, in der Sitzungsablage des Browsers (nicht auf der Festplatte).
import { configManager } from "../common/ConfigManager";
import { clearClipboardText, clipboardHash, readClipboardText } from "../common/copyStringToClipboard";
import { FerryLog } from "../common/Logger";

export const CLEAR_CLIPBOARD_ALARM = "ferryClearClipboard";
const STORED_HASH = "ferryClipboardSecretHash";

async function mayReadClipboard(): Promise<boolean> {
    try {
        return await chrome.permissions.contains({ permissions: ["clipboardRead"] });
    } catch (e) {
        return false;
    }
}

export async function scheduleClipboardClear(hash: string) {
    const seconds = Number(configManager.current.ferryClearClipboardSeconds) || 0;
    if (seconds <= 0 || typeof hash !== "string" || !/^[0-9a-f]{64}$/.test(hash)) return;
    if (!(await mayReadClipboard())) return;
    await chrome.storage.session.set({ [STORED_HASH]: hash });
    await chrome.alarms.create(CLEAR_CLIPBOARD_ALARM, { when: Date.now() + seconds * 1000 });
}

export async function clearClipboardIfUnchanged() {
    const stored = (await chrome.storage.session.get(STORED_HASH))?.[STORED_HASH];
    await chrome.storage.session.remove(STORED_HASH);
    if (!stored || !(await mayReadClipboard())) return;
    const current = await readClipboardText();
    if (!current || (await clipboardHash(current)) !== stored) return;
    if (!(await clearClipboardText())) FerryLog.debug("Clipboard could not be cleared");
}
