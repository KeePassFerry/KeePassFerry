import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.stubGlobal("self", globalThis);

import { configManager } from "../common/ConfigManager";
import { confirmedPageUrl } from "../common/senderUrl";
import { jsonrpcClient } from "../background/jsonrpcClient";
import { ferry } from "../background/KF";
import { pageMessageHandler } from "../background/messageHandlers";
import { reconcileURLs } from "../popup/reconcileURLs";

const PAGE = "https://bank.example:x@boese.example/login?mail=a@b.example";
const CLEAN = "https://boese.example/login?mail=a@b.example";

// Adressen, die im Feld "URLs" der Suche beim Plugin ankommen
describe("Adresse für die Suche in KeePass", () => {
    let request: any;
    const sent = () => request.mock.calls.filter((c: any[]) => /^FindLogins/.test(c[1])).map((c: any[]) => c[2][0]);

    beforeEach(() => {
        configManager.current = { searchAllOpenDBs: true } as any;
        request = vi.fn(async () => [{ resultWrapper: { result: [] } }]);
        const session = { features: (): string[] => [], isActive: () => true };
        const rpc = Object.create(jsonrpcClient.prototype) as any;
        const state = { connected: true, KeePassDatabases: [{ fileName: "a.kdbx" }], ActiveKeePassDatabaseIndex: 0 };
        rpc.store = { state };
        rpc.pluginClient = { request, getSessionManagerByType: () => session, getManagersForActiveSessions: () => [session] };
        const f = ferry as any;
        f.rpc = rpc;
        Object.assign(f.store.state, state);
        f.persistentTabStates = new Map();
        f.tabStates = new Map();
    });

    it.each([
        [PAGE, CLEAN],
        ["https://name@boese.example/", "https://boese.example/"],
        ["https://bank.example:x@boese.example:8443/", "https://boese.example:8443/"],
        ["http://admin:pw@192.168.1.1/", "http://192.168.1.1/"],
        ["http://admin:pw@[fe80::1]:8080/", "http://[fe80::1]:8080/"],
        ["https://müller.example/a@b?c=d@e#f@g", "https://müller.example/a@b?c=d@e#f@g"],
        ["https://boese.example?mail=a@b.example", "https://boese.example?mail=a@b.example"]
    ])("%s", async (url, expected) => {
        await ferry.rpc.findLogins(url, null, null, null, null, null, true);
        expect(sent()).toEqual([[expected]]);
    });

    it("Einmalcode", async () => {
        await ferry.findTotpCode(7, PAGE);
        expect(sent()).toEqual([[CLEAN]]);
    });

    it("Formularsuche", async () => {
        const port = { sender: { tab: { id: 7, url: PAGE }, frameId: 0, url: PAGE }, postMessage: vi.fn() };
        const frame = { entries: [] as any[], urlEntries: [] as any[] };
        (ferry as any).tabStates = new Map([[7, { frames: new Map([[0, frame]]), framePorts: new Map([[0, port]]) }]]);
        await pageMessageHandler.call(port as any, { findMatches: { uri: PAGE } } as any);
        expect(sent()).toEqual([[CLEAN]]);
    });

    it("ohne Adresse (Suche nach Eintrag) bleibt sie leer", async () => {
        await ferry.rpc.findLogins(null, null, "u1", "a.kdbx", null, null, true);
        expect(sent()).toEqual([[]]);
    });
});

describe("bestätigte Seitenadresse", () => {
    it("ohne Benutzername und Passwort", () => {
        expect(confirmedPageUrl(PAGE, PAGE)).toBe(CLEAN);
        expect(confirmedPageUrl(CLEAN, PAGE)).toBe(CLEAN);
    });

    it("nicht für den Namen vor dem @", () => {
        expect(confirmedPageUrl(PAGE, "https://bank.example/")).toBeNull();
    });
});

describe("Adresse beim Speichern", () => {
    it("Speichern-Hinweis nach dem Anmelden", async () => {
        const f = ferry as any;
        f.classifySubmittedData = vi.fn(async () => ({ kind: "new" }));
        f.configureBrowserActionIcon = vi.fn();
        const port = { sender: { tab: { id: 7, url: PAGE }, frameId: 0, url: PAGE }, postMessage: vi.fn() };
        f.persistentTabStates = new Map();
        f.tabStates = new Map([[7, { frames: new Map([[0, { entries: [], urlEntries: [] }]]), framePorts: new Map([[0, port]]) }]]);
        const fields = [{ type: "text", value: "alice" }, { type: "password", value: "geheim" }];
        await pageMessageHandler.call(port as any, { submittedData: { url: PAGE, fields, title: "Shop" } } as any);
        expect(f.persistentTabStates.get(7).items[0].submittedData.url).toBe(CLEAN);
    });

    it.each([
        ["abgeschicktes Formular", PAGE],
        ["Seite im Tab", undefined]
    ])("weitere Adresse eines Eintrags, %s", async (_name, submitted) => {
        vi.stubGlobal("chrome", {
            ...(globalThis as any).chrome,
            tabs: { query: async () => [{ id: 7, url: PAGE }] },
            webNavigation: { getAllFrames: async () => [{ url: PAGE }] }
        });
        const old = ["https://shop.example/"];
        expect(await reconcileURLs(old, submitted)).toEqual({ urls: [CLEAN, ...old], showWarning: true });
        vi.unstubAllGlobals();
        vi.stubGlobal("self", globalThis);
    });
});
