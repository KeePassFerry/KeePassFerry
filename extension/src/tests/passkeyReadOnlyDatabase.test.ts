import { beforeEach, describe, expect, it, vi } from "vitest";

const { ferry } = vi.hoisted(() => ({ ferry: {} as any }));
vi.mock("../background/KF", () => ({ ferry }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.mock("../common/ConfigManager", () => ({ configManager: { current: {} } }));

import { finishPasskey, preparePasskey } from "../background/passkeys";

const port = () => ({ sender: { url: "https://example.com/", tab: { id: 1, url: "https://example.com/" } }, postMessage: vi.fn() }) as any;
const request = { rp: { id: "example.com", name: "Shop" }, user: { id: "dXNlcg", name: "alice" }, challenge: "AAAA" };
const entryIn = (dbFileName: string) => ({ uuid: "e-" + dbFileName, dbFileName, title: "Shop", username: "alice", hasPasskey: false, rpMatch: true });
const database = (fileName: string, readOnly: boolean) => ({ fileName, name: fileName, readOnly, root: { uuid: "r-" + fileName, title: fileName, groups: [] as any[] } });

function open(...databases: any[]) {
    Object.assign(ferry, {
        persistentTabStates: new Map(),
        unlockAndWait: vi.fn(async () => true),
        notifyDatabaseReadOnly: vi.fn(),
        store: { state: { connected: true, KeePassDatabases: databases, ActiveKeePassDatabaseIndex: 0 } },
        rpc: {
            passkeyFind: vi.fn(async () => []),
            passkeyCandidates: vi.fn(async () => databases.map(d => entryIn(d.fileName))),
            findLogins: vi.fn(async () => []),
            passkeyCreate: vi.fn(async () => ({ status: "readonly" })),
            pluginClient: { nativeSessionManager: { features: () => ["KEEPASSFERRY_PASSKEY_GROUP"] } }
        }
    });
}

describe("Passkey anlegen bei schreibgeschützter Datenbank", () => {
    beforeEach(() => vi.clearAllMocks());

    it("nur schreibgeschützte offen: kein Dialog, Browser bzw. Windows übernimmt", async () => {
        open(database("geteilt.kdbx", true));
        expect(await preparePasskey(port(), "create", request)).toMatchObject({ result: "fallback", grund: "nur schreibgeschützte datenbanken" });
    });

    it("gemischt: nur Einträge der beschreibbaren Datenbank", async () => {
        open(database("geteilt.kdbx", true), database("eigene.kdbx", false));
        const res: any = await preparePasskey(port(), "create", request);
        expect(res.result).toBe("choose");
        expect(res.candidates.map((c: any) => c.dbFileName)).toEqual(["eigene.kdbx"]);
    });

    it("anmelden geht auch aus einer schreibgeschützten Datenbank", async () => {
        open(database("geteilt.kdbx", true));
        ferry.rpc.passkeyFind = vi.fn(async () => [{ ...entryIn("geteilt.kdbx"), hasPasskey: true }]);
        expect(await preparePasskey(port(), "get", { rpId: "example.com", challenge: "AAAA" })).toMatchObject({ result: "choose" });
    });

    it("Plugin lehnt beim Speichern ab: Hinweis, kein Passkey für die Website", async () => {
        open(database("eigene.kdbx", false));
        const p = port();
        const res: any = await preparePasskey(p, "create", request);
        expect(await finishPasskey(p, res.prepareId, { uuid: res.candidates[0].uuid, dbFileName: "eigene.kdbx" })).toEqual({ result: "error" });
        expect(ferry.notifyDatabaseReadOnly).toHaveBeenCalledOnce();
    });
});
