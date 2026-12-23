import { reactive } from "vue";
import type { FillConfirmation, FillResult } from "../background/pageFields";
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

// Offene Nachfrage "In eine eingebettete Seite eintragen?" (FillConfirm.vue zeigt sie im Popup)
export const fillQuestion = reactive({ site: "", top: "", sandboxed: false, answer: null as (yes: boolean) => void });

function askEmbedded(site: string, top: string, sandboxed: boolean): Promise<boolean> {
    fillQuestion.answer?.(false);
    return new Promise(resolve => {
        fillQuestion.site = site;
        fillQuestion.top = top;
        fillQuestion.sandboxed = sandboxed;
        fillQuestion.answer = yes => {
            fillQuestion.answer = null;
            resolve(yes);
        };
    });
}

export type FillOutcome = "filled" | "canceled" | "failed";

// ask: false = nur in die Seite selbst, ohne Nachfrage für fremde eingebettete Seiten und Bereiche in einer Sandbox
async function requestFill(msg: Record<string, unknown>, ask: boolean): Promise<FillOutcome> {
    try {
        const send = (confirmed?: FillConfirmation): Promise<FillResult> =>
            chrome.runtime.sendMessage({ keepassferry: "fillField", ...msg, confirmed });
        let result = await send();
        while (result?.ask && ask) {
            const { frameId, site, top, sandboxed } = result.ask;
            if (!(await askEmbedded(site, top, !!sandboxed))) return "canceled";
            result = await send({ frameId, site, sandboxed });
        }
        return result?.filled ? "filled" : "failed";
    } catch (e) {
        return "failed";
    }
}

// Wert holt der Hintergrund selbst aus KeePass (aufgelöst), auch bei geschützten Feldern
export function fillCustomField(uuid: string, dbFileName: string, field: string, target: PageFieldTarget): Promise<FillOutcome> {
    return requestFill({ uuid, dbFileName, custom: { field, target } }, true);
}

export async function fillPageField(kind: PageFieldKind, uuid: string, dbFileName: string, value?: string, ask = true): Promise<boolean> {
    return (await requestFill({ kind, uuid, dbFileName, value }, ask)) === "filled";
}
