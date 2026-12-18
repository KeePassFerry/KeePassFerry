import { ferry } from "./KF";
import { FerryLog } from "../common/Logger";

// "Entsperren" in einem Auswahl-Fenster des Popups (Zwei-Faktor-Schlüssel, Markierung/Feld zu Eintrag). Die Abfrage von
// KeePass nimmt dem Browser meist den Fokus und das Popup schließt sich: nach dem Entsperren dieselbe Auswahl wieder
// öffnen, wenn der Tab noch vorne ist
export async function unlockForChooser(kind: "otp" | "selection"): Promise<boolean> {
    const tabId = ferry.foregroundTabId;
    const tab = await chrome.tabs.get(tabId).catch((): chrome.tabs.Tab => null);
    if (!tab) return false;
    if (!(await ferry.unlockAndWait(tabId, tab.url ?? "", 120000, true))) return false;
    // Popup noch offen: es lädt die Einträge selbst nach
    if (ferry.browserPopupPort.name) return true;
    const now = await chrome.tabs.get(tabId).catch((): chrome.tabs.Tab => null);
    if (!now?.active || now.url !== tab.url) return true;
    try {
        await chrome.windows.update(now.windowId, { focused: true });
        await chrome.action.setPopup({ popup: `dist/popup/index.html?${kind}=1` });
        await chrome.action.openPopup();
    } catch (e) {
        FerryLog.warn("Could not reopen the popup after unlocking: " + e);
    } finally {
        await chrome.action.setPopup({ popup: "dist/popup/index.html" });
    }
    return true;
}
