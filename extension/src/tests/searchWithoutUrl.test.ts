import { describe, expect, it } from "vitest";
import { SearcherAll } from "../common/SearcherAll";
import { Group } from "../common/model/Group";
import { GroupDto } from "../common/model/PluginDTOs";

// Suche im Popup: Einträge ohne Adresse über Titel und Benutzername finden (#86)
const entry = (title: string, usernameValue: string, uRLs: string[]) => ({
    uniqueID: title,
    title,
    usernameValue,
    usernameName: "username",
    uRLs,
    iconImageData: ""
});
const group = (title: string, childLightEntries: unknown[], childGroups: unknown[] = []) =>
    ({ uniqueID: "g-" + title, title, path: title, iconImageData: "", childLightEntries, childGroups }) as unknown as GroupDto;

function search(term: string, domains: string[] = []): string[] {
    const root = Group.fromPluginGroupDTO(
        group("Root", [entry("Shop", "anna@example.com", ["https://shop.example/"]), entry("WLAN Zuhause", "gast", [])], [
            group("Geräte", [entry("Router", "admin", []), entry("Lizenz", "", [])])
        ]),
        "test.kdbx"
    );
    const state = { KeePassDatabases: [{ root, fileName: "test.kdbx" }], ActiveKeePassDatabaseIndex: 0 };
    const found = new SearcherAll(state as any, { version: 1, searchAllDatabases: true }).execute(term, undefined, domains);
    return (found as any[]).map(e => e.title);
}

describe("Suche ohne Adresse", () => {
    it("findet über den Titel", () => {
        expect(search("wlan")).toEqual(["WLAN Zuhause"]);
        expect(search("lizenz")).toEqual(["Lizenz"]);
    });
    it("findet über den Benutzernamen", () => {
        expect(search("admin")).toEqual(["Router"]);
        expect(search("anna")).toEqual(["Shop"]);
    });
    it("findet über die Gruppe", () => {
        expect(search("geräte")).toEqual(["Router", "Lizenz"]);
    });
    it("ein leerer Benutzername ist kein Treffer für seinen Platzhalter", () => {
        expect(search("username")).toEqual([]);
    });
    it("die Suche nach einer Domain liefert keine Einträge ohne Adresse", () => {
        expect(search("", ["shop.example"])).toEqual(["Shop"]);
        expect(search("", ["gast"])).toEqual([]);
    });
});
