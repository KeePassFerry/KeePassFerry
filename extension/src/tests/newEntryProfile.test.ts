import { describe, expect, it } from "vitest";
import { ALL_SETS, CHAR_SETS, PROFILE_MAX_LENGTH, PROFILE_MIN_LENGTH, profilePassword, profilePoolSize, validLength } from "../common/newEntryProfile";
import type { NewEntryProfile } from "../common/newEntryProfile";

const KEEPASS_DEFAULT: NewEntryProfile = {
    charSet: true, length: 20, sets: ["upper", "lower", "digit"], include: "", exclude: "", noLookAlikes: false, noRepeat: false
};
const make = (change: Partial<NewEntryProfile>) => profilePassword({ ...KEEPASS_DEFAULT, ...change });

describe("Profil für neue Einträge", () => {
    it("erzeugt genau die gewählte Länge, auch mit mehr Zeichenarten als Stellen", () => {
        for (const length of [PROFILE_MIN_LENGTH, 12, 33, PROFILE_MAX_LENGTH]) {
            expect(make({ length })).toHaveLength(length);
            expect(make({ length, sets: ALL_SETS })).toHaveLength(length);
        }
    });

    it("enthält jede gewählte Zeichenart und keine andere", () => {
        for (let i = 0; i < 200; i++) {
            expect(make({ sets: ["lower", "digit"], length: 8 })).toMatch(/^(?=.*[a-z])(?=.*[0-9])[a-z0-9]{8}$/);
            const pw = make({ sets: ALL_SETS, length: 12 });
            for (const set of ALL_SETS) expect(Array.from(pw).some(c => CHAR_SETS[set].includes(c))).toBe(true);
        }
    });

    it("enthält mindestens eines der zusätzlichen Zeichen", () => {
        for (let i = 0; i < 100; i++) expect(make({ include: "!@#$%&*" })).toMatch(/[!@#$%&*]/);
    });

    it("deckt zusammen alle druckbaren ASCII-Zeichen ab, ohne Überschneidung", () => {
        const ascii = ALL_SETS.filter(s => s !== "latin1").map(s => CHAR_SETS[s]).join("");
        expect(ascii).toHaveLength(95);
        expect(new Set(ascii).size).toBe(95);
    });

    it("schließt ähnlich aussehende und angegebene Zeichen aus, auch bei den zusätzlichen", () => {
        for (let i = 0; i < 50; i++) {
            const pw = make({ length: 100, include: "0€x", exclude: "xyz", noLookAlikes: true });
            expect(pw).not.toMatch(/[O0Il1|xyz]/);
            expect(pw).toHaveLength(100);
        }
    });

    it("verwendet jedes Zeichen höchstens einmal, soweit genug da sind", () => {
        expect(new Set(make({ sets: ["digit"], length: 10, noRepeat: true })).size).toBe(10);
        expect(make({ sets: ["digit"], length: 11, noRepeat: true })).toBe("");
    });

    it("beginnt und endet nicht mit einem Leerzeichen", () => {
        for (let i = 0; i < 100; i++) expect(make({ sets: ["lower", "space"], length: 6 })).toMatch(/^\S.*\S$/);
    });

    it("ohne Zeichen kein Passwort, nur zusätzliche Zeichen genügen", () => {
        expect(make({ sets: [] })).toBe("");
        expect(profilePoolSize({ ...KEEPASS_DEFAULT, sets: [] })).toBe(0);
        expect(make({ sets: [], include: "ab", length: 8 })).toMatch(/^[ab]{8}$/);
    });

    it("begrenzt eine eingetippte Länge", () => {
        expect(validLength("1")).toBe(PROFILE_MIN_LENGTH);
        expect(validLength("9999")).toBe(PROFILE_MAX_LENGTH);
        expect(validLength("")).toBe(20);
        expect(validLength("200", 256)).toBe(200);
    });
});
