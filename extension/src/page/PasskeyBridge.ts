import { Port } from "../common/port";
import { Action } from "../common/Action";
import type { AddonMessage } from "../common/AddonMessage";
import { showPasskeyDialog, type DialogItem } from "./PasskeyDialog";
import { pageDiag } from "./ferryDiagPage";
import { WEBAUTHN_CHANNEL } from "../common/webauthnChannel";
import { isSandboxed } from "./frameEmbedding";
import { passkeysAllowedInFrame } from "./passkeyPolicy";
import { preselectedEntry } from "./passkeyPreselect";

// Hinweise aus der Seitenwelt fürs Diagnoseprotokoll; nur bekannte Texte, die Seite kann sonst beliebiges schicken
const NOTES = ["passkey an browser: kein es256", "passkey an browser: nur externer schlüssel verlangt"];

/*
PasskeyBridge.ts: Brücke zwischen der Seitenwelt (webauthnMain.ts) und dem Hintergrund.
Nachrichten der Seite sind nicht vertrauenswürdig: Der Hintergrund prüft die Herkunft anhand der vom Browser
gemeldeten Frame-URL und hält den Anfragekontext selbst fest. Die Brücke zeigt nur den Dialog und reicht weiter.
*/

const CHANNEL = WEBAUTHN_CHANNEL;
const NEW_ENTRY = "__new__";

function passkeyItems(passkeys: any[]): DialogItem[] {
    return passkeys.map(p => {
        const title = p.username || p.title;
        // Zweite Zeile nur, wenn sie etwas anderes sagt als die erste
        const subtitle = p.title && p.title !== title ? p.title : $STR("passkey_from_keepass");
        return { key: p.dbFileName + "|" + p.uuid, title, subtitle };
    });
}

export class PasskeyBridge {
    private nextReq = 1;
    private waiting = new Map<number, (msg: any) => void>();
    private aborted = new Set<number>();
    // Passkey-Anmeldung ohne Ergebnis beendet (abgebrochen, anderes Gerät, von der Seite zurückgezogen)
    public onSignInEnded: () => void = null;

    public start() {
        // Undurchsichtiger Ursprung (Sandbox-iframe, about:blank, data:): keine Passkeys, und postMessage mit dem Ziel
        // 'null' würde "Invalid target origin" werfen
        if (window.location.origin === "null" || isSandboxed()) return;
        window.addEventListener("message", ev => this.onPageMessage(ev));
        this.announce();
    }

    private announce() {
        window.postMessage({ channel: CHANNEL, dir: "toPage", type: "ready" }, window.location.origin);
    }

    private reply(id: number, data: any) {
        if (this.aborted.delete(id)) return;
        window.postMessage({ channel: CHANNEL, dir: "toPage", id, ...data }, window.location.origin);
    }

    // Antwort des Hintergrunds (WebAuthnReply) an die wartende Anfrage
    public onBackgroundMessage(m: AddonMessage) {
        const w = (m as any).webauthn;
        if (!w) return;
        const cb = this.waiting.get(w.reqId);
        if (cb) {
            this.waiting.delete(w.reqId);
            cb(w);
        }
    }

    private async background(step: "prepare" | "finish" | "cancel" | "signal" | "signalFinish", data: any): Promise<any> {
        // Inhaltsskript verbindet sich erst nach dem Laden der Einstellungen; kurz darauf warten
        for (let i = 0; i < 30 && !Port.raw; i++) await new Promise(r => setTimeout(r, 100));
        if (!Port.raw) return { result: "fallback" };
        const reqId = this.nextReq++;
        return new Promise(resolve => {
            this.waiting.set(reqId, resolve);
            Port.postMessage({ action: Action.WebAuthnRequest, webauthn: { reqId, step, ...data } } as AddonMessage);
            // Abbruch nach 5 Minuten (WebAuthn-Zeitlimit der meisten Seiten)
            setTimeout(() => {
                if (!this.waiting.delete(reqId)) return;
                resolve({ result: "fallback" });
                if (step === "prepare") this.background("cancel", { prepareId: "" });
            }, 5 * 60 * 1000);
        });
    }

    private async onPageMessage(ev: MessageEvent) {
        if (ev.source !== window) return;
        const d = ev.data;
        if (!d || d.channel !== CHANNEL || d.dir !== "toBridge") return;
        if (d.type === "ping") {
            this.announce();
            return;
        }
        if (d.type === "abort") {
            this.aborted.add(d.id);
            document.getElementById("keepassferry-passkey-dialog")?.remove();
            this.background("cancel", { prepareId: "" });
            this.onSignInEnded?.();
            return;
        }
        if (d.type === "note") {
            if (NOTES.includes(d.text)) pageDiag(d.text);
            return;
        }
        if (d.type === "signal") {
            if (["unknown", "allAccepted", "userDetails"].includes(d.kind)) this.handleSignal(d.kind, d.payload).catch(() => undefined);
            return;
        }
        if (d.type !== "request" || (d.kind !== "create" && d.kind !== "get")) return;

        let result: any;
        try {
            result = await this.handle(d.kind, d.payload);
        } catch (e) {
            result = { result: "fallback" };
        }
        this.reply(d.id, result);
        if (d.kind === "get" && result?.result !== "ok") this.onSignInEnded?.();
    }

    // Signal API: Website meldet nicht mehr gültige Passkeys → nachfragen, ob sie aus KeePass entfernt werden
    private signalBusy = false;
    private async handleSignal(kind: string, payload: any) {
        if (this.signalBusy) return;
        this.signalBusy = true;
        try {
            const res = await this.background("signal", { kind, payload });
            if (res.result !== "ask") return;
            let remaining: any[] = res.passkeys ?? [];
            while (remaining.length > 0) {
                const items: DialogItem[] = remaining.map((p: any) => ({
                    key: p.dbFileName + "|" + p.uuid,
                    title: p.username || p.title || res.rpId,
                    subtitle: p.title || res.rpId,
                    warning: p.passkeyOnly ? $STR("passkey_signal_recycle") : $STR("passkey_signal_fields")
                }));
                const dialog = await showPasskeyDialog({
                    heading: $STR("passkey_signal_heading"),
                    subheading: res.rpId,
                    question: remaining.length > 1 ? $STR("passkey_signal_question_many") : $STR("passkey_signal_question_one"),
                    items,
                    selectedKey: items[0].key,
                    primaryLabel: () => $STR("passkey_signal_remove"),
                    cancelLabel: $STR("passkey_signal_keep"),
                    showFallback: false,
                    danger: true
                });
                const remove = dialog.action === "ok";
                const key = dialog.action === "ok" ? dialog.key : "";
                const done = await this.background("signalFinish", { signalId: res.signalId, key, remove });
                if (!remove || (done.result !== "recycled" && done.result !== "fields")) return;
                remaining = remaining.filter((p: any) => p.dbFileName + "|" + p.uuid !== key);
            }
        } finally {
            this.signalBusy = false;
        }
    }

    // KeePass enthält schon einen Passkey, den die Website ausschließt: anzeigen und ein anderes Gerät anbieten.
    // Schließen: "excluded", die Website erfährt, dass es den Passkey schon gibt
    private async showExisting(prep: any): Promise<"fallback" | "excluded"> {
        const items = passkeyItems(prep.passkeys ?? []);
        const dialog = await showPasskeyDialog({
            heading: $STR("passkey_exists_heading"),
            subheading: [prep.rpName || prep.rpId, prep.userName].filter(Boolean).join(" · "),
            question: items.length > 1 ? $STR("passkey_exists_question_many") : $STR("passkey_exists_question_one"),
            items,
            selectedKey: items[0]?.key,
            primaryLabel: () => $STR("passkey_other_device"),
            cancelLabel: $STR("passkey_close"),
            showFallback: false,
            displayOnly: true,
            hint: $STR("passkey_exists_hint")
        });
        return dialog.action === "ok" ? "fallback" : "excluded";
    }

    private async handle(kind: "create" | "get", payload: any): Promise<any> {
        // Eingebettete Seite ohne Freigabe: KeePass bleibt außen vor, der Browser beantwortet die Anfrage selbst
        if (!passkeysAllowedInFrame(kind, window)) {
            pageDiag("passkey an browser: in dieser einbettung nicht freigegeben");
            return { result: "fallback" };
        }
        const prep = await this.background("prepare", { kind, payload });
        if (prep.result === "excluded") return { result: await this.showExisting(prep) };
        if (prep.result !== "choose") return { result: prep.result };

        if (kind === "create") {
            const items: DialogItem[] = (prep.candidates ?? []).map((c: any) => ({
                key: c.dbFileName + "|" + c.uuid,
                title: c.title || prep.rpId,
                subtitle: c.username || $STR("passkey_no_username"),
                badges: [
                    ...(c.lastUsed ? [{ text: $STR("passkey_just_used"), tone: "green" as const }] : []),
                    ...(c.hasPasskey ? [{ text: $STR("passkey_has_passkey"), tone: "amber" as const }] : [])
                ],
                warning: c.hasPasskey ? $STR("passkey_replace_warning") : undefined
            }));
            // Neuer Eintrag: Gruppe wie beim Speichern einer Anmeldung (gefragt oder die gemerkte, dann hier angezeigt)
            const groups: any[] = prep.groups ?? [];
            const preferredGroup = groups.find(g => g.key === prep.preferredGroup) ?? groups[0];
            const askGroup = groups.length > 0 && !!prep.askGroup;
            const groupLabel = (g: any) => g.label;
            items.push({
                key: NEW_ENTRY,
                title: $STR("passkey_new_entry"),
                subtitle: preferredGroup && !askGroup ? $STR("passkey_group_prefix") + " " + groupLabel(preferredGroup) : prep.rpName || prep.rpId
            });
            let selectedKey = preselectedEntry(
                (prep.candidates ?? []).map((c: any) => ({ key: c.dbFileName + "|" + c.uuid, username: c.username, hasPasskey: !!c.hasPasskey })),
                prep.userName,
                NEW_ENTRY
            );
            let choice: any = null;
            while (!choice) {
                const dialog = await showPasskeyDialog({
                    heading: $STR("passkey_create_heading"),
                    subheading: [prep.rpName || prep.rpId, prep.userName].filter(Boolean).join(" · "),
                    question: $STR("passkey_create_question"),
                    items,
                    selectedKey,
                    primaryLabel: item =>
                        item.warning ? $STR("passkey_replace") : item.key === NEW_ENTRY && askGroup ? $STR("passkey_next") : $STR("passkey_save")
                });
                if (dialog.action !== "ok") {
                    this.background("cancel", { prepareId: prep.prepareId });
                    return { result: dialog.action === "fallback" ? "fallback" : "cancel" };
                }
                selectedKey = dialog.key;
                const chosen = (prep.candidates ?? []).find((c: any) => c.dbFileName + "|" + c.uuid === dialog.key);
                if (chosen) {
                    choice = { uuid: chosen.uuid, dbFileName: chosen.dbFileName, overwrite: !!chosen.hasPasskey };
                } else if (!preferredGroup) {
                    choice = { uuid: "", dbFileName: prep.databases?.[0]?.fileName ?? "" };
                } else if (!askGroup) {
                    choice = { uuid: "", dbFileName: preferredGroup.dbFileName, groupUuid: preferredGroup.uuid };
                } else {
                    const groupDialog = await showPasskeyDialog({
                        heading: $STR("passkey_create_heading"),
                        subheading: [prep.rpName || prep.rpId, prep.userName].filter(Boolean).join(" · "),
                        question: $STR("passkey_group_question"),
                        items: groups.map(g => ({
                            key: g.key,
                            title: g.name,
                            subtitle: "",
                            depth: g.depth,
                            parentKey: g.parentKey,
                            hasChildren: g.hasChildren
                        })),
                        tree: true,
                        selectedKey: preferredGroup.key,
                        primaryLabel: () => $STR("passkey_save"),
                        cancelLabel: $STR("passkey_back"),
                        showFallback: false,
                        compact: true
                    });
                    const group = groupDialog.action === "ok" ? groups.find(g => g.key === groupDialog.key) : null;
                    // "Zurück" (oder Esc): wieder die Auswahl des Eintrags
                    if (group) choice = { uuid: "", dbFileName: group.dbFileName, groupUuid: group.uuid };
                }
            }
            const done = await this.background("finish", { prepareId: prep.prepareId, choice });
            return done.result === "ok" ? done : { result: "fallback" };
        }

        const items = passkeyItems(prep.passkeys ?? []);
        const dialog = await showPasskeyDialog({
            heading: $STR("passkey_get_heading"),
            subheading: prep.rpId,
            question: items.length > 1 ? $STR("passkey_get_question_many") : $STR("passkey_get_question_one"),
            items,
            selectedKey: items[0]?.key,
            primaryLabel: () => $STR("passkey_sign_in")
        });
        if (dialog.action !== "ok") {
            this.background("cancel", { prepareId: prep.prepareId });
            return { result: dialog.action === "fallback" ? "fallback" : "cancel" };
        }
        const chosen = (prep.passkeys ?? []).find((p: any) => p.dbFileName + "|" + p.uuid === dialog.key);
        const done = await this.background("finish", { prepareId: prep.prepareId, choice: { uuid: chosen.uuid, dbFileName: chosen.dbFileName } });
        return done.result === "ok" ? done : { result: "fallback" };
    }
}
