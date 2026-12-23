import { beforeEach, describe, expect, it, vi } from "vitest";

const clipboard = { text: "" };
vi.mock("../common/copyStringToClipboard", async orig => ({
    ...(await orig<typeof import("../common/copyStringToClipboard")>()),
    readClipboardText: vi.fn(async () => clipboard.text),
    clearClipboardText: vi.fn(async () => {
        clipboard.text = "";
        return true;
    })
}));

import { configManager } from "../common/ConfigManager";
import { clipboardHash } from "../common/copyStringToClipboard";
import { CLEAR_CLIPBOARD_ALARM, clearClipboardIfUnchanged, scheduleClipboardClear } from "../background/clipboardClear";

// Zwischenablage leeren: nur mit Einstellung und Leseerlaubnis, nur wenn noch derselbe Wert drinsteht
describe("Zwischenablage leeren", () => {
    let session: Record<string, unknown>;
    let granted: boolean;
    let alarms: { name: string; when: number }[];

    beforeEach(() => {
        session = {};
        granted = true;
        alarms = [];
        const chrome = (globalThis as any).chrome;
        chrome.permissions = { contains: vi.fn(async () => granted) };
        chrome.alarms = { create: vi.fn(async (name: string, info: { when: number }) => alarms.push({ name, when: info.when })) };
        chrome.storage.session = {
            set: vi.fn(async (o: Record<string, unknown>) => Object.assign(session, o)),
            get: vi.fn(async (k: string) => ({ [k]: session[k] })),
            remove: vi.fn(async (k: string) => delete session[k])
        };
        configManager.current.ferryClearClipboardSeconds = 60;
    });

    it("merkt nur den Hashwert und stellt den Zeitgeber", async () => {
        const before = Date.now();
        await scheduleClipboardClear(await clipboardHash("geheim"));
        expect(Object.values(session)).toEqual([await clipboardHash("geheim")]);
        expect(JSON.stringify(session)).not.toContain("geheim");
        expect(alarms[0].name).toBe(CLEAR_CLIPBOARD_ALARM);
        expect(alarms[0].when).toBeGreaterThanOrEqual(before + 60000);
    });

    it("leert, wenn noch derselbe Wert drinsteht", async () => {
        await scheduleClipboardClear(await clipboardHash("geheim"));
        clipboard.text = "geheim";
        await clearClipboardIfUnchanged();
        expect(clipboard.text).toBe("");
    });

    it("lässt selbst Kopiertes stehen", async () => {
        await scheduleClipboardClear(await clipboardHash("geheim"));
        clipboard.text = "anderer Text";
        await clearClipboardIfUnchanged();
        expect(clipboard.text).toBe("anderer Text");
    });

    it("ohne Einstellung oder Leseerlaubnis passiert nichts", async () => {
        configManager.current.ferryClearClipboardSeconds = 0;
        await scheduleClipboardClear(await clipboardHash("geheim"));
        expect(alarms).toEqual([]);
        configManager.current.ferryClearClipboardSeconds = 60;
        granted = false;
        await scheduleClipboardClear(await clipboardHash("geheim"));
        expect(alarms).toEqual([]);
        expect(session).toEqual({});
    });

    it("nimmt nur Hashwerte an", async () => {
        await scheduleClipboardClear("geheim");
        expect(alarms).toEqual([]);
    });
});
