import "../common/psl";
import { describe, expect, it } from "vitest";
import { foreignEmbedding } from "../common/foreignEmbedding";

describe("foreignEmbedding", () => {
    it("erkennt die Anmeldung einer anderen Website", () => {
        expect(foreignEmbedding("https://login.bank.de/a", "https://www.boese.de/")).toEqual({ site: "bank.de", top: "boese.de" });
    });

    it("dieselbe Website und zugehörige Domains sind nicht fremd", () => {
        expect(foreignEmbedding("https://login.bank.de/", "https://www.bank.de/")).toBeNull();
        expect(foreignEmbedding("https://idmsa.apple.com/", "https://www.icloud.com/")).toBeNull();
    });

    it("unterscheidet Websites unter einer gemeinsamen Endung, IP-Adressen und localhost", () => {
        expect(foreignEmbedding("https://a.co.uk/", "https://b.co.uk/")).toEqual({ site: "a.co.uk", top: "b.co.uk" });
        expect(foreignEmbedding("http://192.168.1.2/", "http://192.168.1.3/")).not.toBeNull();
        expect(foreignEmbedding("http://localhost:8081/", "http://127.0.0.1:8081/")).toEqual({ site: "localhost", top: "127.0.0.1" });
    });

    it("unbekannte Adresse der Seite gilt als fremd, ein Frame ohne Webadresse nicht", () => {
        expect(foreignEmbedding("https://bank.de/", undefined)).toEqual({ site: "bank.de", top: "?" });
        expect(foreignEmbedding("about:blank", "https://boese.de/")).toBeNull();
    });
});
