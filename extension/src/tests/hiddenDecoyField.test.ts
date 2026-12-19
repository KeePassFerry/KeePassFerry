// @vitest-environment jsdom
import { beforeAll, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { current: { ferryShowFieldIcons: false, autoFillFieldsWithExistingValue: false } } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));

import { FormFilling } from "../page/formFilling";
import { FormUtils } from "../page/formsUtils";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";

const logger = { debug: () => undefined, warn: () => undefined, info: () => undefined } as any;

// jsdom berechnet kein Layout: Felder liegen auf der Seite, außer sie sind mit data-off-page markiert (left: -9999px)
beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 200 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 30 });
    HTMLElement.prototype.getBoundingClientRect = function (this: HTMLElement) {
        const left = this.hasAttribute("data-off-page") ? -9999 : 10;
        return { left, top: 10, right: left + 200, bottom: 40, width: 200, height: 30, x: left, y: 10, toJSON: () => ({}) } as DOMRect;
    };
    (globalThis as any).$STR = (key: string) => key;
});

function fill(dataFields: Field[]) {
    const { otherFields: formFields, actualUsernameIndex } = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
    const self = {
        Logger: logger,
        formUtils: new FormUtils(logger),
        matchResult: {},
        calculateFieldMatchScore: (FormFilling.prototype as any).calculateFieldMatchScore,
        fillMatchedFields: (FormFilling.prototype as any).fillMatchedFields,
        getFormFieldCurrentValue: (FormFilling.prototype as any).getFormFieldCurrentValue,
        fillASingleField: (el: HTMLInputElement, _type: string, value: string) => (el.value = value)
    };
    (FormFilling.prototype as any).fillManyFormFields.call(self, formFields, dataFields, -1, { punishWrongIDAndName: false }, false, false, actualUsernameIndex);
}

const valueOf = (id: string) => (document.getElementById(id) as HTMLInputElement).value;

// #63 signin.ea.com: Köderfeld "verification" (left: -9999px, durchsichtig) steht im Formular vor dem E-Mail-Feld
describe("Unsichtbares Köderfeld vor dem Benutzerfeld", () => {
    it("trägt den Benutzernamen eines frischen Eintrags ins sichtbare Feld ein, nicht ins Köderfeld", () => {
        document.body.innerHTML =
            "<form>" +
            '<input type="text" id="login-form-verification" name="verification" autocomplete="off" data-off-page style="position:absolute;opacity:0">' +
            '<input type="text" id="email" name="email" autocomplete="username webauthn">' +
            "</form>";
        fill([new Field({ type: "text", value: "test@example.com", name: "", locators: [new Locator({ id: "", name: "", type: "text" })] })]);
        expect(valueOf("email")).toBe("test@example.com");
        expect(valueOf("login-form-verification")).toBe("");
    });

    it("ein gespeichertes Feld mit passender Kennung gewinnt weiterhin, auch wenn es unsichtbar ist", () => {
        document.body.innerHTML =
            '<form><input type="text" id="kdnr" name="kdnr" data-off-page><input type="text" id="email" name="email" autocomplete="username"></form>';
        fill([new Field({ type: "text", value: "4711", name: "kdnr", locators: [new Locator({ id: "kdnr", name: "kdnr", type: "text" })] })]);
        expect(valueOf("kdnr")).toBe("4711");
    });
});

// eltern.kitaplus.de: Auswahlfeld "Standard" (ein Textfeld mit Wert) steht im selben Formular vor der E-Mail-Adresse
describe("Anderes sichtbares Textfeld vor dem Benutzerfeld", () => {
    const form =
        '<form><input type="text" id="auswahl" autocomplete="off" value="Standard">' +
        '<input type="text" id="mail" name="username" autocomplete="username webauthn"><input type="password" id="pw"></form>';

    it("trägt den Benutzernamen ins erkannte Benutzerfeld ein", () => {
        document.body.innerHTML = form;
        fill([new Field({ type: "text", value: "test@example.com", name: "", locators: [new Locator({ id: "", name: "", type: "text" })] })]);
        expect(valueOf("mail")).toBe("test@example.com");
        expect(valueOf("auswahl")).toBe("Standard");
    });

    it("eine gespeicherte Kennung des anderen Felds hat weiterhin Vorrang", () => {
        document.body.innerHTML = form;
        fill([new Field({ type: "text", value: "4711", name: "", locators: [new Locator({ id: "auswahl", name: "", type: "text" })] })]);
        expect(valueOf("auswahl")).toBe("4711");
        expect(valueOf("mail")).toBe("");
    });
});
