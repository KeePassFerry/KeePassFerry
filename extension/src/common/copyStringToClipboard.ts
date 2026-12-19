import { FerryLog } from "./Logger";
import { isChrome, isExtensionContext } from "webext-detect";

// https://issues.chromium.org/issues/40738001
// https://developer.chrome.com/docs/extensions/reference/api/offscreen
// https://issues.chromium.org/issues/40252021

// Passwörter und geschützte Werte (Einmalcodes nicht, die laufen ohnehin ab): nach dem Kopieren dem Hintergrund melden, der die Zwischenablage nach der
// eingestellten Zeit leert (clipboardClear.ts). Gemeldet wird nur ein Hashwert, nie der Wert selbst
let secretCopiedHandler: ((hash: string) => Promise<void>) | null = null;

export function onSecretCopied(handler: (hash: string) => Promise<void>) {
    secretCopiedHandler = handler;
}

export async function clipboardHash(value: string): Promise<string> {
    const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value));
    return Array.from(new Uint8Array(digest), b => b.toString(16).padStart(2, "0")).join("");
}

export async function copySecretToClipboard(value: string) {
    await copyStringToClipboard(value);
    if (!value) return;
    try {
        const hash = await clipboardHash(value);
        if (secretCopiedHandler) await secretCopiedHandler(hash);
        else await chrome.runtime.sendMessage({ keepassferry: "secretCopied", hash });
    } catch (e) {
        FerryLog.debug("Clipboard clearing not scheduled: " + e);
    }
}

export async function copyStringToClipboard(value: string) {
    if (isChrome && isExtensionContext) {
        try {
            await mv3ClipboardWorkaround(value);
            return;
        } catch (e) {
            FerryLog.error("Failed to write to clipboard using MV3 offscreen workaround");
        }
    }
    try {
        // Actually I think isExtensionContext is true for the popup and that this operation
        // will work within that context because the user has focus but hopefully the MV3
        // workaround works fine in that situation too.
        await navigator.clipboard.writeText(value);
    } catch (e) {
        try {
            // Fallback to old textarea hack if required.
            // See https://bugs.chromium.org/p/chromium/issues/detail?id=874848
            const copyFrom = document.createElement("textarea");
            copyFrom.textContent = value;
            const body = document.getElementsByTagName("body")[0];
            body.appendChild(copyFrom);
            copyFrom.select();
            document.execCommand("copy");
            body.removeChild(copyFrom);
            FerryLog.info("Failed to write to clipboard using modern API so used the fallback hack");
        } catch (e2) {
            FerryLog.error("Failed to write to clipboard using modern API and fallback hack");
        }
    }
}

async function mv3ClipboardWorkaround(value: string) {
    await openClipboardDocument();
    chrome.runtime.sendMessage({
        type: "copy-data-to-clipboard",
        target: "offscreen-doc",
        data: value
    });
}

// Es darf nur ein Hilfsdokument geben, und es schließt sich nach jeder Aufgabe selbst. Folgt die nächste sofort, ist das
// alte noch offen und das Anlegen scheitert: kurz warten, bis es weg ist. Ist es danach noch da (hängengeblieben),
// schließen, sonst ginge kein Kopieren mehr.
async function openClipboardDocument() {
    for (let i = 0; i < 20 && (await chrome.offscreen.hasDocument?.()); i++) {
        await new Promise(resolve => setTimeout(resolve, 50));
    }
    if (await chrome.offscreen.hasDocument?.()) await chrome.offscreen.closeDocument().catch(() => undefined);
    await chrome.offscreen.createDocument({
        url: chrome.runtime.getURL("lib/copyToClipboard.html"),
        reasons: [chrome.offscreen.Reason.CLIPBOARD],
        justification: "Required by Chromium to copy text."
    });
}

// Text der Zwischenablage im Hintergrund lesen (Berechtigung clipboardRead nötig); null = nicht lesbar
export async function readClipboardText(): Promise<string | null> {
    try {
        if (chrome.offscreen) {
            await openClipboardDocument();
            const res = await chrome.runtime.sendMessage({ type: "read-clipboard", target: "offscreen-doc" });
            return typeof res?.text === "string" ? res.text : null;
        }
        return await navigator.clipboard.readText();
    } catch (e) {
        return null;
    }
}

// Zwischenablage im Hintergrund leeren
export async function clearClipboardText(): Promise<boolean> {
    try {
        if (chrome.offscreen) {
            await openClipboardDocument();
            const res = await chrome.runtime.sendMessage({ type: "clear-clipboard", target: "offscreen-doc" });
            return !!res?.ok;
        }
        await navigator.clipboard.writeText("");
        return true;
    } catch (e) {
        return false;
    }
}
