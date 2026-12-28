import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));

import { Action } from "../common/Action";
import { ferry } from "../background/KF";
import { pageMessageHandler } from "../background/messageHandlers";
import { forgetAutoFill } from "../background/otpRepeat";

vi.stubGlobal("self", globalThis);

// Eintrag nur für https, Seite über http: Einmalcode erst nach einem Klick, wie beim Passwort
describe("Einmalcode auf unverschlüsselten Seiten", () => {
    let port: any;
    let f: any;
    let byId: any[];
    const entry = (...URLs: string[]) => ({ uuid: "u1", hasOtp: true, database: { fileName: "a.kdbx" }, URLs });
    const answer = () => port.postMessage.mock.calls.at(-1)?.[0];

    const setup = (pageUrl: string, entries: any[], lastDomain?: string) => {
        port = { sender: { tab: { id: 7, url: pageUrl }, frameId: 0, url: pageUrl }, postMessage: vi.fn() };
        byId = entries;
        f.rpc = {
            getTotp: vi.fn(async () => ({ code: "123456", remainingSeconds: 20, period: 30 })),
            findLogins: vi.fn(async (_url: string, _realm: string, uuid: string) => (uuid ? byId : entries))
        };
        f.persistentTabStates = new Map(
            lastDomain ? [[7, { items: [], lastFilledEntry: { uuid: "u1", dbFileName: "a.kdbx", domain: lastDomain, at: Date.now() } }]] : []
        );
    };
    const request = (userInitiated?: boolean) => pageMessageHandler.call(port, { action: Action.RequestOtp, url: port.sender.url, userInitiated });

    beforeEach(() => {
        f = ferry as any;
        forgetAutoFill(7);
        f.store.state.connected = true;
        f.store.state.KeePassDatabases = [{ fileName: "a.kdbx" }];
        f.tabStates = new Map();
        f.foreignEmbeddingOf = () => null;
        (chrome as any).storage = { ...(chrome as any).storage, session: { get: async () => ({}), set: async () => undefined } };
    });

    describe.each([
        ["über die Adresse gefunden", undefined],
        ["zuletzt ausgefüllter Eintrag", "bank.example"]
    ])("%s", (_name, last) => {
        it("https-Eintrag auf http-Seite: nur das Symbol, kein Code", async () => {
            setup("http://bank.example/code", [entry("https://bank.example/")], last);
            await request();
            expect(answer()).toEqual({ action: Action.FillOtp, otpIconOnly: true });
        });

        it("nach einem Klick kommt der Code", async () => {
            setup("http://bank.example/code", [entry("https://bank.example/")], last);
            await request(true);
            expect(answer().otpCode).toBe("123456");
        });

        it.each([
            ["https-Seite", "https://bank.example/code", ["https://bank.example/"]],
            ["auch für http gespeichert", "http://bank.example/code", ["https://bank.example/", "http://bank.example/"]],
            ["ohne Protokoll gespeichert", "http://bank.example/code", ["bank.example"]]
        ])("%s: Code wie bisher von selbst", async (_case, page, urls) => {
            setup(page, [entry(...urls)], last);
            await request();
            expect(answer().otpCode).toBe("123456");
        });
    });

    it("zuletzt ausgefüllter Eintrag nicht lesbar: auf http nur das Symbol", async () => {
        setup("http://bank.example/code", [], "bank.example");
        await request();
        expect(answer()).toEqual({ action: Action.FillOtp, otpIconOnly: true });
    });
});
