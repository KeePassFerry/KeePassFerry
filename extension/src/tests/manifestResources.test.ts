/* eslint-disable camelcase */
import { afterEach, describe, expect, it, vi } from "vitest";

async function resourcesFor(target: string) {
    vi.resetModules();
    vi.stubEnv("BROWSER_TARGET", target);
    const { getManifest } = await import("../manifest");
    return (await getManifest()).web_accessible_resources as any[];
}

describe("Für Websites abrufbare Seiten der Erweiterung", () => {
    afterEach(() => vi.unstubAllEnvs());

    it("Chrome/Edge: nur die Panels, unter wechselnder Adresse", async () => {
        expect(await resourcesFor("chrome")).toEqual([{ resources: ["dist/panels/*"], matches: ["<all_urls>"], use_dynamic_url: true }]);
    });

    it("Firefox: ohne die Einstellung, die Adresse ist dort schon zufällig", async () => {
        expect(await resourcesFor("firefox")).toEqual([{ resources: ["dist/panels/*"], matches: ["<all_urls>"] }]);
    });
});
