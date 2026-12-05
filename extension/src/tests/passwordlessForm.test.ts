// @vitest-environment jsdom
import { beforeAll, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { current: { ferryShowFieldIcons: false } } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));

import { FormFilling, passwordlessFormUse } from "../page/formFilling";
import { isUsernameField } from "../page/loginFields";

beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 200 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 30 });
    HTMLElement.prototype.getBoundingClientRect = () =>
        ({ left: 10, top: 10, right: 210, bottom: 40, width: 200, height: 30, x: 10, y: 10, toJSON: () => ({}) }) as DOMRect;
});

// login.live.com (04.12.): Microsoft liefert das E-Mail-Feld mal mit, mal ohne autocomplete="username webauthn" aus.
// Das Popup trug den Benutzernamen trotzdem ein, das Feld bekam aber kein Symbol
describe("Formular ohne Passwortfeld", () => {
    it("Microsoft-Anmeldung ohne autocomplete: das E-Mail-Feld ist das Benutzerfeld (wie im Popup)", () => {
        document.body.innerHTML =
            '<form></form><form><label for="usernameEntry">Email or phone number</label><input type="email" id="usernameEntry"><button type="submit">Next</button></form>';
        expect(isUsernameField(document.getElementById("usernameEntry") as HTMLInputElement)).toBe(true);
    });

    it("nur nach Feldart erkannt: Symbol und Liste, aber nicht von selbst ausfüllen", () => {
        expect(passwordlessFormUse(true, false, false, false)).toBe("manual");
    });

    it("mit Merkmal oder gespeichertem Eintragsfeld wie bisher auch automatisch", () => {
        expect(passwordlessFormUse(true, false, false, true)).toBe("fill");
        expect(passwordlessFormUse(true, true, true, false)).toBe("fill");
        expect(passwordlessFormUse(false, true, false, false)).toBe("fill");
    });

    it("ohne Benutzerfeld und ohne Eintragsfeld bleibt das Formular unbeachtet", () => {
        expect(passwordlessFormUse(true, true, false, false)).toBe("skip");
        expect(passwordlessFormUse(true, true, false, true)).toBe("skip");
    });

    it("zwei Textfelder ohne Hinweis (z. B. Name und E-Mail) ergeben kein Benutzerfeld", () => {
        document.body.innerHTML = '<form><input id="vorname" name="vorname"><input type="email" id="mail" name="mail"></form>';
        expect(isUsernameField(document.getElementById("mail") as HTMLInputElement)).toBe(false);
    });
});

describe("Wahl des Formulars", () => {
    const pick = (forms: { target: boolean; manual: boolean; score: number }[]) =>
        (FormFilling.prototype as any).getMostRelevantForm.call({
            Logger: { debug: () => undefined },
            isFormOffPage: () => false,
            matchResult: {
                formRelevanceScores: forms.map(f => f.score),
                submitTargets: forms.map(f => (f.target ? document.body : undefined)),
                manualOnlyForms: forms.map(f => f.manual)
            }
        }).bestFormIndex;

    it("ein Anmeldeformular geht einem nur nach Feldart erkannten (Newsletter) vor, auch mit weniger Punkten", () => {
        expect(pick([{ target: true, manual: true, score: 40 }, { target: true, manual: false, score: 10 }])).toBe(1);
    });

    it("gibt es nur das nach Feldart erkannte, wird es gewählt (nicht ein leeres Formular davor)", () => {
        expect(pick([{ target: false, manual: false, score: 0 }, { target: true, manual: true, score: 0 }])).toBe(1);
    });
});
