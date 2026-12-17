import { describe, expect, it } from "vitest";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";

// Feld der Seite mit vorhandenem Stringfeld verknüpft ("Wert aus"): Name geht ans Plugin, ohne Verknüpfung nichts
describe("Field.stringName", () => {
    const pageField = (stringName?: string) =>
        new Field({ name: "plz", value: "12345", type: "text", stringName, locators: [new Locator({ id: "plz", name: "plz", type: "text" })] });

    it("geht als stringName ans Plugin", () => {
        expect(Field.toPluginFieldDTO(pageField("Postleitzahl"), false).stringName).toBe("Postleitzahl");
    });

    it("fehlt ohne Verknüpfung", () => {
        expect(Field.toPluginFieldDTO(pageField(), false).stringName).toBeUndefined();
        expect(Field.toPluginFieldDTO(pageField(""), false).stringName).toBeUndefined();
    });

    it("bleibt beim Kopieren erhalten (Entwurf im SaveState)", () => {
        const copy = new Field(JSON.parse(JSON.stringify(pageField("Postleitzahl"))));
        expect(copy.stringName).toBe("Postleitzahl");
    });
});
