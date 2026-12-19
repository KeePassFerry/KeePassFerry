import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));

import { ferry } from "../background/KF";
import { pageMessageHandler } from "../background/messageHandlers";
import { issuePanelToken } from "../background/panelTokens";
import * as types from "../store/mutation-types";

vi.stubGlobal("self", globalThis);
const EXT = "chrome-extension://abc/";

// Popup und Panels bekommen Daten nur, wenn die Verbindung laut Browser von ihrer eigenen Seite kommt
describe("Absender einer Verbindung", () => {
    let f: any;
    const connect = async (name: string, url: string, tab?: any) => {
        const port: any = {
            name,
            sender: { id: "abc", url, tab, frameId: 3 },
            postMessage: vi.fn(),
            disconnect: vi.fn(),
            onMessage: { addListener: vi.fn() },
            onDisconnect: { addListener: vi.fn() }
        };
        await f.onPortConnected(port);
        return port;
    };
    const rejected = (port: any) => {
        expect(port.postMessage).not.toHaveBeenCalled();
        expect(port.onMessage.addListener).not.toHaveBeenCalled();
        expect(port.disconnect).toHaveBeenCalled();
    };

    beforeEach(() => {
        f = ferry as any;
        // Wie Chromium mit use_dynamic_url: die Panel-Seiten bekommen eine wechselnde Adresse, der Absender nennt die feste
        (chrome.runtime as any).getURL = (p: string) =>
            (p.startsWith("dist/panels/") ? "chrome-extension://wechselnd/" : EXT) + p.replace(/^\//, "");
        f.siteEntriesForPopup = vi.fn(async () => []);
        f.configureBrowserActionIcon = vi.fn();
        f.foregroundTabId = 7;
        f.tabStates = new Map([[7, { frames: new Map([[0, { entries: [], urlEntries: [] }]]), framePorts: new Map(), ourIframePorts: new Map() }]]);
    });

    it.each(["dist/popup/index.html", "dist/popup/index.html?save=1"])("Popup %s wird angenommen", async page => {
        const port = await connect("browserPopup", EXT + page);
        expect(port.postMessage.mock.calls[0][0].initialState).toBeTruthy();
        expect(port.disconnect).not.toHaveBeenCalled();
    });

    it.each([
        ["Website", "https://boese.example/"],
        ["Adresse der Erweiterung nur im Pfad", "https://boese.example/" + EXT + "dist/popup/index.html"],
        ["andere Erweiterung", "chrome-extension://xyz/dist/popup/index.html"],
        ["Panel", EXT + "dist/panels/panels.html"],
        ["keine Adresse", undefined]
    ])("als Popup gemeldet, aber %s: abgewiesen", async (_name, url) => {
        const before = f.browserPopupPort;
        rejected(await connect("browserPopup", url, { id: 7 }));
        expect(f.browserPopupPort).toBe(before);
    });

    it.each(["panels", "panelsLegacy"])("%s mit Schlüssel wird angenommen", async page => {
        const port = await connect("iframe_0_" + issuePanelToken(7), EXT + `dist/panels/${page}.html?panel=x`, { id: 7 });
        expect(port.postMessage.mock.calls[0][0].initialState).toBeTruthy();
    });

    it("als Panel gemeldet, aber eine Website: auch mit Schlüssel abgewiesen", async () => {
        rejected(await connect("iframe_0_" + issuePanelToken(7), "https://boese.example/", { id: 7 }));
    });

    it("Websites ändern den Zustand der Erweiterung nicht", async () => {
        f.store.state.connected = false;
        const port: any = { sender: { tab: { id: 7 }, frameId: 0, url: "https://boese.example/" }, postMessage: vi.fn() };
        await pageMessageHandler.call(port, { mutation: { type: types.updateConnected, payload: true } } as any);
        expect(f.store.state.connected).toBe(false);
    });
});
