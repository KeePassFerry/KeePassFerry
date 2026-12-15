import { describe, expect, it } from "vitest";
import { PRERELEASE_CHANNEL_FEATURE, RECOMMENDED_PLUGIN_VERSION, isOtherChannel, pluginIsOutdated, pluginUpdateAvailable, pluginVersionAtLeast } from "../common/FeatureFlags";

const f = (v: string) => (v ? ["KEEPASSFERRY_BASE", "KEEPASSFERRY_VERSION_" + v] : ["KEEPASSFERRY_BASE"]);

describe("pluginVersionAtLeast", () => {
    it("vergleicht Versionsnummern numerisch", () => {
        expect(pluginVersionAtLeast(f("1.0.8"), "1.0.8")).toBe(true);
        expect(pluginVersionAtLeast(f("1.0.10"), "1.0.8")).toBe(true);
        expect(pluginVersionAtLeast(f("1.1"), "1.0.8")).toBe(true);
        expect(pluginVersionAtLeast(f("1.0.7"), "1.0.8")).toBe(false);
        expect(pluginVersionAtLeast(f("0.9.9"), "1.0.8")).toBe(false);
    });

    it("Plugin ohne Versionsangabe (vor 1.0.4) gilt als zu alt", () => {
        expect(pluginVersionAtLeast(f(null), "1.0.4")).toBe(false);
        expect(pluginIsOutdated(f(null))).toBe(true);
    });
});

describe("pluginUpdateAvailable", () => {
    it("Plugin älter als die empfohlene Version: Update anbieten", () => {
        expect(pluginUpdateAvailable(f("1.0.0"))).toBe(true);
        expect(pluginUpdateAvailable(f(RECOMMENDED_PLUGIN_VERSION))).toBe(false);
    });

    it("Plugin neuer als empfohlen: kein Hinweis", () => {
        expect(pluginUpdateAvailable(f("99.0.0"))).toBe(false);
    });

    it("Plugin ohne Versionsangabe: Update anbieten", () => {
        expect(pluginUpdateAvailable(f(null))).toBe(true);
    });
});

describe("isOtherChannel (normale Erweiterung, Testlauf ohne __PRERELEASE__)", () => {
    it("KeePass ohne Vorabversionen: diese Erweiterung ist zuständig", () => {
        expect(isOtherChannel(f("1.0.51"))).toBe(false);
        expect(isOtherChannel([])).toBe(false);
    });

    it("KeePass auf Vorabversionen eingestellt: die Prerelease-Erweiterung übernimmt", () => {
        expect(isOtherChannel([...f("1.0.51"), PRERELEASE_CHANNEL_FEATURE])).toBe(true);
    });
});
