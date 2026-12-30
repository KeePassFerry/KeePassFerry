import "../common/psl";
import { beforeEach, expect, it, vi } from "vitest";

vi.mock("../background/KF", () => ({ ferry: {} }));
vi.stubGlobal("self", globalThis);
const session: Record<string, any> = {};
vi.stubGlobal("chrome", {
    runtime: { id: "test", getManifest: () => ({ version: "0" }) },
    storage: {
        onChanged: { addListener: () => undefined },
        session: { get: async () => session, set: async (data: any) => void Object.assign(session, data) }
    },
    tabs: { get: async () => ({ url: "https://konto.shop.de/" }) }
});

const { ferry } = await import("../background/KF");
const { dismissOtpSetup, getOtpSetupForPopup, getOtpSetupSummary, handleOtpSetupCandidate, hasPendingOtpSetup, forgetOtpSetup, offerPendingOtpSetup } =
    await import("../background/otpSetup");
const { Action } = await import("../common/Action");

const PAGE = "https://konto.shop.de/sicherheit";
const SECRET = "JBSWY3DPEHPK3PXP";
const uri = (secret = SECRET, issuer = "Shop") => `otpauth://totp/${issuer}:a?secret=${secret}&issuer=${issuer}`;
const found = (otpUri: string, manual = false) => handleOtpSetupCandidate(1, PAGE, { otpUri, manual } as any);
let notices: number;

beforeEach(() => {
    notices = 0;
    const port = { sender: { url: PAGE, documentId: "d1" }, postMessage: (m: any) => m.action === Action.ShowOtpSetupNotice && notices++ };
    Object.assign(ferry, {
        store: { state: { connected: true, KeePassDatabases: [{ fileName: "db" }] } },
        tabStates: new Map([[1, { framePorts: new Map([[0, port]]), frames: new Map(), url: PAGE }]]),
        persistentTabStates: new Map(),
        configureBrowserActionIcon: () => undefined,
        waitBrieflyForAllDatabases: async () => undefined,
        rpc: { findLogins: async (): Promise<any[]> => [] }
    });
    forgetOtpSetup(1);
});

it("ohne Klick: Fund bleibt im Popup", async () => {
    await found(uri());
    expect(notices).toBe(1);
    expect(hasPendingOtpSetup(1)).toBe(true);
    expect(await getOtpSetupSummary(1)).toEqual({ issuer: "Shop" });
});

it("\"Nicht jetzt\": Symbol, Popup und Schlüssel weg, dieselbe Seite fragt nicht noch einmal", async () => {
    await found(uri());
    await dismissOtpSetup(1);
    expect(hasPendingOtpSetup(1)).toBe(false);
    expect(await getOtpSetupSummary(1)).toBeNull();
    expect(await getOtpSetupForPopup(1)).toBeNull();
    expect(JSON.stringify(session)).not.toContain(SECRET);
    await found(uri(SECRET.toLowerCase(), "Anders"));
    expect(notices).toBe(1);
    expect(hasPendingOtpSetup(1)).toBe(false);
});

it("anderer Schlüssel, Kontextmenü oder neu geladene Seite: wieder anbieten", async () => {
    await found(uri());
    await dismissOtpSetup(1);
    await found(uri("KRSXG5CTMVRXEZLU"));
    expect(notices).toBe(2);
    await dismissOtpSetup(1);
    await found(uri("KRSXG5CTMVRXEZLU"), true);
    expect(notices).toBe(3);
    await dismissOtpSetup(1);
    await offerPendingOtpSetup(1, PAGE, "d2");
    await found(uri("KRSXG5CTMVRXEZLU"));
    expect(notices).toBe(4);
});
