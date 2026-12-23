// @vitest-environment jsdom
import { beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({
    configManager: { current: { ferryShowFieldIcons: false, autoFillFieldsWithExistingValue: true }, siteConfigFor: () => ({}), isFormInteresting: (): boolean => null }
}));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));

import { FormFilling } from "../page/formFilling";
import { FormSaving } from "../page/formSaving";
import { FormUtils } from "../page/formsUtils";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";

const logger = { debug: () => undefined, warn: () => undefined, info: () => undefined } as any;

beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 100 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 20 });
    Object.defineProperty(HTMLElement.prototype, "offsetParent", { configurable: true, get: () => document.body });
    HTMLElement.prototype.getBoundingClientRect = () => ({ left: 10, top: 10, right: 110, bottom: 30, width: 100, height: 20 }) as DOMRect;
    (globalThis as any).$STR = (key: string) => key;
    // jsdom nimmt das Fenster der Testumgebung nicht als "view" an
    (globalThis as any).UIEvent = class extends Event {
        constructor(type: string) {
            super(type, { bubbles: true, cancelable: true });
        }
    };
});

const stored = (type: "text" | "password", value: string, name: string) =>
    new Field({ type, value, name, locators: [new Locator({ id: "", name: "", type })] });

const CHANGE = '<input id="neu" type="password" autocomplete="new-password"><input id="neu2" type="password" autocomplete="new-password">';
const value = (id: string) => (document.getElementById(id) as HTMLInputElement).value;

// Seite mit einem Formular und einem passenden Eintrag; automated: wie beim Laden der Seite, sonst Klick auf den Eintrag
async function fill(html: string, automated: boolean, submit = false) {
    document.body.innerHTML = `<form>${html}<button type="submit">OK</button></form>`;
    const port = { postMessage: vi.fn() } as any;
    const utils = new FormUtils(logger);
    const saving = new FormSaving(port, logger, utils);
    const store = { state: { connected: false, KeePassDatabases: [{ fileName: "db", sessionFeatures: [] as string[] }] } } as any;
    const config = { autoFillForms: true, autoSubmitForms: submit, autoSubmitMatchedForms: false } as any;
    const filling = new FormFilling(store, port, 0, utils, saving, logger, config, () => undefined) as any;
    const submitted = vi.spyOn(filling, "submitForm").mockImplementation(() => undefined);
    filling.findMatchesInThisFrame({ autofillOnSuccess: true, autosubmitOnSuccess: true });
    const entry = new Entry({
        uuid: "a",
        matchAccuracy: 50,
        database: { fileName: "db" },
        URLs: ["http://localhost/"],
        fields: [stored("text", "max", "KeePass username"), stored("password", "alt", "KeePass password")]
    } as any);
    filling.matchResult = filling.getRelevanceOfLoginMatchesAgainstAllForms([entry], filling.findLoginOp, filling.matchResult);
    if (automated) await filling.fillAndSubmit(true);
    else await filling.fillAndSubmit(false, 0, 0);
    return { port, saving, submitted };
}

describe("Felder für ein neues Passwort", () => {
    beforeEach(() => vi.clearAllMocks());

    it("bleiben beim Laden leer und werden nicht abgeschickt", async () => {
        const { port, submitted } = await fill(CHANGE, true, true);
        expect([value("neu"), value("neu2")]).toEqual(["", ""]);
        expect(submitted).not.toHaveBeenCalled();
        // Der Eintrag gilt weiter als benutzt, damit das neue Passwort ihm zugeordnet wird
        expect(port.postMessage).toHaveBeenCalledWith(expect.objectContaining({ filledEntry: { uuid: "a", dbFileName: "db" } }));
    });

    it("werden nach Klick auf den Eintrag ausgefüllt", async () => {
        await fill(CHANGE, false);
        expect(value("neu")).toBe("alt");
    });

    it("lassen das Feld für das bisherige Passwort weiter ausfüllen", async () => {
        await fill('<input id="alt" type="password" autocomplete="current-password">' + CHANGE, true);
        expect([value("alt"), value("neu"), value("neu2")]).toEqual(["alt", "", ""]);
    });

    it("Anmeldung mit falsch gekennzeichnetem Passwortfeld wird weiter ausgefüllt", async () => {
        await fill('<input id="user" type="text" autocomplete="username"><input id="pass" type="password" autocomplete="new-password">', true);
        expect([value("user"), value("pass")]).toEqual(["max", "alt"]);
    });

    // Kontofeld mit new-password, damit der Browser nichts einträgt (#85)
    const ACCOUNT = '<input id="konto" type="text" autocomplete="new-password" placeholder="账号"><input id="pass" type="password">';

    it.each([[true], [false]])("Kontofeld mit new-password bekommt den Benutzernamen, nie das Passwort (automatisch: %s)", async automated => {
        await fill(ACCOUNT, automated);
        expect([value("konto"), value("pass")]).toEqual(["max", "alt"]);
    });

    it("neues Passwort wird beim Absenden gemeldet, auch neben dem eingetragenen Benutzernamen", async () => {
        const { port, saving } = await fill('<input id="user" type="text" autocomplete="username">' + CHANGE, true);
        expect([value("user"), value("neu")]).toEqual(["max", ""]);
        for (const id of ["neu", "neu2"]) (document.getElementById(id) as HTMLInputElement).value = "frisch";
        port.postMessage.mockClear();
        (saving as any).submitHandler(null, document.forms[0]);
        const sent = port.postMessage.mock.calls[0][0].submittedData;
        expect(sent.fields.map((f: Field) => f.value)).toEqual(["max", "frisch"]);
    });
});
