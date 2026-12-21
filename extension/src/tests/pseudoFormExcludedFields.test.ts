// @vitest-environment jsdom
import { beforeAll, describe, expect, it, vi } from "vitest";

// Ausschlussliste wie in DefaultSiteConfig (Suchfelder)
const conf = {
    blackList: { form: { names: ["search"], ids: ["search"] }, fields: { names: ["search", "q", "query"], ids: ["search", "q"] } }
};

vi.mock("../common/ConfigManager", async () => {
    const actual = await vi.importActual<typeof import("../common/ConfigManager")>("../common/ConfigManager");
    const real = Object.create(actual.ConfigManager.prototype);
    return {
        configManager: {
            current: { ferryShowFieldIcons: false, autoFillFieldsWithExistingValue: true },
            siteConfigFor: () => conf,
            isFormInteresting: real.isFormInteresting.bind(real),
            isFieldExcluded: real.isFieldExcluded.bind(real)
        }
    };
});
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
    (globalThis as any).UIEvent = class extends Event {
        constructor(type: string) {
            super(type, { bubbles: true, cancelable: true });
        }
    };
});

const stored = (type: "text" | "password", value: string, name: string) =>
    new Field({ type, value, name, locators: [new Locator({ id: "", name: "", type })] });

const SEARCH = '<input id="q" name="q" type="search">';
const LOGIN = '<input id="user" name="username" type="text" autocomplete="username"><input id="pass" type="password">';
const value = (id: string) => (document.getElementById(id) as HTMLInputElement).value;

// Seite laden; fragt KeePassFerry nach Einträgen, einen passenden liefern und wie beim Laden ausfüllen
async function load(html: string) {
    document.body.innerHTML = html;
    const port = { postMessage: vi.fn() } as any;
    const utils = new FormUtils(logger);
    const saving = new FormSaving(port, logger, utils);
    const store = { state: { connected: false, KeePassDatabases: [{ fileName: "db", sessionFeatures: [] as string[] }] } } as any;
    const config = { autoFillForms: true, autoSubmitForms: false, autoSubmitMatchedForms: false } as any;
    const search = vi.fn();
    const filling = new FormFilling(store, port, 0, utils, saving, logger, config, search) as any;
    filling.findMatchesInThisFrame({ autofillOnSuccess: true, autosubmitOnSuccess: false });
    if (!search.mock.calls.length) return false;
    const entry = new Entry({
        uuid: "a",
        matchAccuracy: 50,
        database: { fileName: "db" },
        URLs: ["http://localhost/"],
        fields: [stored("text", "max", "KeePass username"), stored("password", "geheim", "KeePass password")]
    } as any);
    filling.matchResult = filling.getRelevanceOfLoginMatchesAgainstAllForms([entry], filling.findLoginOp, filling.matchResult);
    await filling.fillAndSubmit(true);
    return true;
}

describe("Felder ohne <form> neben einem Suchfeld", () => {
    it("Anmeldefelder ohne <form> werden trotz Suchfeld ohne <form> ausgefüllt", async () => {
        expect(await load(SEARCH + "<div>" + LOGIN + "</div>")).toBe(true);
        expect([value("q"), value("user"), value("pass")]).toEqual(["", "max", "geheim"]);
    });

    it("Formular mit Suchfeld bleibt ausgeschlossen", async () => {
        expect(await load("<form>" + SEARCH + LOGIN + "</form>")).toBe(false);
    });
});
