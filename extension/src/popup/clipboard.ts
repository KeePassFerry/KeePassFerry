// Zwischenablage auf Knopfdruck lesen ("Aus Zwischenablage einfügen").
// Die Berechtigung "clipboardRead" ist optional (optional_permissions im Manifest), damit ein Update die Erweiterung
// nicht anhält. Erteilt wird sie in den Einstellungen: Die Abfrage des Browsers würde das Popup schließen.
// Ohne Erlaubnis öffnet readClipboard die Einstellungen an dieser Stelle und liefert "denied".
// "unknown": nicht lesbar, meist weil das Popup gerade nicht den Fokus hat (z. B. nach dem Kopieren in einem anderen
// Fenster); ein Klick ins Popup gibt ihn zurück
export type ClipboardContent = { image?: File; text?: string } | "denied" | "empty" | "unknown";

// Änderungen der Zwischenablage melden: Ereignis "clipboardchange" (meldet auch Kopieren in anderen Programmen,
// https://developer.chrome.com/blog/clipboardchange), wo der Browser es kennt; sonst jede Sekunde nachsehen, wie dort
// als Rückfall empfohlen. Liefert die Abmeldung.
export function watchClipboard(onChange: () => void): () => void {
    const clipboard = navigator.clipboard as Clipboard & EventTarget;
    if (clipboard && "onclipboardchange" in clipboard) {
        clipboard.addEventListener("clipboardchange", onChange);
        return () => clipboard.removeEventListener("clipboardchange", onChange);
    }
    const timer = setInterval(() => {
        if (document.hasFocus()) onChange();
    }, 1000);
    return () => clearInterval(timer);
}

// openSettings = false: nur nachsehen (Knopf aktiv nur bei passendem Inhalt), ohne Erlaubnis still "denied"
export async function readClipboard(openSettings = true): Promise<ClipboardContent> {
    let granted = false;
    try {
        granted = await chrome.permissions.contains({ permissions: ["clipboardRead"] });
    } catch (e) {
        granted = false;
    }
    if (!granted) {
        if (openSettings) chrome.tabs.create({ url: chrome.runtime.getURL("dist/settings/index.html#clipboard") });
        return "denied";
    }

    if (!document.hasFocus()) return "unknown";
    try {
        const items = await navigator.clipboard.read();
        for (const item of items) {
            const type = item.types.find(t => t.startsWith("image/"));
            if (type) return { image: new File([await item.getType(type)], "image.png", { type }) };
        }
        for (const item of items) {
            if (!item.types.includes("text/plain")) continue;
            const text = (await (await item.getType("text/plain")).text()).trim();
            if (text) return { text };
        }
        return "empty";
    } catch (e) {
        // Ältere Browser oder nur Text in der Zwischenablage
        try {
            const text = (await navigator.clipboard.readText()).trim();
            return text ? { text } : "empty";
        } catch (e2) {
            return "unknown";
        }
    }
}
