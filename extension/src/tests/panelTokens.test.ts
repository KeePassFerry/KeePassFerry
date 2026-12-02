import { describe, expect, it } from "vitest";
import { issuePanelToken, takePanelToken } from "../background/panelTokens";

// Panels in der Seite nur mit Schlüssel unseres Inhaltsskripts (Hinweis aus einem Sicherheitsreview, wie Bitwarden)
describe("Schlüssel für Panels", () => {
    it("gilt einmal und nur im eigenen Tab", () => {
        const token = issuePanelToken(7);
        expect(token).toMatch(/^[0-9a-f]{32}$/);
        expect(takePanelToken(token, 8)).toBe(false);
        // Auch ein Fehlversuch verbraucht den Schlüssel
        expect(takePanelToken(token, 7)).toBe(false);
        const second = issuePanelToken(7);
        expect(takePanelToken(second, 7)).toBe(true);
        expect(takePanelToken(second, 7)).toBe(false);
    });

    it("ohne oder mit erfundenem Schlüssel keine Verbindung", () => {
        expect(takePanelToken("", 7)).toBe(false);
        expect(takePanelToken(undefined, 7)).toBe(false);
        expect(takePanelToken("0".repeat(32), 7)).toBe(false);
    });

    it("läuft nach 60 Sekunden ab", () => {
        const now = 1_000_000;
        const token = issuePanelToken(3, now);
        expect(takePanelToken(token, 3, now + 61_000)).toBe(false);
    });
});
