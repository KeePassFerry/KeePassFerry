import { describe, expect, it, vi } from "vitest";

vi.mock("../background/commands", () => ({ commandManager: { scheduleContextMenuUpdate: vi.fn() } }));
vi.mock("../background/ferryDiag", () => ({ diag: vi.fn() }));
vi.stubGlobal("self", globalThis);

import { inWritableDatabase, writableDatabases } from "../common/writableDatabases";
import { isDatabaseReadOnly } from "../background/jsonrpcClient";

const shared = { fileName: "geteilt.kdbx", readOnly: true };
const own = { fileName: "eigene.kdbx", readOnly: false };

describe("Schreibgeschützte Datenbanken", () => {
    it("nur beschreibbare kommen als Ziel infrage", () => {
        expect(writableDatabases([shared, own])).toEqual([own]);
        expect(writableDatabases([shared])).toEqual([]);
        expect(writableDatabases(null)).toEqual([]);
    });

    it("Einträge einer schreibgeschützten Datenbank werden nicht angeboten, unbekannte schon (das Plugin prüft)", () => {
        const entries = [{ dbFileName: "geteilt.kdbx" }, { dbFileName: "eigene.kdbx" }, { dbFileName: "neu.kdbx" }];
        expect(entries.filter(inWritableDatabase([shared, own])).map(e => e.dbFileName)).toEqual(["eigene.kdbx", "neu.kdbx"]);
    });

    it("erkennt den Fehlercode des Plugins", () => {
        expect(isDatabaseReadOnly([{ resultWrapper: { error: { message: "DATABASE_READ_ONLY: The database …" } } }])).toBe(true);
        expect(isDatabaseReadOnly([{ resultWrapper: { error: { message: "PLACEHOLDER_REJECTED: …" } } }])).toBe(false);
        expect(isDatabaseReadOnly(null)).toBe(false);
    });
});
