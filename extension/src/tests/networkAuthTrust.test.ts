import { describe, expect, it, vi } from "vitest";
import { mayAnswerWithoutAsking, NetworkAuth } from "../background/NetworkAuth";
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
    it("eingestellter Proxy", () => {
        expect(mayAnswerWithoutAsking(request({ type: "image", isProxy: true }))).toBe(true);
    });
});

describe("Automatische Anmeldung bei genau einem Treffer", () => {
    const run = async (more: object) => {
        vi.spyOn(Entry, "getUsernameField").mockReturnValue({ value: "u" } as any);
        vi.spyOn(Entry, "getPasswordField").mockReturnValue({ value: "p" } as any);
        Object.assign(configManager.current, { ferryNetworkAuth: true, autoSubmitNetworkAuthWithSingleMatch: true });
        Object.assign(ferry as any, {
            store: { state: { connected: true, ActiveKeePassDatabaseIndex: 0, KeePassDatabases: [] } },
            waitForAllDatabases: async () => undefined,
            findLogins: async () => [{}]
        });
        const auth = new NetworkAuth();
        const dialog = vi.spyOn(auth as any, "showDialog").mockResolvedValue({ cancel: false });
        const response = await auth.provideCredentialsAsync(request(more));
        return { response, asked: dialog.mock.calls.length > 0 };
    };

    it("Seite selbst: sofort angemeldet", async () => {
        const { response, asked } = await run({ type: "main_frame" });
        expect(response.authCredentials).toEqual({ username: "u", password: "p" });
        expect(asked).toBe(false);
    });
    it("eingebetteter Inhalt eines fremden Servers: Fenster", async () => {
        const { response, asked } = await run({ type: "image", initiator: "https://fremd.example" });
        expect(response.authCredentials).toBeUndefined();
        expect(asked).toBe(true);
    });
});
