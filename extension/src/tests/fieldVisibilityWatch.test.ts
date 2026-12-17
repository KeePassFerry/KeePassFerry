// @vitest-environment jsdom
import { beforeAll, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { current: { ferryShowFieldIcons: false } } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));

import { FormFilling } from "../page/formFilling";

// jsdom berechnet kein Layout: Maße und Rechteck vorgeben; display: none erkennt die Sichtbarkeitsprüfung selbst
beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 200 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 30 });
    HTMLElement.prototype.getBoundingClientRect = () =>
        ({ left: 10, top: 10, right: 210, bottom: 40, width: 200, height: 30, x: 10, y: 10, toJSON: () => ({}) }) as DOMRect;
});

const changed = (watched: { el: HTMLElement; visible: boolean }[]) =>
    (FormFilling.prototype as any).fieldVisibilityChanged.call({ watchedFields: watched });

// Nach Klicks nur neu suchen, wenn ein Feld ein- oder ausgeblendet wurde (#63: keine Suche bei jedem Klick)
describe("Sichtbarkeit der Formularfelder nach einem Klick", () => {
    it("meldet nichts, solange alles gleich bleibt", () => {
        document.body.innerHTML = '<form><input id="email"><input type="password" id="pw" style="display:none"></form>';
        const watched = [
            { el: document.getElementById("email"), visible: true },
            { el: document.getElementById("pw"), visible: false }
        ];
        expect(changed(watched)).toBe(false);
    });

    it("meldet ein eingeblendetes Feld, egal welcher Art", () => {
        document.body.innerHTML = '<form><input id="email"><input id="code" style="display:none"></form>';
        const watched = [
            { el: document.getElementById("email"), visible: true },
            { el: document.getElementById("code"), visible: false }
        ];
        document.getElementById("code").style.display = "";
        expect(changed(watched)).toBe(true);
    });

    it("meldet ein ausgeblendetes Feld", () => {
        document.body.innerHTML = '<form><input id="email"></form>';
        const watched = [{ el: document.getElementById("email"), visible: true }];
        document.getElementById("email").style.display = "none";
        expect(changed(watched)).toBe(true);
    });
});
