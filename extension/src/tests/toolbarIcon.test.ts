import { beforeEach, describe, expect, it, vi } from "vitest";
import { setToolbarIcon } from "../background/toolbarIcon";

// Oranges Symbol nur für etwas zu Speicherndes, Hinweise (Plugin-Update) als Punkt auf dem normalen Symbol
describe("setToolbarIcon", () => {
    const setIcon = vi.fn((_details: { path?: string; imageData?: unknown }) => undefined as Promise<void>);
    const fetched: string[] = [];
    const circles: [number, number][] = [];

    beforeEach(() => {
        setIcon.mockClear();
        fetched.length = 0;
        circles.length = 0;
        const ctx = new Proxy({}, {
            get: (_t, p) => (p === "getImageData" ? () => "bild" : p === "arc" ? (x: number, y: number) => circles.push([x, y]) : () => undefined),
            set: () => true
        });
        vi.stubGlobal("chrome", { action: { setIcon }, runtime: { getURL: (p: string) => p } });
        vi.stubGlobal("fetch", async (url: string) => {
            fetched.push(url);
            return { blob: async () => null as Blob };
        });
        vi.stubGlobal("createImageBitmap", async () => ({ close: () => undefined }));
        vi.stubGlobal("OffscreenCanvas", class { getContext() { return ctx; } });
    });

    it("nichts offen: normales Symbol, etwas zu speichern: orange, auch mit Hinweis", async () => {
        setToolbarIcon({ save: false, notice: false, glyph: null });
        await vi.waitFor(() => expect(setIcon).toHaveBeenLastCalledWith({ path: "/assets/images/48.png" }));
        setToolbarIcon({ save: true, notice: true, glyph: null });
        await vi.waitFor(() => expect(setIcon).toHaveBeenLastCalledWith({ path: "/assets/images/highlight-48.png" }));
    });

    it("Hinweis: Punkt auf dem normalen Symbol", async () => {
        setToolbarIcon({ save: false, notice: true, glyph: null });
        await vi.waitFor(() => expect(setIcon).toHaveBeenCalledWith({ imageData: { 16: "bild", 32: "bild" } }));
        expect(fetched).toEqual(["/assets/images/48.png"]);
        expect(circles.some(([x, y]) => x > 16 && y < 8)).toBe(true);
    });

    it("Hinweis ohne geöffnete Datenbank: nur die Plakette, kein Punkt", async () => {
        setToolbarIcon({ save: false, notice: true, glyph: "dash" });
        await vi.waitFor(() => expect(setIcon).toHaveBeenCalled());
        expect(circles.length).toBeGreaterThan(0);
        expect(circles.every(([x, y]) => x === y)).toBe(true);
    });

    it("langsam geladenes normales Symbol überschreibt das Schloss nicht", async () => {
        const shown: string[] = [];
        setIcon.mockImplementation(d => new Promise(r => setTimeout(() => {
            shown.push(d.path ? "normal" : "schloss");
            r();
        }, d.path ? 30 : 1)));
        setToolbarIcon({ save: false, notice: false, glyph: null });
        await vi.waitFor(() => expect(setIcon).toHaveBeenCalled());
        setToolbarIcon({ save: false, notice: false, glyph: "lock" });
        await new Promise(r => setTimeout(r, 80));
        setIcon.mockReset();
        expect(shown).toEqual(["normal", "schloss"]);
    });

    it("älteres Zeichnen überschreibt den neueren Zustand nicht", async () => {
        setToolbarIcon({ save: false, notice: true, glyph: "lock" });
        setToolbarIcon({ save: false, notice: false, glyph: null });
        await new Promise(r => setTimeout(r, 20));
        expect(setIcon.mock.calls).toEqual([[{ path: "/assets/images/48.png" }]]);
    });
});
