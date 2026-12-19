import { describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.stubGlobal("self", globalThis);

import { jsonrpcClient } from "../background/jsonrpcClient";

// userVerified nur an Plugins, die den Wert annehmen (ab 1.0.55); ältere lehnen eine andere Anzahl Werte ab
describe("Passkey-Aufrufe je Plugin-Version", () => {
    function client(version: string) {
        const request = vi.fn(async () => [{ resultWrapper: { result: { status: "ok" } } }]);
        const c = Object.create(jsonrpcClient.prototype) as jsonrpcClient;
        c.pluginClient = {
            request,
            getPrimarySessionManager: () => ({}),
            nativeSessionManager: { features: () => ["KEEPASSFERRY_VERSION_" + version] }
        } as any;
        return { c, sent: () => (request.mock.calls[0] as any[])[2] as any[] };
    }

    it.each([["1.0.51", 4], ["1.0.54", 4], ["1.0.55", 5], ["1.1.0", 5]])("Anmelden, Plugin %s: %i Werte", async (version, count) => {
        const { c, sent } = client(version);
        await c.passkeyGetAssertion("u", "db", "example.com", "hash", false);
        expect(sent()).toHaveLength(count);
        if (count === 5) expect(sent()[4]).toBe(false);
    });

    it.each([["1.0.54", 8, 9], ["1.0.55", 9, 10]])("Anlegen, Plugin %s: %i bzw. %i Werte", async (version, plain, inGroup) => {
        const a = client(version);
        await a.c.passkeyCreate("rp", "Shop", "id", "alice", "https://example.com", "", "db", false, true);
        expect(a.sent()).toHaveLength(plain);
        const b = client(version);
        await b.c.passkeyCreateInGroup("rp", "Shop", "id", "alice", "https://example.com", "", "db", false, "group", true);
        expect(b.sent()).toHaveLength(inGroup);
        expect(b.sent()[8]).toBe("group");
    });
});
