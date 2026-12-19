import { describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.stubGlobal("self", globalThis);

import { isPlaceholderRejected } from "../background/jsonrpcClient";

describe("Ablehnung wegen KeePass-Platzhalter", () => {
    it("erkennt den Fehlercode des Plugins", () => {
        expect(isPlaceholderRejected([{ resultWrapper: { error: { message: "PLACEHOLDER_REJECTED: Values from the browser …" } } }])).toBe(true);
    });

    it("andere Fehler und Erfolg zählen nicht", () => {
        expect(isPlaceholderRejected([{ resultWrapper: { error: { message: "oldLoginUUID could not be resolved" } } }])).toBe(false);
        expect(isPlaceholderRejected([{ resultWrapper: {} }])).toBe(false);
        expect(isPlaceholderRejected(null)).toBe(false);
    });
});
