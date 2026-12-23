import "../common/psl";
import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/KF", () => ({ ferry: {} }));
import { ferry } from "../background/KF";
import { fillPageField, onFieldsAvailable, queryPageFields } from "../background/pageFields";
import { foreignEmbedding, sandboxedEmbedding } from "../common/foreignEmbedding";
import { Action } from "../common/Action";

const TOP = "https://shop.de/";
const target = { id: "kdnr", name: "kdnr" };
let sent: Record<number, any[]>;

// Frames des Tabs: Adresse, ob das Feld da ist, ob er in einer Sandbox läuft
function tab(frames: { url: string; has?: boolean; sandboxed?: boolean; silent?: boolean }[]) {
    sent = {};
    const framePorts = new Map<number, any>();
    const states = new Map<number, any>();
    frames.forEach((f, id) => {
        sent[id] = [];
        const has = f.has !== false;
        states.set(id, { embedding: f.sandboxed ? sandboxedEmbedding(f.url, TOP) : id ? foreignEmbedding(f.url, TOP) : null });
        framePorts.set(id, {
            postMessage: (m: any) => {
                if (m.action !== Action.QueryFields) sent[id].push(m);
                else if (!f.silent) onFieldsAvailable(m.queryId, id, { username: has, password: has, otp: has }, (m.queryTargets ?? []).map(() => has));
            }
        });
    });
    Object.assign(ferry, {
        tabStates: new Map([[1, { framePorts, frames: states }]]),
        persistentTabStates: new Map(),
        foreignEmbeddingOf: (_t: number, id: number) => states.get(id)?.embedding ?? null,
        rpc: {
            getTotp: vi.fn(async () => ({ code: "123456", remainingSeconds: 20, period: 30 })),
            getEntryFieldValue: vi.fn(async () => "4711")
        }
    });
}
const fill = (kind: any = "password", custom?: any, confirmed?: any) => fillPageField(1, kind, "u1", "db", "geheim", custom, confirmed);
const receivers = () => Object.keys(sent).filter(id => sent[+id].length > 0).map(Number);

beforeEach(() => {
    vi.stubGlobal("self", globalThis);
    vi.stubGlobal("chrome", { tabs: { get: async () => ({ url: TOP }) } });
});

describe("In die Seite eintragen: welche Frames den Wert bekommen", () => {
    const ways: [string, any, any][] = [
        ["Benutzername", "username", undefined],
        ["Passwort", "password", undefined],
        ["Einmalcode", "otp", undefined],
        ["eigenes Feld", undefined, { field: "Kundennummer", target }]
    ];

    it.each(ways)("%s: Seite und Frames derselben Website, nicht die fremde und nicht die Sandbox", async (_n, kind, custom) => {
        tab([{ url: TOP }, { url: "https://werbung.de/" }, { url: "https://login.shop.de/" }, { url: TOP, sandboxed: true }]);
        expect(await fill(kind, custom)).toEqual({ filled: true });
        expect(receivers()).toEqual([0, 2]);
        expect(sent[0][0].fillConfirmed).toBeUndefined();
    });

    it.each(ways)("%s: nur in der fremden Seite wird nachgefragt, ohne den Wert zu holen", async (_n, kind, custom) => {
        tab([{ url: TOP, has: false }, { url: "https://anbieter.de/" }, { url: "https://werbung.de/" }]);
        const result = await fill(kind, custom);
        expect(result).toEqual({ filled: false, ask: { frameId: 1, site: "anbieter.de", top: "shop.de" } });
        expect(receivers()).toEqual([]);
        expect(ferry.rpc.getTotp).not.toHaveBeenCalled();
        expect(ferry.rpc.getEntryFieldValue).not.toHaveBeenCalled();

        expect(await fill(kind, custom, { frameId: 1, site: "anbieter.de" })).toEqual({ filled: true });
        expect(receivers()).toEqual([1]);
        expect(sent[1][0].fillConfirmed).toBe(true);
        expect(ferry.persistentTabStates.get(1).lastFilledEntry.domain).toBe("anbieter.de");
    });

    it("zeigt der bestätigte Frame inzwischen eine andere Website, wird erneut nachgefragt", async () => {
        tab([{ url: TOP, has: false }, { url: "https://werbung.de/" }]);
        expect((await fill("password", undefined, { frameId: 1, site: "anbieter.de" })).ask.site).toBe("werbung.de");
        expect(receivers()).toEqual([]);
    });

    it("Frame lädt während der Abfrage in KeePass eine andere Website: kein Wert", async () => {
        tab([{ url: TOP, has: false }, { url: "https://anbieter.de/" }]);
        (ferry.rpc.getTotp as any).mockImplementation(async () => {
            ferry.tabStates.get(1).frames.get(1).embedding = foreignEmbedding("https://werbung.de/", TOP);
            return { code: "123456", remainingSeconds: 20, period: 30 };
        });
        await fill("otp", undefined, { frameId: 1, site: "anbieter.de" });
        expect(receivers()).toEqual([]);
    });

    it("zugehörige Domains gelten nicht als fremd", async () => {
        tab([{ url: TOP, has: false }, { url: TOP }]);
        ferry.tabStates.get(1).frames.get(1).embedding = foreignEmbedding("https://idmsa.apple.com/", "https://www.icloud.com/");
        expect(await fill()).toEqual({ filled: true });
    });

    it.each(ways)("%s: nur in der Sandbox wird ebenso nachgefragt", async (_n, kind, custom) => {
        tab([{ url: TOP, has: false }, { url: TOP, sandboxed: true }]);
        expect(await queryPageFields(1, [target])).toEqual({ username: true, password: true, otp: true, targetsFound: [true] });
        expect(await fill(kind, custom)).toEqual({ filled: false, ask: { frameId: 1, site: "shop.de", top: "shop.de", sandboxed: true } });
        expect(receivers()).toEqual([]);
        expect(await fill(kind, custom, { frameId: 1, site: "shop.de", sandboxed: true })).toEqual({ filled: true });
        expect(receivers()).toEqual([1]);
        expect(sent[1][0].fillConfirmed).toBe(true);
    });

    it("Bestätigung für eine eingebettete Seite gilt nicht für eine Sandbox unter derselben Adresse", async () => {
        tab([{ url: TOP, has: false }, { url: "https://anbieter.de/", sandboxed: true }]);
        expect((await fill("password", undefined, { frameId: 1, site: "anbieter.de" })).ask.sandboxed).toBe(true);
        expect(receivers()).toEqual([]);
    });

    it("Knopf erscheint auch, wenn nur die fremde Seite das Feld hat; ein stummer Frame hält nicht auf", async () => {
        tab([{ url: TOP, has: false }, { url: "https://anbieter.de/" }, { url: "https://werbung.de/", silent: true }]);
        expect(await queryPageFields(1, [target])).toEqual({ username: true, password: true, otp: true, targetsFound: [true] });
    });
});
