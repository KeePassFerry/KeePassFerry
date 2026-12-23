import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));

// Neues Konto im selben Tab angelegt, in dem vorher ein anderes ausgefüllt wurde: der gespeicherte Eintrag zählt
describe("rememberSavedEntry", () => {
    const last = () => state.get(7)?.lastFilledEntry?.uuid;
    let state: Map<number, any>;
    let remember: (tabId: number, saved: any) => void;

    beforeEach(async () => {
        const { ferry } = await import("../background/KF");
        remember = (await import("../background/messageHandlers")).rememberSavedEntry as any;
        state = new Map([[7, { items: [], lastFilledEntry: { uuid: "alt", dbFileName: "a.kdbx", domain: "example.com", at: 1 } }]]);
        ferry.persistentTabStates = state as any;
        ferry.tabStates = new Map([[7, { framePorts: new Map([[0, { sender: { tab: { url: "https://dash.example.com/" } } }]]) }]]) as any;
    });

    it("Eintrag dieser Website ersetzt den zuletzt benutzten", () => {
        remember(7, { uuid: "neu", URLs: ["https://example.com/"], database: { fileName: "a.kdbx" } });
        expect(last()).toBe("neu");
    });

    it("Eintrag einer anderen Website ändert nichts", () => {
        remember(7, { uuid: "neu", URLs: ["https://example.org/"], database: { fileName: "a.kdbx" } });
        expect(last()).toBe("alt");
    });
});
