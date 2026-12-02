import { describe, expect, it } from "vitest";
import { Entry } from "../common/model/Entry";
import { omitSecrets } from "../common/secrets";

// #62: Das Plugin meldet, aus welchem Eintrag Benutzername bzw. Passwort per Feldreferenz stammen
describe("Herkunft von Feldreferenzen", () => {
    const dto = (extra: object) =>
        ({ formFieldList: [], uRLs: ["https://server.lan/"], uniqueID: "a", title: "Server (IP)", parent: { title: "Root", uniqueID: "r", iconImageData: "", path: "Root" }, ...extra }) as any;

    it("übernimmt die Titel der Originale aus dem Plugin", () => {
        const entry = Entry.fromPluginEntryDTO(dto({ userNameFrom: "Server", passwordFrom: "Server" }), null);
        expect(entry.userNameFrom).toBe("Server");
        expect(entry.passwordFrom).toBe("Server");
    });

    it("ohne Referenz (oder älteres Plugin) bleibt es leer, auch nach dem Weglassen der Werte (#56)", () => {
        const entry = Entry.fromPluginEntryDTO(dto({}), null);
        expect(entry.passwordFrom).toBeNull();
        expect(omitSecrets(new Entry({ ...entry, passwordFrom: "Server" })).passwordFrom).toBe("Server");
    });
});
