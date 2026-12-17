import type { PageFieldKind, PageFieldKinds, PageFieldTarget } from "../common/AddonMessage";

// Welche Feldarten die aktuelle Seite hat; einmal je Popup-Öffnung abgefragt und von allen Zeilen geteilt
let request: Promise<PageFieldKinds> = null;

export function pageFieldKinds(): Promise<PageFieldKinds> {
    if (!request) {
        request = chrome.runtime
            .sendMessage({ keepassferry: "pageFields" })
            .then(r => r ?? { username: false, password: false, otp: false })
            .catch(() => ({ username: false, password: false, otp: false }));
    }
    return request;
}

// Eigene Felder eines Eintrags (#64): je Feld, ob die Seite es sichtbar hat
export async function pageHasTargets(targets: PageFieldTarget[]): Promise<boolean[]> {
    if (!targets.length) return [];
    try {
        const r = await chrome.runtime.sendMessage({ keepassferry: "pageFields", targets });
        return targets.map((_, i) => !!r?.targetsFound?.[i]);
    } catch (e) {
        return targets.map(() => false);
    }
}

// Wert holt der Hintergrund selbst aus KeePass (aufgelöst), auch bei geschützten Feldern
export async function fillCustomField(uuid: string, dbFileName: string, field: string, target: PageFieldTarget): Promise<boolean> {
    try {
        return !!(await chrome.runtime.sendMessage({ keepassferry: "fillField", uuid, dbFileName, custom: { field, target } }));
    } catch (e) {
        return false;
    }
}

export async function fillPageField(kind: PageFieldKind, uuid: string, dbFileName: string, value?: string): Promise<boolean> {
    try {
        return !!(await chrome.runtime.sendMessage({ keepassferry: "fillField", kind, uuid, dbFileName, value }));
    } catch (e) {
        return false;
    }
}
