import { ferry } from "./KF";
import { Action } from "../common/Action";
import type { Embedding } from "../common/Embedding";
import { FerryURL } from "../common/FerryURL";
import type { AddonMessage, PageFieldKind, PageFieldKinds, PageFieldTarget } from "../common/AddonMessage";

/*
pageFields.ts: Knöpfe "In die Seite eintragen" im Popup. Fragt die Frames des Tabs, welche Feldarten
(Benutzername, Passwort, Codefeld) es gibt, und füllt auf Wunsch eine Feldart mit dem Wert des Eintrags.
Der Wert geht an die Seite selbst und an Frames derselben oder einer zugehörigen Website, die das Feld haben. Hat es nur
eine fremde eingebettete Seite oder ein Bereich in einer Sandbox, fragt das Popup nach, und der Wert geht nur an diesen
Frame (Vorbild: Bitwarden, autofillIframeWarning).
Der gefüllte Eintrag gilt danach als zuletzt benutzt (für den Einmalcode auf der Folgeseite).
*/

interface FrameFields {
    frameId: number;
    kinds: PageFieldKinds;
    targetsFound: boolean[];
}

// Bestätigter Frame der Nachfrage im Popup
export interface FillConfirmation {
    frameId: number;
    site: string;
    sandboxed?: boolean;
}

export interface FillResult {
    filled: boolean;
    // Feld nur in einer fremden eingebetteten Seite oder einer Sandbox: vor dem Eintragen nachfragen
    ask?: FillConfirmation & { top: string };
}

function sameEmbedding(a: { site: string; sandboxed?: boolean }, b: { site: string; sandboxed?: boolean }): boolean {
    return a?.site === b?.site && !!a?.sandboxed === !!b?.sandboxed;
}

let nextQueryId = 1;
const pending = new Map<number, (answer: FrameFields) => void>();

// Antwort eines Frames (aus messageHandlers)
export function onFieldsAvailable(queryId: number, frameId: number, kinds: PageFieldKinds, targetsFound: boolean[]) {
    pending.get(queryId)?.({ frameId, kinds, targetsFound: targetsFound ?? [] });
}

// Felder je Frame; höchstens timeoutMs warten
async function askFrames(tabId: number, targets: PageFieldTarget[], timeoutMs: number): Promise<FrameFields[]> {
    const ports = [...(ferry.tabStates.get(tabId)?.framePorts ?? [])];
    if (ports.length === 0) return [];
    const queryId = nextQueryId++;
    const answers: FrameFields[] = [];
    await new Promise<void>(resolve => {
        const timer = self.setTimeout(resolve, timeoutMs);
        let open = ports.length;
        const settled = () => {
            if (--open > 0) return;
            clearTimeout(timer);
            resolve();
        };
        pending.set(queryId, answer => {
            answers.push(answer);
            settled();
        });
        for (const [, port] of ports) {
            try {
                port.postMessage({ action: Action.QueryFields, queryId, queryTargets: targets } as AddonMessage);
            } catch (e) {
                settled();
            }
        }
    });
    pending.delete(queryId);
    return answers;
}

// targets: eigene Felder eines Eintrags (#64); targetsFound sagt je Feld, ob ein Frame es sichtbar hat
export async function queryPageFields(tabId: number, targets: PageFieldTarget[] = []): Promise<PageFieldKinds & { targetsFound: boolean[] }> {
    const answers = await askFrames(tabId, targets, 400);
    const has = (kind: PageFieldKind) => answers.some(a => !!a.kinds?.[kind]);
    return {
        username: has("username"),
        password: has("password"),
        otp: has("otp"),
        targetsFound: targets.map((_, i) => answers.some(a => !!a.targetsFound[i]))
    };
}

export async function fillPageField(
    tabId: number,
    kind: PageFieldKind,
    uuid: string,
    dbFileName: string,
    value: string,
    // Eigenes Feld des Eintrags (#64): Name des Feldes unter "Erweitert" und das zugeordnete Feld der Seite
    custom?: { field: string; target: PageFieldTarget },
    confirmed?: FillConfirmation
): Promise<FillResult> {
    const state = ferry.tabStates.get(tabId);
    if (!state?.framePorts?.size) return { filled: false };
    const answers = await askFrames(tabId, custom ? [custom.target] : [], 1000);
    const withField = answers.filter(a => (custom ? a.targetsFound[0] : a.kinds?.[kind])).map(a => a.frameId);
    let receivers = withField.filter(id => !ferry.foreignEmbeddingOf(tabId, id));
    // Bestätigter Frame außerhalb der eigenen Website
    let outside: Embedding = null;
    if (receivers.length === 0 && withField.length > 0) {
        const frameId = confirmed ? withField.find(id => id === confirmed.frameId) : withField.find(id => !ferry.foreignEmbeddingOf(tabId, id)?.sandboxed) ?? withField[0];
        const embedding = ferry.foreignEmbeddingOf(tabId, frameId);
        if (!embedding) return { filled: false };
        // Auch wenn der bestätigte Frame inzwischen eine andere Website zeigt
        if (!confirmed || !sameEmbedding(confirmed, embedding)) return { filled: false, ask: { frameId, ...embedding } };
        receivers = [frameId];
        outside = embedding;
    }
    if (receivers.length === 0) return { filled: false };

    const message: AddonMessage = custom ? { action: Action.FillField, fillTarget: custom.target } : { action: Action.FillField, fillKind: kind };
    if (outside) message.fillConfirmed = true;
    if (custom) {
        // Immer der aufgelöste Wert aus KeePass (#66), auch bei geschützten Feldern
        message.fillValue = await ferry.rpc.getEntryFieldValue(uuid, dbFileName, custom.field, true);
        if (message.fillValue == null) return { filled: false };
    } else if (kind === "otp") {
        const totp = await ferry.rpc.getTotp(uuid, dbFileName);
        if (!totp?.code) return { filled: false };
        message.otpCode = totp.code;
        message.otpRemaining = totp.remainingSeconds;
        message.otpPeriod = totp.period || 30;
    } else {
        message.fillValue = value;
    }
    for (const frameId of receivers) {
        // Während der Abfrage in KeePass neu geladen: Einbettung noch einmal ansehen
        if (!sameEmbedding(ferry.foreignEmbeddingOf(tabId, frameId), outside)) continue;
        try {
            state.framePorts.get(frameId)?.postMessage(message);
        } catch (e) {
            // Frame ist weg
        }
    }

    const tab = await chrome.tabs.get(tabId).catch(() => null);
    const domain = outside?.site ?? FerryURL.fromString(tab?.url ?? "")?.domainOrIPAddress;
    if (domain && uuid) {
        if (!ferry.persistentTabStates.get(tabId)) ferry.persistentTabStates.set(tabId, { items: [] });
        ferry.persistentTabStates.get(tabId).lastFilledEntry = { uuid, dbFileName, domain, at: Date.now() };
    }
    return { filled: true };
}
