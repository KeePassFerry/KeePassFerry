// @vitest-environment jsdom
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

const { ferry } = vi.hoisted(() => ({ ferry: {} as any }));
vi.mock("../background/KF", () => ({ ferry }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.mock("../common/ConfigManager", () => ({ configManager: { current: {} } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: vi.fn() }));
vi.mock("../common/port", () => ({ Port: { raw: {}, postMessage: vi.fn() } }));

import { preparePasskey } from "../background/passkeys";
import { PasskeyBridge } from "../page/PasskeyBridge";

// Website schließt einen Passkey aus, der schon in KeePass liegt (#83)
const found = [{ uuid: "e1", dbFileName: "eigene.kdbx", title: "Shop", username: "alice" }];

describe("Hintergrund", () => {
    const port = () => ({ sender: { url: "https://example.com/", tab: { id: 1, url: "https://example.com/" } }, postMessage: vi.fn() }) as any;
    const request = (exclude: string[]) => ({ rp: { id: "example.com", name: "Shop" }, user: { id: "dXNlcg", name: "alice" }, challenge: "AAAA", excludeCredentials: exclude });
    beforeEach(() => {
        Object.assign(ferry, {
            persistentTabStates: new Map(),
            unlockAndWait: vi.fn(async () => true),
            store: { state: { connected: true, KeePassDatabases: [{ fileName: "eigene.kdbx", name: "eigene", root: { uuid: "r", title: "r", groups: [] } }], ActiveKeePassDatabaseIndex: 0 } },
            rpc: {
                passkeyFind: vi.fn(async (_rp: string, ids: string[]) => (ids.includes("AQID") ? found : [])),
                passkeyCandidates: vi.fn(async () => []),
                findLogins: vi.fn(async () => []),
                pluginClient: { nativeSessionManager: { features: () => [] } }
            }
        });
    });

    it("nennt der Seite im Inhaltsskript den vorhandenen Passkey", async () => {
        expect(await preparePasskey(port(), "create", request(["AQID"]))).toEqual({
            result: "excluded", rpId: "example.com", rpName: "Shop", userName: "alice", passkeys: found
        });
    });
    it("ausgeschlossener Passkey nicht in KeePass: normal anlegen", async () => {
        expect(await preparePasskey(port(), "create", request(["BBBB"]))).toMatchObject({ result: "choose" });
    });
});

describe("Fenster", () => {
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
    };
    const open = async (passkeys = found) => {
        const bridge = new PasskeyBridge() as any;
        const steps: string[] = [];
        bridge.background = vi.fn(async (step: string) => {
            steps.push(step);
            return { result: "excluded", rpId: "example.com", rpName: "Shop", userName: "alice", passkeys };
        });
        let result: any = "offen";
        bridge.handle("create", {}).then((r: any) => (result = r));
        await new Promise(r => setTimeout(r));
        const shadow = document.getElementById("keepassferry-passkey-dialog").querySelector("div").shadowRoot;
        return { shadow, steps, result: async () => (await new Promise(r => setTimeout(r)), result) };
    };

    it("zeigt den vorhandenen Passkey und zwei Knöpfe", async () => {
        const { shadow } = await open();
        expect(shadow.querySelector(".heading").textContent).toBe("passkey_exists_heading");
        expect(shadow.querySelector(".sub").textContent).toBe("Shop · alice");
        expect(shadow.querySelector(".question").textContent).toBe("passkey_exists_question_one");
        expect([...shadow.querySelectorAll(".item .title")].map(e => e.textContent)).toEqual(["alice"]);
        expect(shadow.querySelector(".hint").textContent).toBe("passkey_exists_hint");
        expect([...shadow.querySelectorAll(".actions button")].map(e => e.textContent)).toEqual(["passkey_close", "passkey_other_device"]);
    });
    it("Anderes Gerät verwenden: Anfrage geht an den Browser", async () => {
        const d = await open();
        fire(d.shadow.querySelector("button.primary"), "click");
        expect(await d.result()).toEqual({ result: "fallback" });
        expect(d.steps).toEqual(["prepare"]);
    });
    it("Schließen und Esc: die Website erfährt, dass es den Passkey schon gibt", async () => {
        const a = await open();
        fire(a.shadow.querySelector("button.secondary"), "click");
        expect(await a.result()).toEqual({ result: "excluded" });
        const b = await open();
        fire(document, "keydown", { key: "Escape" });
        expect(await b.result()).toEqual({ result: "excluded" });
    });
    it("mehrere Passkeys: nur Anzeige, Klick und Doppelklick bewirken nichts", async () => {
        const d = await open([...found, { ...found[0], uuid: "e2", username: "bob" }]);
        expect(d.shadow.querySelector(".question").textContent).toBe("passkey_exists_question_many");
        const items = [...d.shadow.querySelectorAll("button.item")];
        fire(items[1], "click");
        fire(items[1], "dblclick");
        expect(d.shadow.querySelectorAll(".item.selected").length).toBe(0);
        expect(await d.result()).toBe("offen");
    });
});
