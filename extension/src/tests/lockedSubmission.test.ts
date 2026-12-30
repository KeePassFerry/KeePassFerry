import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));

import { Action } from "../common/Action";
import { ferry } from "../background/KF";
import { beginPasskeyRequest, checkSubmissionBeforeSave, dropSubmissionAfterPasskey, endPasskeyRequest, scheduleSubmissionRecheck, submissionOf } from "../background/submissions";
import { pageMessageHandler } from "../background/messageHandlers";

// Service Worker: self wie im Browser
vi.stubGlobal("self", globalThis);

const URL_LOGIN = "https://shop.example.com/login";
const dbA = { fileName: "a.kdbx" };
const dbB = { fileName: "b.kdbx" };
const entryIn = (db: any, password = "geheim") => ({
    uuid: "u1",
    title: "Shop",
    database: db,
    fields: [
        { type: "text", name: "KeePass username", value: "max", locators: [{ type: "text" }] },
        { type: "password", name: "KeePass password", value: password, locators: [{ type: "password" }] }
    ]
});

// Bei gesperrtem KeePass abgeschickte Zugangsdaten: erst nach dem Entsperren prüfen, dann anbieten
describe("bei gesperrtem KeePass abgeschickt", () => {
    let f: any;
    let port: any;
    let entries: any[];
    let status: string;
    const actions = () => port.postMessage.mock.calls.map((c: any[]) => c[0].action);
    const open = (...dbs: any[]) => (f.store.state.KeePassDatabases = dbs);
    const submit = (username = "max") =>
        pageMessageHandler.call(port, {
            submittedData: {
                url: URL_LOGIN,
                title: "Shop",
                fields: [
                    { type: "text", name: "user", value: username },
                    { type: "password", name: "pass", value: "geheim" }
                ]
            }
        } as any);

    beforeEach(() => {
        f = ferry as any;
        entries = [];
        port = { sender: { tab: { id: 7, url: URL_LOGIN }, frameId: 0, url: URL_LOGIN }, postMessage: vi.fn() };
        f.store = { state: { connected: true, KeePassDatabases: [], saveState: null }, updateSubmittedData: vi.fn(), updateLastRpcRefresh: vi.fn() };
        f._refreshKPDB = vi.fn();
        status = "done";
        f.rpc = { findLogins: vi.fn(async () => entries), getUnlockStatus: vi.fn(async () => status) };
        f.persistentTabStates = new Map();
        f.tabStates = new Map([[7, { frames: new Map(), framePorts: new Map([[0, port]]) }]]);
        f.foregroundTabId = 7;
        f.configureBrowserActionIcon = vi.fn();
    });

    it("gesperrt: gemerkt, aber weder Hinweis noch Symbol", async () => {
        await submit();
        expect(submissionOf(7)?.unchecked).toBe(true);
        expect(f.hasOpenSaveItem(7)).toBe(false);
        open(dbA);
        f.offerSaveNotice(7);
        expect(actions()).toEqual([]);
    });

    it("schon gespeichert: nach dem Entsperren verworfen, kein Hinweis", async () => {
        await submit();
        open(dbA);
        entries = [entryIn(dbA)];
        await scheduleSubmissionRecheck();
        expect(submissionOf(7)).toBeUndefined();
        expect(actions()).not.toContain(Action.ShowSaveNotice);
    });

    it("neues Konto: nach dem Entsperren kommt der Hinweis, auch im Popup", async () => {
        await submit("neu");
        open(dbA);
        entries = [entryIn(dbA)];
        await scheduleSubmissionRecheck();
        expect(actions()).toEqual([Action.ShowSaveNotice]);
        expect(f.hasOpenSaveItem(7)).toBe(true);
        expect(f.store.updateSubmittedData).toHaveBeenLastCalledWith(submissionOf(7).submittedData);
    });

    it("anderes Passwort: Aktualisieren", async () => {
        await submit();
        open(dbA);
        entries = [entryIn(dbA, "alt")];
        await scheduleSubmissionRecheck();
        expect(submissionOf(7).submittedData.updateTarget).toMatchObject({ uuid: "u1", label: "max" });
        expect(port.postMessage.mock.calls[0][0].saveNoticeUpdateFor).toBe("max");
    });

    it("anderes Passwort in einer schreibgeschützten Datenbank: kein Hinweis", async () => {
        await submit();
        open({ ...dbA, readOnly: true });
        entries = [entryIn(dbA, "alt")];
        await scheduleSubmissionRecheck();
        expect(submissionOf(7)).toBeUndefined();
        expect(actions()).not.toContain(Action.ShowSaveNotice);
    });

    it("KeeLiveSync öffnet noch: erst nach dem Signal prüfen, Eintrag in der letzten Datenbank", async () => {
        await submit();
        open(dbA);
        status = "opening";
        const check = scheduleSubmissionRecheck();
        await new Promise(r => setTimeout(r, 2200));
        expect(f.rpc.findLogins).not.toHaveBeenCalled();
        expect(actions()).toEqual([]);
        status = "done";
        entries = [entryIn(dbB)];
        f.FerryListener("14");
        await check;
        expect(submissionOf(7)).toBeUndefined();
        expect(actions()).not.toContain(Action.ShowSaveNotice);
    });

    it("während des Öffnens abgeschickt: ungeprüft statt neu", async () => {
        open(dbA);
        status = "opening";
        await submit();
        expect(submissionOf(7)?.unchecked).toBe(true);
        status = "done";
        f.FerryListener("14");
    });

    it("ohne KeeLiveSync: kurz warten, dann prüfen", async () => {
        await submit("neu");
        open(dbA);
        status = "unknown";
        const check = scheduleSubmissionRecheck();
        await new Promise(r => setTimeout(r, 200));
        expect(actions()).toEqual([]);
        await check;
        expect(actions()).toEqual([Action.ShowSaveNotice]);
    });

    it("spätere Datenbank: Hinweis bleibt, beim Speichern \"schon in KeePass\"", async () => {
        await submit();
        open(dbA);
        await scheduleSubmissionRecheck();
        open(dbA, dbB);
        entries = [entryIn(dbB)];
        await scheduleSubmissionRecheck();
        expect(actions()).toEqual([Action.ShowSaveNotice]);
        expect(await checkSubmissionBeforeSave(7)).toEqual({ known: true });
        expect(submissionOf(7)).toBeUndefined();
        expect(port.postMessage.mock.calls.at(-1)[0]).toMatchObject({ action: Action.ShowSavedNotice, alreadySaved: true });
    });

    it("spätere Datenbank mit anderem Passwort: beim Speichern diesen Eintrag öffnen", async () => {
        open(dbA);
        await submit();
        entries = [entryIn(dbB, "alt")];
        expect((await checkSubmissionBeforeSave(7)).newTarget).toMatchObject({ uuid: "u1", dbFileName: "b.kdbx" });
    });

    it("entsperren und warten: erst fertig, wenn alle Datenbanken offen sind", async () => {
        open(dbA);
        status = "opening";
        let ready = false;
        const wait = f.unlockAndWait(7, URL_LOGIN).then((r: boolean) => (ready = r));
        await new Promise(r => setTimeout(r, 50));
        expect(ready).toBe(false);
        status = "done";
        f.FerryListener("14");
        await wait;
        expect(ready).toBe(true);
    });

    it.each([
        ["nächste Datenbank geöffnet", true],
        ["alle Abfragen abgebrochen", false]
    ])("erste Abfrage abgebrochen, KeeLiveSync macht weiter: %s", async (_name, opened) => {
        status = "opening";
        f.requestBackgroundUnlock = vi.fn(async () => "started");
        f.rpc.getAllDatabases = vi.fn(async () => opened && open(dbB));
        let result: boolean;
        const wait = f.unlockAndWait(7, URL_LOGIN).then((r: boolean) => (result = r));
        await vi.waitFor(() => expect(f.unlockCancelListeners.size).toBe(1));
        f.FerryListener("13");
        await vi.waitFor(() => expect(f.rpc.getUnlockStatus).toHaveBeenCalled());
        await new Promise(r => setTimeout(r, 20));
        expect(result).toBeUndefined();
        status = "done";
        f.FerryListener("14");
        await wait;
        expect(result).toBe(opened);
    });

    it("während der Prüfung wieder gesperrt: bleibt ungeprüft", async () => {
        await submit();
        open(dbA);
        f.rpc.findLogins = vi.fn(async () => {
            open();
            return [];
        });
        await scheduleSubmissionRecheck();
        expect(submissionOf(7)?.unchecked).toBe(true);
        expect(actions()).toEqual([]);
    });

    it("Passkey-Anfrage läuft: Hinweis wartet, nach Erfolg verworfen", async () => {
        await submit("neu");
        open(dbA);
        beginPasskeyRequest(port);
        await scheduleSubmissionRecheck();
        expect(f.hasOpenSaveItem(7)).toBe(false);
        dropSubmissionAfterPasskey(port);
        endPasskeyRequest(port);
        expect(submissionOf(7)).toBeUndefined();
        expect(actions()).not.toContain(Action.ShowSaveNotice);
    });

    it("Passkey-Anfrage abgebrochen: Hinweis kommt danach", async () => {
        open(dbA);
        beginPasskeyRequest(port);
        await submit("neu");
        expect(actions()).toEqual([]);
        endPasskeyRequest(port);
        expect(actions()).toEqual([Action.ShowSaveNotice]);
    });

    it("\"Nicht jetzt\": ganz verworfen, auch Symbol und Popup; die nächste Anmeldung fragt wieder", async () => {
        open(dbA);
        await submit("neu");
        expect(f.hasOpenSaveItem(7)).toBe(true);
        await pageMessageHandler.call(port, { action: Action.DismissSaveNotice } as any);
        expect(submissionOf(7)).toBeUndefined();
        expect(f.hasOpenSaveItem(7)).toBe(false);
        expect(f.store.updateSubmittedData).toHaveBeenLastCalledWith(null);
        port.postMessage.mockClear();
        f.offerSaveNotice(7);
        expect(actions()).toEqual([]);
        await submit("neu");
        expect(actions()).toEqual([Action.ShowSaveNotice]);
    });

    it("\"Nicht jetzt\" verwirft keine Daten, die gleich im Popup gespeichert werden", async () => {
        open(dbA);
        await submit("neu");
        submissionOf(7).noticeDismissed = true;
        await pageMessageHandler.call(port, { action: Action.DismissSaveNotice } as any);
        expect(submissionOf(7)).toBeDefined();
    });

    it("gezeigter Hinweis und Passkey auf der Folgeseite: Angebot bleibt", async () => {
        open(dbA);
        await submit("neu");
        dropSubmissionAfterPasskey({ ...port });
        dropSubmissionAfterPasskey(port);
        expect(submissionOf(7)).toBeDefined();
        expect(actions()).toEqual([Action.ShowSaveNotice]);
    });
});
