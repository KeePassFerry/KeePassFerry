// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { current: {} } }));
// jsdom kennt keine Maße: unsichtbar ist hier, was data-hidden trägt
vi.mock("../page/visibility", () => ({ isVisible: (el: Element) => !el.hasAttribute("data-hidden"), isOffPage: () => false }));

import { fillTargetField, findTargetField } from "../page/fieldFill";

// #64: "In die Seite eintragen" auch für eigene Felder (Kundennummer, PLZ …) über deren id bzw. name
describe("Eigene Felder auf der Seite", () => {
    it("findet das Feld über id oder name", () => {
        document.body.innerHTML = '<input id="kdnr"><input name="plz">';
        expect(findTargetField({ id: "kdnr" })?.id).toBe("kdnr");
        expect(findTargetField({ name: "plz" })?.getAttribute("name")).toBe("plz");
        expect(findTargetField({ id: "fehlt", name: "plz" })?.getAttribute("name")).toBe("plz");
    });

    it("kein Knopf bei fehlendem, verstecktem, gesperrtem oder nicht beschreibbarem Feld", () => {
        document.body.innerHTML =
            '<input id="a" data-hidden><input id="b" disabled><input id="c" readonly><input id="d" type="checkbox"><div id="e"></div>';
        for (const id of ["a", "b", "c", "d", "e", "x"]) expect(findTargetField({ id })).toBeNull();
        expect(findTargetField({})).toBeNull();
    });

    it("nimmt unter gleichnamigen Feldern das sichtbare", () => {
        document.body.innerHTML = '<input name="plz" data-hidden value="alt"><input name="plz" id="sichtbar">';
        expect(findTargetField({ name: "plz" })?.id).toBe("sichtbar");
    });

    it("trägt den Wert ein und meldet Eingabe und Änderung", () => {
        document.body.innerHTML = '<input id="kdnr"><textarea name="notiz"></textarea>';
        const events: string[] = [];
        document.getElementById("kdnr").addEventListener("input", () => events.push("input"));
        document.getElementById("kdnr").addEventListener("change", () => events.push("change"));
        expect(fillTargetField({ id: "kdnr" }, "4711")).toBe(true);
        expect((document.getElementById("kdnr") as HTMLInputElement).value).toBe("4711");
        expect(events).toEqual(["input", "change"]);
        expect(fillTargetField({ name: "notiz" }, "Zeile")).toBe(true);
        expect((document.querySelector("textarea") as HTMLTextAreaElement).value).toBe("Zeile");
        expect(fillTargetField({ id: "fehlt" }, "x")).toBe(false);
    });
});
