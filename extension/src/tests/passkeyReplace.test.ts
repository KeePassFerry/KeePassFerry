// @vitest-environment jsdom
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from "vitest";
import { showPasskeyDialog, type DialogResult } from "../page/PasskeyDialog";
import { preselectedEntry } from "../page/passkeyPreselect";

// Vorhandener Passkey: nicht vorausgewählt, Ersetzen nur über den Knopf
describe("preselectedEntry", () => {
    const c = (key: string, username: string, hasPasskey: boolean) => ({ key, username, hasPasskey });

    it("bester Treffer ohne Passkey bleibt vorausgewählt", () => {
        expect(preselectedEntry([c("a", "anna", false), c("b", "bob", true)], "bob", "neu")).toBe("a");
    });
    it("bester Treffer mit Passkey: Eintrag desselben Kontos ohne Passkey", () => {
        expect(preselectedEntry([c("a", "anna", true), c("b", "bob", false), c("d", "Anna", false)], "anna", "neu")).toBe("d");
    });
    it("sonst neuer Eintrag, nicht der eines anderen Kontos", () => {
        expect(preselectedEntry([c("a", "anna", true), c("b", "bob", false)], "anna", "neu")).toBe("neu");
        expect(preselectedEntry([c("a", "", true), c("b", "", false)], "", "neu")).toBe("neu");
        expect(preselectedEntry([], "anna", "neu")).toBe("neu");
    });
});

describe("Dialog bei einem Eintrag mit vorhandenem Passkey", () => {
    const handlers: { target: any; type: string; fn: any }[] = [];
    beforeAll(() => {
        (globalThis as any).$STR = (key: string) => key;
        const attach = HTMLElement.prototype.attachShadow;
        HTMLElement.prototype.attachShadow = function (init: ShadowRootInit) {
            return attach.call(this, { ...init, mode: "open" });
        };
    });
    beforeEach(() => {
        handlers.length = 0;
        const add = EventTarget.prototype.addEventListener;
        vi.spyOn(EventTarget.prototype, "addEventListener").mockImplementation(function (this: EventTarget, type: string, fn: any, o?: any) {
            handlers.push({ target: this, type, fn });
            return add.call(this, type, fn, o);
        });
    });
    afterEach(() => {
        vi.restoreAllMocks();
        document.body.replaceChildren();
    });

    // Echte Eingaben lassen sich nicht nachbilden: Listener direkt mit isTrusted aufrufen
    const fire = (target: any, type: string, extra = {}) => {
        const event = { isTrusted: true, target, preventDefault: vi.fn(), stopPropagation: vi.fn(), ...extra };
        for (const h of handlers.filter(x => x.target === target && x.type === type)) h.fn(event);
        return event;
    };
    const open = (selectedKey: string) => {
        let result: DialogResult | "offen" = "offen";
        showPasskeyDialog({
            heading: "", subheading: "", question: "",
            items: [{ key: "alt", title: "Alt", subtitle: "", warning: "wird ersetzt" }, { key: "neu", title: "Neu", subtitle: "" }],
            selectedKey,
            primaryLabel: () => "Speichern"
        }).then(r => (result = r));
        const shadow = document.getElementById("keepassferry-passkey-dialog").querySelector("div").shadowRoot;
        const items = [...shadow.querySelectorAll("button.item")];
        return { items, primary: shadow.querySelector("button.primary"), result: async () => (await Promise.resolve(), result) };
    };

    it("Enter und Doppelklick ersetzen nicht, der Knopf schon", async () => {
        const d = open("neu");
        fire(d.items[0], "click");
        (d.primary as HTMLElement).focus();
        const enter = fire(document, "keydown", { key: "Enter" });
        expect(enter.preventDefault).toHaveBeenCalled();
        fire(d.items[0], "dblclick");
        expect(await d.result()).toBe("offen");
        fire(d.primary, "click");
        expect(await d.result()).toEqual({ action: "ok", key: "alt" });
    });

    it("ohne vorhandenen Passkey bestätigen Enter und Doppelklick wie bisher", async () => {
        const a = open("neu");
        fire(document, "keydown", { key: "Enter" });
        expect(await a.result()).toEqual({ action: "ok", key: "neu" });
        const b = open("neu");
        fire(b.items[1], "dblclick");
        expect(await b.result()).toEqual({ action: "ok", key: "neu" });
    });
});
