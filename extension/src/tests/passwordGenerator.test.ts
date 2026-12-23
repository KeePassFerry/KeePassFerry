import { describe, expect, it } from "vitest";
import {
    ALL_SETS, CHAR_SETS, COMMON_SPECIAL, MANUAL_DEFAULT, MAX_LENGTH, MIN_LENGTH, manualPassword, poolSize, recommendedLength,
    recommendedPassword, validLength, validSettings
} from "../common/passwordGenerator";
import type { ManualProfile } from "../common/passwordGenerator";

const make = (change: Partial<ManualProfile>) => manualPassword({ ...MANUAL_DEFAULT, ...change });
const has = (pw: string, chars: string) => Array.from(pw).some(c => chars.includes(c));

describe("Empfohlen", () => {
    it("20 Zeichen, jede Zeichenart, nur gängige Sonderzeichen", () => {
        const allowed = CHAR_SETS.upper + CHAR_SETS.lower + CHAR_SETS.digit + COMMON_SPECIAL;
        for (let i = 0; i < 200; i++) {
            const pw = recommendedPassword();
            expect(pw).toHaveLength(20);
            for (const set of [CHAR_SETS.upper, CHAR_SETS.lower, CHAR_SETS.digit, COMMON_SPECIAL]) expect(has(pw, set)).toBe(true);
            expect(Array.from(pw).every(c => allowed.includes(c))).toBe(true);
        }
    });

    it("kürzer, wenn das Passwortfeld der Seite weniger annimmt", () => {
        expect(recommendedLength(12)).toBe(12);
        expect(recommendedLength(64)).toBe(20);
        expect(recommendedPassword(8)).toHaveLength(8);
    });
});

describe("Manuell", () => {
    it("erzeugt genau die gewählte Länge", () => {
        for (const length of [MIN_LENGTH, 12, 33, MAX_LENGTH]) expect(make({ length })).toHaveLength(length);
    });

    it("enthält jede gewählte Zeichenart und keine andere", () => {
        for (let i = 0; i < 200; i++) {
            expect(make({ sets: ["lower", "digit"], length: 8 })).toMatch(/^(?=.*[a-z])(?=.*[0-9])[a-z0-9]{8}$/);
            const pw = make({ length: MIN_LENGTH });
            for (const set of ALL_SETS) expect(has(pw, CHAR_SETS[set])).toBe(true);
        }
    });

    it("deckt alle druckbaren ASCII-Zeichen außer dem Leerzeichen ab, ohne Überschneidung", () => {
        const all = ALL_SETS.map(s => CHAR_SETS[s]).join("");
        expect(all).toHaveLength(94);
        expect(new Set(all).size).toBe(94);
    });

    it("schließt ähnlich aussehende und angegebene Zeichen aus", () => {
        for (let i = 0; i < 50; i++) expect(make({ length: 100, exclude: "xyz", noLookAlikes: true })).not.toMatch(/[O0Il1|xyz]/);
    });

    it("ohne Zeichen kein Passwort", () => {
        expect(make({ sets: [] })).toBe("");
        expect(poolSize({ ...MANUAL_DEFAULT, sets: ["digit"], exclude: "0123456789" })).toBe(0);
    });

    it("begrenzt eine eingetippte Länge", () => {
        expect(validLength("1")).toBe(MIN_LENGTH);
        expect(validLength("9999")).toBe(MAX_LENGTH);
        expect(validLength("")).toBe(20);
    });
});

describe("Gespeicherte Einstellungen", () => {
    it("ohne Speicherstand: Empfohlen und alle Zeichenarten", () => {
        expect(validSettings(undefined)).toEqual({ profile: "recommended", manual: MANUAL_DEFAULT });
    });

    it("behält gültige Werte", () => {
        const stored = { profile: "manual", manual: { length: 33, sets: ["lower", "digit"], exclude: "ab", noLookAlikes: true } };
        expect(validSettings(stored)).toEqual(stored);
    });

    it("ersetzt ungültige Werte", () => {
        expect(validSettings({ profile: "x", manual: { length: 9999, sets: ["latin1"], exclude: 5 } })).toEqual({ profile: "recommended", manual: MANUAL_DEFAULT });
    });
});
