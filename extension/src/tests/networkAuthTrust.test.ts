import { describe, expect, it, vi } from "vitest";
import { challengeUrl, mayAnswerWithoutAsking, NetworkAuth } from "../background/NetworkAuth";
import { configManager } from "../common/ConfigManager";
import { Entry } from "../common/model/Entry";
import { ferry } from "../background/KF";

vi.mock("../background/KF", () => ({ ferry: {} }));

const url = "https://router.example/status";
const request = (more: object) => ({ requestId: "1", tabId: 5, url, scheme: "basic", realm: "r", isProxy: false, ...more });

describe("mayAnswerWithoutAsking", () => {
    it("aufgerufene Seite und Inhalte vom selben Server", () => {
        expect(mayAnswerWithoutAsking(request({ type: "main_frame" }))).toBe(true);
        expect(mayAnswerWithoutAsking(request({ type: "image", initiator: "https://router.example" }))).toBe(true);
        expect(mayAnswerWithoutAsking(request({ type: "image", originUrl: "https://router.example/a" }))).toBe(true);
    });
    it("eingebettete Inhalte fremder Server und unbekannte Herkunft nicht", () => {
        expect(mayAnswerWithoutAsking(request({ type: "sub_frame", initiator: "https://fremd.example" }))).toBe(false);
        expect(mayAnswerWithoutAsking(request({ type: "image", initiator: "null" }))).toBe(false);
        expect(mayAnswerWithoutAsking(request({ type: "xmlhttprequest" }))).toBe(false);
    });
    it("http-Seite: nur mit einem Eintrag für genau diesen Server, der nicht nur für https gespeichert ist", () => {
        const page = request({ type: "main_frame", url: "http://nas.example.de:8080/" });
        const entry = (...URLs: string[]) => ({ URLs }) as Entry;
        expect(mayAnswerWithoutAsking(page, entry("http://nas.example.de:8080/"))).toBe(true);
        expect(mayAnswerWithoutAsking(page, entry("http://nas.example.de/"))).toBe(true);
        expect(mayAnswerWithoutAsking(page, entry("NAS.example.de"))).toBe(true);
        expect(mayAnswerWithoutAsking(page, entry("https://nas.example.de/", "http://nas.example.de/"))).toBe(true);
        expect(mayAnswerWithoutAsking(page, entry("https://nas.example.de:8080/"))).toBe(false);
        expect(mayAnswerWithoutAsking(page, entry("https://nas.example.de/", "http://router.example.de/"))).toBe(false);
        expect(mayAnswerWithoutAsking(page, entry("http://example.de/"))).toBe(false);
        expect(mayAnswerWithoutAsking(page, entry("http://router.example.de/"))).toBe(false);
        expect(mayAnswerWithoutAsking(page, entry())).toBe(false);
        expect(mayAnswerWithoutAsking(request({ type: "main_frame", url: "http://192.168.1.5/" }), entry("192.168.1.5"))).toBe(true);
        expect(mayAnswerWithoutAsking(request({ type: "main_frame", url: "http://müller.example/" }), entry("http://xn--mller-kva.example"))).toBe(true);
    });
    it("eingestellter Proxy: nur mit einem Eintrag für genau diesen Proxy", () => {
        const proxy = request({ type: "main_frame", isProxy: true, challenger: { host: "proxy.firma.example", port: 3128 } });
        const entry = (...URLs: string[]) => ({ URLs }) as Entry;
        expect(mayAnswerWithoutAsking(proxy, entry("http://proxy.firma.example:3128"))).toBe(true);
        expect(mayAnswerWithoutAsking(proxy, entry("https://firma.example", "proxy.firma.example:3128/"))).toBe(true);
        expect(mayAnswerWithoutAsking(proxy, entry("https://firma.example"))).toBe(false);
        expect(mayAnswerWithoutAsking(proxy, entry("http://proxy.firma.example:8080"))).toBe(false);
        expect(mayAnswerWithoutAsking(proxy, entry(url))).toBe(false);
        expect(mayAnswerWithoutAsking(proxy)).toBe(false);
    });
});

describe("challengeUrl", () => {
    it("Website: Adresse der Anfrage", () => {
        expect(challengeUrl(request({}))?.href).toBe(url);
    });
    it("Proxy: dessen Adresse, nie die der Website", () => {
        expect(challengeUrl(request({ isProxy: true, challenger: { host: "proxy.firma.example", port: 3128 } }))?.href)
            .toBe("http://proxy.firma.example:3128/");
        expect(challengeUrl(request({ isProxy: true, challenger: { host: "fd00::1", port: 3128 } }))?.host).toBe("[fd00::1]:3128");
        expect(challengeUrl(request({ isProxy: true }))).toBeNull();
        expect(challengeUrl(request({ isProxy: true, challenger: { host: "", port: 3128 } }))).toBeNull();
    });
});

describe("Automatische Anmeldung bei genau einem Treffer", () => {
    const run = async (more: object, entryUrl = url) => {
        vi.spyOn(Entry, "getUsernameField").mockReturnValue({ value: "u" } as any);
        vi.spyOn(Entry, "getPasswordField").mockReturnValue({ value: "p" } as any);
        Object.assign(configManager.current, { ferryNetworkAuth: true, autoSubmitNetworkAuthWithSingleMatch: true });
        Object.assign(ferry as any, {
            store: { state: { connected: true, ActiveKeePassDatabaseIndex: 0, KeePassDatabases: [] } },
            waitForAllDatabases: async () => undefined,
            findLogins: vi.fn(async () => [{ URLs: [entryUrl] }])
        });
        const auth = new NetworkAuth();
        const dialog = vi.spyOn(auth as any, "showDialog").mockResolvedValue({ cancel: false });
        const response = await auth.provideCredentialsAsync(request(more));
        const searched = (ferry as any).findLogins.mock.calls.map((c: any[]) => c[0]);
        return { response, asked: dialog.mock.calls.length > 0, searched };
    };

    it("Seite selbst: sofort angemeldet", async () => {
        const { response, asked } = await run({ type: "main_frame" });
        expect(response.authCredentials).toEqual({ username: "u", password: "p" });
        expect(asked).toBe(false);
    });
    it("https-Eintrag auf http-Seite: Fenster", async () => {
        const { response, asked } = await run({ type: "main_frame", url: "http://router.example/status" });
        expect(response.authCredentials).toBeUndefined();
        expect(asked).toBe(true);
    });
    it("Proxy: sucht nach dem Proxy und meldet nur mit dessen Eintrag sofort an", async () => {
        const proxy = { type: "main_frame", isProxy: true, challenger: { host: "proxy.firma.example", port: 3128 } };
        const own = await run(proxy, "http://proxy.firma.example:3128");
        expect(own.searched).toEqual(["http://proxy.firma.example:3128/"]);
        expect(own.response.authCredentials).toEqual({ username: "u", password: "p" });
        const other = await run(proxy, "https://firma.example");
        expect(other.response.authCredentials).toBeUndefined();
        expect(other.asked).toBe(true);
    });
    it("Proxy ohne Adresse: der Browser fragt selbst", async () => {
        const { response, asked, searched } = await run({ type: "main_frame", isProxy: true });
        expect(response).toEqual({ cancel: false });
        expect(asked).toBe(false);
        expect(searched).toEqual([]);
    });
    it("eingebetteter Inhalt eines fremden Servers: Fenster", async () => {
        const { response, asked } = await run({ type: "image", initiator: "https://fremd.example" });
        expect(response.authCredentials).toBeUndefined();
        expect(asked).toBe(true);
    });
});
