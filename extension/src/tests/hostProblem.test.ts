import { describe, expect, it } from "vitest";
import { hostProblem, offlineTexts, pluginMissing } from "../common/hostProblem";

describe("hostProblem", () => {
    it("tells a blocked extension ID from a missing host", () => {
        expect(hostProblem("Access to the specified native messaging host is forbidden.")).toBe("forbidden");
        expect(hostProblem("Specified native messaging host not found.")).toBe("missing");
    });

    it("recognises the missing host in Firefox and offers the installation", () => {
        const firefox = "No such native application keepassferry";
        expect(hostProblem(firefox)).toBe("missing");
        expect(pluginMissing(firefox)).toBe(true);
        expect(pluginMissing(firefox, true)).toBe(false);
        expect(pluginMissing("Native host has exited.")).toBe(false);
        expect(pluginMissing(null)).toBe(false);
    });

    it("treats everything else as KeePass not running", () => {
        expect(hostProblem(null)).toBeNull();
        expect(hostProblem("Native host has exited.")).toBeNull();
        expect(offlineTexts(undefined)[0]).toBe("ferry_status_not_running");
    });
});

describe("offlineTexts bei anderem Kanal", () => {
    it("normale Erweiterung, KeePass auf Vorabversionen: Hinweis statt \"KeePass läuft nicht\"", () => {
        expect(offlineTexts(null, true)).toEqual(["ferry_status_other_channel_prerelease", "ferry_status_other_channel_prerelease_hint"]);
        expect(offlineTexts(null, false)[0]).toBe("ferry_status_not_running");
    });
});
