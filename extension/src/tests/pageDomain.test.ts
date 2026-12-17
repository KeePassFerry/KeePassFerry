import { beforeEach, describe, expect, it, vi } from "vitest";
import { SiteConfig } from "../common/config";

// Seitenskript: Domain des eigenen Frames kommt vom Hintergrund (keine Public Suffix List in der Seite)
describe("Domain im Seitenskript", () => {
    beforeEach(() => {
        vi.resetModules();
    });

    it("liefert die vom Hintergrund gemeldete Domain für den eigenen Host", async () => {
        const { setPageDomain } = await import("../page/pageDomain");
        const { utils } = await import("../common/utils");
        setPageDomain("login.example.co.uk", "example.co.uk");
        expect(utils.psl.getDomain("login.example.co.uk")).toBe("example.co.uk");
    });

    it("fremder Host: keine Domain statt einer geratenen", async () => {
        await import("../page/pageDomain");
        const { utils } = await import("../common/utils");
        expect(utils.psl.getDomain("other.example.org")).toBeNull();
    });

    it("Website-Einstellung für die Domain greift auch im Seitenskript", async () => {
        const { setPageDomain } = await import("../page/pageDomain");
        const { configManager } = await import("../common/ConfigManager");
        setPageDomain("www.example.co.uk", "example.co.uk");
        configManager.addSiteConfigParameters(
            { preferredEntryUuid: "1111" } as SiteConfig,
            new URL("https://www.example.co.uk/"),
            "Domain",
            "Exact",
            "User"
        );
        expect(configManager.siteConfigFor("https://www.example.co.uk/login").preferredEntryUuid).toBe("1111");
    });
});
