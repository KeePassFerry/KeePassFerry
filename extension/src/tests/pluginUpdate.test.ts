import { describe, expect, it } from "vitest";
import pkg from "../../package.json";
import { RECOMMENDED_PLUGIN_VERSION, UPDATE_TO_VERSION_FEATURE, pluginNotice, pluginUpdateAvailable, pluginUpdateParams } from "../common/FeatureFlags";
import { PLUGIN_RELEASE_PAGE, PLUGIN_SETUP_URL } from "../common/pluginDownload";

describe("Plugin-Update aus der Erweiterung", () => {
    it("tells a new plugin which version this extension needs", () => {
        expect(pluginUpdateParams(["KEEPASSFERRY_VERSION_1.0.53", UPDATE_TO_VERSION_FEATURE])).toEqual([RECOMMENDED_PLUGIN_VERSION]);
    });

    it("offers the update to every older plugin and calls it without parameters, as it expects", () => {
        for (const v of ["1.0.8", "1.0.48", "1.0.50", "1.0.51", "1.0.52"]) {
            expect(pluginUpdateAvailable(["KEEPASSFERRY_VERSION_" + v])).toBe(true);
            expect(pluginUpdateParams(["KEEPASSFERRY_VERSION_" + v])).toEqual([]);
        }
        expect(pluginUpdateParams(undefined)).toEqual([]);
    });

    it("downloads exactly the needed version, never a version newer than the extension", () => {
        expect(PLUGIN_SETUP_URL).toBe(
            `https://github.com/KeePassFerry/KeePassFerry/releases/download/v${RECOMMENDED_PLUGIN_VERSION}/KeePassFerry-Setup.exe`
        );
        expect(PLUGIN_RELEASE_PAGE.endsWith("/v" + RECOMMENDED_PLUGIN_VERSION)).toBe(true);
        const comparable = (v: string) => v.split(".").reduce((n, part) => n * 100000 + Number(part), 0);
        expect(comparable(RECOMMENDED_PLUGIN_VERSION)).toBeLessThanOrEqual(comparable(pkg.version));
    });
});

describe("pluginNotice", () => {
    const running = (v: string) => ["KEEPASSFERRY_VERSION_" + v];
    it("schlägt den Neustart vor, wenn die passende Version schon installiert ist", () => {
        expect(pluginNotice(running("1.0.52"), RECOMMENDED_PLUGIN_VERSION)).toBe("restart");
        expect(pluginNotice(running(RECOMMENDED_PLUGIN_VERSION), "99.0.0")).toBe("restart");
    });
    it("bleibt beim Update, wenn die installierte Version dieser Erweiterung nicht reicht", () => {
        expect(pluginNotice(running("1.0.50"), "1.0.51")).toBe("update");
        expect(pluginNotice(running("1.0.50"), "")).toBe("update");
    });
    it("zeigt nichts, wenn das Plugin aktuell ist", () => {
        expect(pluginNotice(running(RECOMMENDED_PLUGIN_VERSION), "")).toBeNull();
    });
});
