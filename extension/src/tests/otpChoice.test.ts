import { beforeEach, describe, expect, it, vi } from "vitest";

/*
Welcher Einmalcode gehört auf die Seite: der des zuletzt benutzten Eintrags oder des einzigen mit Einmalcode von selbst,
sonst Auswahl in der Liste am Codefeld
*/

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.mock("../background/otpSetup", async original => ({ ...(await original<any>()), isOtpSetupPending: async () => false }));
vi.stubGlobal("self", globalThis);

import { Action } from "../common/Action";
import { ferry } from "../background/KF";
import { iframeMessageHandler, pageMessageHandler } from "../background/messageHandlers";
import { forgetAutoFill } from "../background/otpRepeat";

const URL_ = "https://test.mailferry.de/sicherheit.php";
const TAB = 7;
const entry = (uuid: string, hasOtp = true) => ({ uuid, hasOtp, title: "Titel " + uuid, fields: [] as any[], URLs: ["https://mailferry.de/"], database: { fileName: "a.kdbx" } });
const f = ferry as any;
let port: any;
let frame: any;

function site(entries: any[], last?: string, minutesAgo = 1) {
    const codes: Record<string, string> = { live: "111111", test: "222222" };
    f.rpc = {
        findLogins: vi.fn(async () => entries),
        getTotp: vi.fn(async (uuid: string) => (codes[uuid] ? { code: codes[uuid], remainingSeconds: 20, period: 30 } : null))
    };
    f.persistentTabStates = new Map();
    if (last) f.persistentTabStates.set(TAB, { items: [], lastFilledEntry: { uuid: last, dbFileName: "a.kdbx", domain: "mailferry.de", at: Date.now() - minutesAgo * 60000 } });
}
const request = async (userInitiated = false) => {
    port.postMessage.mockClear();
    await pageMessageHandler.call(port, { action: Action.RequestOtp, userInitiated } as any);
    return port.postMessage.mock.calls.map((c: any[]) => c[0]);
};
const pick = async (uuid: string, frameId = 0) => {
    port.postMessage.mockClear();
    await iframeMessageHandler.call(port, { action: Action.FillPanelTarget, frameId, otpPick: true, otpFor: { uuid, dbFileName: "a.kdbx" } } as any);
    return port.postMessage.mock.calls.map((c: any[]) => c[0]).filter((m: any) => m.action === Action.FillOtp);
};

beforeEach(() => {
    forgetAutoFill(TAB);
    port = { sender: { tab: { id: TAB, url: URL_ }, frameId: 0, url: URL_ }, postMessage: vi.fn() };
    frame = { entries: [], urlEntries: [], otpEntries: [], embedding: null };
    f.tabStates = new Map([[TAB, { frames: new Map([[0, frame]]), framePorts: new Map([[0, port]]) }]]);
    Object.assign(f.store.state, { connected: true, KeePassDatabases: [{ fileName: "a.kdbx" }], ActiveKeePassDatabaseIndex: 0 });
});

describe("Einmalcode für die Seite", () => {
    it("zuletzt benutzter Eintrag: sein Code von selbst, auch wenn andere einen haben", async () => {
        site([entry("live"), entry("test")], "test");
        expect(await request()).toEqual([expect.objectContaining({ otpCode: "222222" })]);
        expect(f.rpc.findLogins).not.toHaveBeenCalled();
    });

    it("nur ein Eintrag mit Einmalcode: von selbst", async () => {
        site([entry("a", false), entry("live"), entry("b", false)]);
        expect(await request()).toEqual([expect.objectContaining({ otpCode: "111111" })]);
    });

    it("mehrere, keiner bekannt oder zu lange her: kein Code, nur Auswahl; Liste erst auf Klick", async () => {
        for (const last of [undefined, "test"]) {
            site([entry("live"), entry("a", false), entry("test")], last, 16);
            const [message, ...rest] = await request();
            expect(rest).toEqual([]);
            expect(message.otpCode).toBeUndefined();
            expect(message.otpChoices).toEqual({ count: 2, texts: ["", "Titel live", "", "Titel test"], related: 0, open: false });
            expect((await request(true))[0].otpChoices.open).toBe(true);
            expect(frame.otpEntries.map((e: any) => e.uuid)).toEqual(["live", "test"]);
        }
    });

    it("zuletzt benutzter Eintrag ohne Einmalcode: andere nur zur Auswahl, auch bei einem einzigen", async () => {
        site([entry("a", false), entry("live")], "a");
        const [message] = await request();
        expect(message.otpCode).toBeUndefined();
        expect(message.otpChoices.count).toBe(1);
    });

    it("kein Eintrag mit Einmalcode: keine Antwort", async () => {
        site([entry("a", false)]);
        expect(await request()).toEqual([]);
    });

    it("sucht ohne Passwörter", async () => {
        site([entry("live")]);
        await request();
        expect(f.rpc.findLogins.mock.calls[0].at(-1)).toBe(true);
    });
});

describe("Auswahl in der Liste", () => {
    it("trägt den Code ein und nimmt den Eintrag danach von selbst", async () => {
        site([entry("live"), entry("test")]);
        await request(true);
        expect(await pick("test")).toEqual([expect.objectContaining({ otpCode: "222222", otpPicked: true, otpRemaining: 20 })]);
        // Seite lädt nach dem Absenden neu: denselben Code nicht noch einmal von selbst
        expect(await request()).toEqual([{ action: Action.FillOtp, otpIconOnly: true }]);
        forgetAutoFill(TAB);
        expect(await request()).toEqual([expect.objectContaining({ otpCode: "222222" })]);
    });

    it("nur Einträge, die für diesen Frame angeboten wurden", async () => {
        site([entry("live"), entry("test")]);
        expect(await pick("test")).toEqual([]);
        await request(true);
        expect(await pick("fremd")).toEqual([]);
        expect(await pick("test", 5)).toEqual([]);
        f.forgetMatchedEntries();
        expect(await pick("test")).toEqual([]);
        expect(f.persistentTabStates.get(TAB)?.lastFilledEntry).toBeUndefined();
    });
});
