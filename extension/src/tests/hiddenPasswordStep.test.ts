// @vitest-environment jsdom
import { beforeAll, describe, expect, it } from "vitest";
import { FormUtils } from "../page/formsUtils";
import { passwordStepHidden } from "../page/hiddenPasswordStep";

const logger = { debug: () => undefined, warn: () => undefined, info: () => undefined } as any;

// jsdom berechnet kein Layout: Maße und Rechteck vorgeben; display: none erkennt die Sichtbarkeitsprüfung selbst
beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 200 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 30 });
    HTMLElement.prototype.getBoundingClientRect = () =>
        ({ left: 10, top: 10, right: 210, bottom: 40, width: 200, height: 30, x: 10, y: 10, toJSON: () => ({}) }) as DOMRect;
});

function scan(html: string) {
    document.body.innerHTML = html;
    const r = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
    return passwordStepHidden(r.pwFields, r.otherFields, r.actualUsernameIndex);
}

describe("Zweistufige Anmeldung mit schon vorhandenem, verstecktem Passwortfeld (#63)", () => {
    it("signin.ea.com: E-Mail sichtbar, Passwort display: none → erster Schritt", () => {
        expect(
            scan(
                '<form><input type="text" id="email" name="email" autocomplete="username webauthn" placeholder="Enter your phone or email">' +
                    '<input type="text" id="phoneNumber" name="phoneNumber" autocomplete="tel" style="display:none">' +
                    '<input type="password" id="password" name="password" style="display:none"></form>'
            )
        ).toBe(true);
    });

    it("beide sichtbar → normales Anmeldeformular", () => {
        expect(scan('<form><input name="email" autocomplete="username"><input type="password" name="password"></form>')).toBe(false);
    });

    it("Benutzerfeld ebenfalls versteckt (zugeklapptes Menü) → bleibt unsichtbares Formular", () => {
        expect(
            scan(
                '<form style="display:none"><input name="email" autocomplete="username"><input type="password" name="password"></form>'
            )
        ).toBe(false);
    });

    it("eines von zwei Passwortfeldern sichtbar → kein erster Schritt", () => {
        expect(
            scan(
                '<form><input name="email" autocomplete="username"><input type="password" name="old" style="display:none">' +
                    '<input type="password" name="password"></form>'
            )
        ).toBe(false);
    });
});
