import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));

import { Action } from "../common/Action";
import { ferry } from "../background/KF";
import { pageMessageHandler } from "../background/messageHandlers";

vi.stubGlobal("self", globalThis);

const entry = { uuid: "u1", title: "Bank", database: { fileName: "a.kdbx" }, URLs: ["https://bank.example/"], fields: [] as any[] };

// Einträge nur für die Adresse, die der Browser selbst für den Frame meldet
describe("von der Seite gemeldete Adresse", () => {
    let port: any;
    let frame: any;
    let findLogins: any;
    let f: any;
    const send = (msg: any) => pageMessageHandler.call(port, msg);
    const search = (uri: string) => send({ findMatches: { uri } });
    const found = () => port.postMessage.mock.calls.map((c: any[]) => c[0]).find((m: any) => m.findMatchesResult)?.findMatchesResult;

    const connect = (url: string) => {
        port = { sender: { tab: { id: 7, url }, frameId: 0, url }, postMessage: vi.fn() };
        frame = { entries: [], urlEntries: [] };
        f.tabStates = new Map([[7, { frames: new Map([[0, frame]]), framePorts: new Map([[0, port]]) }]]);
    };

    beforeEach(() => {
        f = ferry as any;
        findLogins = vi.fn(async () => [entry]);
        f.findLogins = findLogins;
        f.persistentTabStates = new Map();
    });

    it.each([
        ["gleiche Adresse", "https://bank.example/login", "https://bank.example/login"],
        ["Seitenwechsel ohne Neuladen", "https://bank.example/start", "https://bank.example/konto/login?x=1#y"],
        ["Umlaut-Domain", "https://xn--mller-kva.example/", "https://müller.example/login"],
        ["Standardport ausgeschrieben", "https://bank.example/", "https://bank.example:443/"],
        ["eigener Port", "http://192.168.1.5:8080/", "http://192.168.1.5:8080/login"],
        ["lokale Datei", "file:///C:/test/login.html", "file:///C:/test/login.html#oben"]
    ])("%s: Einträge werden gesucht und geliefert", async (_name, browser, reported) => {
        connect(browser);
        await search(reported);
        expect(findLogins.mock.calls[0][0]).toBe(reported);
        expect(found()).toEqual([entry]);
        expect(frame.urlEntries).toEqual([entry]);
    });

    it.each([
        ["andere Website", "https://boese.example/", "https://bank.example/"],
        ["Subdomain", "https://x.bank.example/", "https://bank.example/"],
        ["anderes Protokoll", "http://bank.example/", "https://bank.example/"],
        ["anderer Port", "https://bank.example:8443/", "https://bank.example/"],
        ["Name im Benutzerteil", "https://boese.example/", "https://boese.example@bank.example/"],
        ["andere lokale Datei", "file:///C:/test/a.html", "file:///C:/test/b.html"],
        ["leerer Frame", "about:blank", "https://bank.example/"],
        ["srcdoc-Frame", "about:srcdoc", "https://bank.example/"],
        ["keine Adresse vom Browser", undefined, "https://bank.example/"],
        ["keine Adresse von der Seite", "https://bank.example/", undefined],
        ["ungültige Adresse", "https://bank.example/", "bank.example"]
    ])("%s: KeePass wird nicht gefragt", async (_name, browser, reported) => {
        connect(browser);
        frame.urlEntries = [entry];
        await search(reported);
        expect(findLogins).not.toHaveBeenCalled();
        expect(found()).toEqual([]);
        expect(frame.urlEntries).toEqual([]);
        // Auch die Werte des Eintrags bleiben damit gesperrt
        await send({ action: Action.RequestEntrySecrets, filledEntry: { uuid: "u1", dbFileName: "a.kdbx" } });
        expect(port.postMessage.mock.calls.at(-1)[0].entrySecrets).toBeNull();
    });

    it("Treffer der alten Seite landen nicht bei der neuen Seite im selben Frame", async () => {
        connect("https://bank.example/");
        let finish: (e: any[]) => void;
        f.findLogins = () => new Promise(resolve => (finish = resolve));
        const running = search("https://bank.example/");
        const next = { entries: [], urlEntries: [] as any[] };
        f.tabStates.get(7).frames.set(0, next);
        finish([entry]);
        await running;
        expect(next.urlEntries).toEqual([]);
    });

    it("Feldhinweise nur für die eigene Adresse", async () => {
        const rpcFind = vi.fn(async () => [entry]);
        f.rpc = { findLogins: rpcFind };
        f.store.state.connected = true;
        f.store.state.KeePassDatabases = [{ fileName: "a.kdbx" }];
        connect("https://boese.example/");
        await send({ fieldHints: { uri: "https://bank.example/" } });
        expect(rpcFind).not.toHaveBeenCalled();
        expect(findLogins).not.toHaveBeenCalled();
        expect(port.postMessage.mock.calls[0][0].fieldHintsResult).toEqual({ ids: [], names: [] });
    });

    it.each([
        ["eigene Adresse", "https://bank.example/login", true],
        ["Seitenwechsel ohne Neuladen", "https://bank.example/konto", true],
        ["fremde Adresse", "https://boese.example/", false]
    ])("abgeschickte Anmeldung, %s: Speichern-Hinweis nur mit Adresse vom Browser", async (_name, reported, offered) => {
        f.classifySubmittedData = vi.fn(async () => ({ kind: "new" }));
        f.configureBrowserActionIcon = vi.fn();
        connect("https://bank.example/login");
        const fields = [{ type: "text", value: "alice" }, { type: "password", value: "geheim" }];
        await send({ submittedData: { url: reported, fields, title: "Bank" } });
        expect(f.classifySubmittedData).toHaveBeenCalledTimes(offered ? 1 : 0);
        expect(f.persistentTabStates.get(7)?.items?.length ?? 0).toBe(offered ? 1 : 0);
    });

    it("Einmalcode nur mit Adresse vom Browser", async () => {
        f.store.state.connected = true;
        f.store.state.KeePassDatabases = [{ fileName: "a.kdbx" }];
        f.findTotpCode = vi.fn(async () => null);
        connect(undefined);
        await send({ action: Action.RequestOtp, url: "https://bank.example/" });
        expect(f.findTotpCode).not.toHaveBeenCalled();
    });
});
