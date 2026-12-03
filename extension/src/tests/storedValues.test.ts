import { describe, expect, it } from "vitest";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";
import { FormFieldTypeDTO } from "../common/model/PluginDTOs";
import { omitSecrets } from "../common/secrets";
import { entryWithNewPassword } from "../common/passwordUpdate";
import { addPageField } from "../popup/addPageField";
import { supplementExistingEntry } from "../popup/supplementEntryState";
import { SaveState } from "../common/SaveState";

// #66: Ausfüllen und Kopieren nehmen den berechneten Wert, Bearbeiten und Speichern den gespeicherten (Platzhalter)
const field = (name: string, type: "text" | "password", value: string, storedValue?: string) =>
    new Field({ name, type, value, storedValue, locators: [new Locator({ type, id: name })] });

function entry() {
    return new Entry({
        uuid: "u1",
        title: "VPN",
        URLs: ["https://vpn.example.com/"],
        fields: [
            field("KeePass username", "text", "alice"),
            field("KeePass password", "password", "geheim123456", "geheim{TIMEOTP}"),
            field("Kundennummer", "text", "ABC", "{T-CONV:/abc/U/}")
        ]
    });
}

describe("Gespeicherte Werte berechneter Felder", () => {
    it("übernimmt den gespeicherten Wert vom Plugin", () => {
        const f = Field.fromPluginFieldDTO({
            name: "kdnr", displayName: "Kundennummer", id: "kdnr", type: FormFieldTypeDTO.text, value: "ABC", storedValue: "{T-CONV:/abc/U/}"
        } as any);
        expect(f.value).toBe("ABC");
        expect(f.storedValue).toBe("{T-CONV:/abc/U/}");
        expect(f.inString).toBe(false);
        const inString = Field.fromPluginFieldDTO({ name: "kdnr", displayName: "Kundennummer", type: FormFieldTypeDTO.text, value: "4711", inString: true } as any);
        expect(inString.inString).toBe(true);
    });

    it("zum Bearbeiten und Speichern stehen die Platzhalter im Eintrag", () => {
        const stored = Entry.withStoredValues(entry());
        expect(stored.fields.map(f => [f.name, f.value, f.storedValue])).toEqual([
            ["KeePass username", "alice", undefined],
            ["KeePass password", "geheim{TIMEOTP}", undefined],
            ["Kundennummer", "{T-CONV:/abc/U/}", undefined]
        ]);
    });

    it("Bearbeiten-Fenster eines vorhandenen Eintrags bekommt die Platzhalter", () => {
        const ss = new SaveState();
        const edited = supplementExistingEntry(entry(), ss, null);
        expect(edited.fields.find(f => f.name === "Kundennummer").value).toBe("{T-CONV:/abc/U/}");
        expect(edited.fields.find(f => f.name === "KeePass password").value).toBe("geheim{TIMEOTP}");
    });

    it("direktes Aktualisieren ändert nur das Passwort, berechnete Zusatzfelder bleiben Platzhalter", () => {
        const updated = entryWithNewPassword(entry(), "neu");
        expect(updated.fields.find(f => f.name === "KeePass password").value).toBe("neu");
        expect(updated.fields.find(f => f.name === "Kundennummer").value).toBe("{T-CONV:/abc/U/}");
    });

    it("ohne Werte für Seiten (#56) fällt auch der gespeicherte Platzhalter eines Passworts weg", () => {
        const omitted = omitSecrets(entry());
        const pw = omitted.fields.find(f => f.name === "KeePass password");
        expect(pw.value).toBe("");
        expect(pw.storedValue).toBeUndefined();
        expect(omitted.fields.find(f => f.name === "Kundennummer").storedValue).toBe("{T-CONV:/abc/U/}");
    });

    it("von der Seite übernommene Felder sind als solche markiert (unten als neu bzw. geändert)", () => {
        const base = [field("KeePass username", "text", "alice"), field("kdnr", "text", "4711")];
        const added = addPageField(base, field("pin", "text", "1234"));
        expect(added.find(f => f.name === "pin").fromPage).toBe(true);
        const changed = addPageField(base, field("kdnr", "text", "9999"));
        const kd = changed.find(f => f.name === "kdnr");
        expect([kd.value, kd.resetValue, kd.fromPage]).toEqual(["9999", "4711", true]);
        expect(changed.find(f => f.name === "KeePass username").fromPage).toBe(false);
    });
});

describe("Feld der Seite erneut zum selben Eintrag hinzufügen", () => {
    it("mit demselben Wert ändert nichts", () => {
        const base = [field("KeePass username", "text", "alice"), field("kdnr", "text", "ABCD")];
        const again = addPageField(base, field("kdnr", "text", "ABCD"));
        expect(again).toBe(base);
        expect(again.find(f => f.name === "kdnr").fromPage).toBe(false);
    });
});
