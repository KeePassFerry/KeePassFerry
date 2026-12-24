import "../common/psl";
import { beforeEach, describe, expect, it, vi } from "vitest";

/*
Bilder, deren Adresse die Website vorgibt (QR-Code, Website-Symbol): Cookies nur an die Herkunft der Seite selbst,
nie an eine Adresse, auf die weitergeleitet wird. Nachgespielt wird das fetch einer Erweiterung mit Host-Berechtigung:
ohne credentials "omit" gehen Cookies an jede Station.
*/
vi.mock("../background/KF", () => ({ ferry: { store: { state: { connected: true, KeePassDatabases: [{}] } }, tabStates: new Map() } }));
vi.stubGlobal("self", globalThis);
vi.stubGlobal("chrome", {
    runtime: { id: "test", getManifest: () => ({ version: "0" }) },
    storage: { onChanged: { addListener: () => undefined }, session: { get: async () => ({}), set: async () => undefined } }
});

const PAGE = "https://seite.test/konto";
const redirects: Record<string, string> = {
    "https://seite.test/fremd.png": "https://andere.test/bild.png",
    "https://seite.test/intern.png": "https://seite.test/bild.png"
};
let requests: { url: string; cookies: boolean }[] = [];

beforeEach(() => {
    requests = [];
    vi.stubGlobal("fetch", async (url: string, init: RequestInit = {}) => {
        for (;;) {
            requests.push({ url, cookies: init.credentials !== "omit" });
            if (!redirects[url]) return { blob: async () => new Blob(["bild"]) };
            if (init.redirect === "error") throw new TypeError("Failed to fetch");
            url = redirects[url];
        }
    });
    // Dekodieren ist nicht Teil des Tests
    vi.stubGlobal("createImageBitmap", async () => {
        throw new Error("kein Bild");
    });
});

const loaders: [string, (src: string) => Promise<unknown>][] = [
    [
        "QR-Code der Seite",
        async src => {
            const { handleOtpSetupCandidate } = await import("../background/otpSetup");
            return handleOtpSetupCandidate(1, PAGE, { otpQrImages: [src], otpQrRects: [] } as any);
        }
    ],
    ["Website-Symbol beim Speichern", async src => (await import("../background/tabFavicon")).tabFaviconPng(src, PAGE)],
    ["Website-Symbol im Popup", async src => (await import("../popup/favicon")).fetchFavicon(src, PAGE)]
];

describe.each(loaders)("%s", (_name, load) => {
    it("eigene Herkunft ohne Weiterleitung: mit Cookies, ein Abruf", async () => {
        await load("https://seite.test/bild.png");
        expect(requests).toEqual([{ url: "https://seite.test/bild.png", cookies: true }]);
    });

    it.each(Object.keys(redirects))("Weiterleitung (%s): Ziel nur ohne Cookies", async src => {
        await load(src);
        const target = requests.filter(r => r.url === redirects[src]);
        expect(target).toEqual([{ url: redirects[src], cookies: false }]);
    });

    it("andere Herkunft: ohne Cookies", async () => {
        await load("https://andere.test/bild.png");
        expect(requests).toEqual([{ url: "https://andere.test/bild.png", cookies: false }]);
    });
});
