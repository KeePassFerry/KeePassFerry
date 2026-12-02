// @vitest-environment jsdom
import { beforeAll, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { current: { ferryShowFieldIcons: false } } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));

import { FormFilling } from "../page/formFilling";
import { FormUtils } from "../page/formsUtils";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";
import { omitSecrets } from "../common/secrets";

const logger = { debug: () => undefined, warn: () => undefined, info: () => undefined } as any;

beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 100 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 20 });
    (globalThis as any).$STR = (key: string) => key;
});

const stored = (type: "text" | "password", value: string, id: string) =>
    new Field({ type, value, name: id, locators: [new Locator({ id, name: id, type })] });

function relevance(entry: Entry) {
    document.body.innerHTML = '<form><input id="user" name="user"><input id="pass" name="pass" type="password"></form>';
    const scan = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
    const self = {
        Logger: logger,
        formUtils: new FormUtils(logger),
        calculateFieldMatchScore: (FormFilling.prototype as any).calculateFieldMatchScore,
        determineRelevanceScores: (FormFilling.prototype as any).determineRelevanceScores
    };
    return (FormFilling.prototype as any).calculateRelevanceScore.call(
        self, entry, scan.pwFields, scan.otherFields, 0, true, { punishWrongIDAndName: true },
        { password: [true], other: [true] }
    );
}

// #60: Treffer kommen seit #56 ohne Passwort; das Passwortfeld muss trotzdem als passend zählen
describe("Automatisches Ausfüllen mit weggelassenem Passwort", () => {
    const entry = new Entry({
        uuid: "a",
        matchAccuracy: 50,
        fields: [stored("text", "max", "user"), stored("password", "geheim", "pass")]
    } as any);

    it("bewertet einen Treffer ohne Passwort wie mit Passwort", () => {
        const full = relevance(entry);
        const omitted = relevance(omitSecrets(entry));
        expect(omitted.lowFieldMatchRatio).toBe(false);
        expect(omitted).toEqual(full);
    });
});
