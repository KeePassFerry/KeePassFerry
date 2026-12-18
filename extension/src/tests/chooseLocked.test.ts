import { beforeEach, describe, expect, it, vi } from "vitest";

const state = vi.hoisted(() => ({
    findLogins: vi.fn(),
    ferry: null as any
}));

vi.mock("jsqr", () => ({ default: () => null }));
vi.mock("../background/KF", () => {
    state.ferry = {
        store: { state: { connected: true, KeePassDatabases: [] as any[] } },
        persistentTabStates: new Map(),
        tabStates: new Map(),
        waitBrieflyForAllDatabases: vi.fn(async () => undefined),
        rpc: { findLogins: state.findLogins, getTotp: vi.fn(async () => null) }
    };
    return { ferry: state.ferry };
});

import { getOtpSetupForPopup, handleOtpSetupCandidate } from "../background/otpSetup";

const URI = "otpauth://totp/Spielwiese:Testkonto?secret=JBSWY3DPEHPK3PXP&issuer=Spielwiese";
const PAGE = "https://panel.example.com/mfa";
const entry = { uuid: "u1", title: "Panel", fields: [] as any[], icon: null as any, database: { fileName: "test.kdbx" } };

describe("Zwei-Faktor-Schlüssel zuordnen bei gesperrter Datenbank", () => {
    beforeEach(() => {
        state.findLogins.mockReset().mockResolvedValue([entry]);
        state.ferry.store.state.KeePassDatabases = [];
    });

    it("meldet gesperrt und fragt KeePass nicht ab; nach dem Entsperren kommt der passende Eintrag", async () => {
        await handleOtpSetupCandidate(1, PAGE, { otpUri: URI });

        const locked = (await getOtpSetupForPopup(1)) as any;
        expect(locked.locked).toBe(true);
        expect(locked.candidates).toEqual([]);
        expect(state.findLogins).not.toHaveBeenCalled();

        state.ferry.store.state.KeePassDatabases = [{ fileName: "test.kdbx" }];
        const open = (await getOtpSetupForPopup(1)) as any;
        expect(open.locked).toBe(false);
        expect(open.candidates.map((c: any) => c.uuid)).toEqual(["u1"]);
    });
});
