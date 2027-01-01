import { describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.stubGlobal("self", globalThis);

import { jsonrpcClient } from "../background/jsonrpcClient";
import { NEEDED_VERSION_FEATURE, RECOMMENDED_PLUGIN_VERSION, UPDATE_TO_VERSION_FEATURE, pluginUpdateParams } from "../common/FeatureFlags";

// Anzeige in der Update-Überprüfung von KeePass
describe("nötige Plugin-Version melden", () => {
    async function sent(features: string[] | null) {
        const request = vi.fn(async () => [{ resultWrapper: { result: true } }]);
        const c = Object.create(jsonrpcClient.prototype) as jsonrpcClient;
        c.pluginClient = { request, getUpdateSessionManager: () => (features ? { features: () => features } : null) } as any;
        await c.reportNeededPluginVersion();
        return request.mock.calls.map((call: any[]) => call.slice(1));
    }

    it("nennt genau die Version, die „Jetzt aktualisieren“ installiert", async () => {
        const calls = await sent([NEEDED_VERSION_FEATURE]);
        expect(calls).toEqual([["ReportNeededPluginVersion", [RECOMMENDED_PLUGIN_VERSION]]]);
        expect(calls[0][1]).toEqual(pluginUpdateParams([UPDATE_TO_VERSION_FEATURE]));
    });

    it("ruft ältere Plugins nicht auf, sie kennen den Aufruf nicht", async () => {
        expect(await sent(["KEEPASSFERRY_VERSION_1.0.56"])).toEqual([]);
        expect(await sent(null)).toEqual([]);
    });
});
