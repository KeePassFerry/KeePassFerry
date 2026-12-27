import { describe, expect, it } from "vitest";
import {
    ALL_SETS, CHAR_SETS, COMMON_SPECIAL, MANUAL_DEFAULT, MAX_LENGTH, MAX_WORDS, MIN_LENGTH, MIN_WORDS, WORDS_DEFAULT, keepassProfile,
    keepassProfileName, loadWordList, manualPassword, poolSize, recommendedLength, recommendedPassword, validLength, validSettings, validWordCount, wordsPassword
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

describe("Wörter", () => {
    it.each(["de", "en"])("Liste %s: 7776 verschiedene Wörter aus Kleinbuchstaben", async locale => {
        const list = await loadWordList(locale);
        expect(list).toHaveLength(7776);
        expect(new Set(list).size).toBe(7776);
        expect(list.every(w => /^[a-z]+(-[a-z]+)?$/.test(w))).toBe(true);
    });

    it("andere Sprachen bekommen die englische Liste", async () => {
        const en = await loadWordList("en");
        expect(await loadWordList("zh_CN")).toEqual(en);
        expect(await loadWordList("")).toEqual(en);
        expect(await loadWordList("de")).not.toEqual(en);
    });

    it("Vorgabe: fünf Wörter mit großem Anfang, Bindestrich und genau einer Ziffer", async () => {
        const list = await loadWordList("de");
        const seen = new Set<string>();
        for (let i = 0; i < 200; i++) {
            const pw = wordsPassword(list, WORDS_DEFAULT);
            expect(pw).toMatch(/^[A-Z][a-z]+[0-9]?(-[A-Z][a-z]+[0-9]?){4}$/);
            expect(pw.replace(/[^0-9]/g, "")).toHaveLength(1);
            expect(pw.split("-").every(w => list.includes(w.replace(/[0-9]/, "").toLowerCase()))).toBe(true);
            seen.add(pw);
        }
        expect(seen.size).toBe(200);
    });

    it("Anzahl, Trennzeichen, Großschreibung und Ziffer lassen sich ändern", () => {
        const first = () => 0;
        const p = { count: 4, separator: " ", capitalize: false, digit: false };
        expect(wordsPassword(["eins", "zwei"], p, first)).toBe("eins eins eins eins");
        expect(wordsPassword(["eins"], { ...p, separator: "", capitalize: true, digit: true }, first)).toBe("Eins0EinsEinsEins");
    });

    it("zieht jedes Wort aus der ganzen Liste", () => {
        const asked: number[] = [];
        wordsPassword(Array(7776).fill("x"), { ...WORDS_DEFAULT, digit: false }, n => (asked.push(n), n - 1));
        expect(asked).toEqual([7776, 7776, 7776, 7776, 7776]);
    });

    it("ohne Liste kein Passwort", () => {
        expect(wordsPassword([], WORDS_DEFAULT)).toBe("");
    });

    it("begrenzt eine eingetippte Anzahl", () => {
        expect(validWordCount("1")).toBe(MIN_WORDS);
        expect(validWordCount("99")).toBe(MAX_WORDS);
        expect(validWordCount("")).toBe(5);
    });
});

describe("Gespeicherte Einstellungen", () => {
    it("ohne Speicherstand: Empfohlen und alle Zeichenarten", () => {
        expect(validSettings(undefined)).toEqual({ profile: "recommended", own: "recommended", keepass: "", manual: MANUAL_DEFAULT, words: WORDS_DEFAULT });
    });

    it("behält gültige Werte", () => {
        const stored = {
            profile: "words",
            own: "words",
            keepass: "keepass:Bank",
            manual: { length: 33, sets: ["lower", "digit"], exclude: "ab", noLookAlikes: true },
            words: { count: 7, separator: "", capitalize: false, digit: false }
        };
        expect(validSettings(stored)).toEqual(stored);
    });

    it("Speicherstand einer früheren Version: bleibt, Wörter mit den Vorgaben", () => {
        const stored = { profile: "manual", manual: { length: 33, sets: ["lower", "digit"], exclude: "ab", noLookAlikes: true } };
        expect(validSettings(stored)).toEqual({ ...stored, own: "manual", keepass: "", words: WORDS_DEFAULT });
    });

    it("ersetzt ungültige Werte", () => {
        expect(validSettings({ profile: "x", manual: { length: 9999, sets: ["latin1"], exclude: 5 }, words: { count: 99, separator: "-----" } }))
            .toEqual({ profile: "recommended", own: "recommended", keepass: "", manual: MANUAL_DEFAULT, words: { ...WORDS_DEFAULT, count: MAX_WORDS, separator: "---" } });
    });
});

describe("Profile aus KeePass", () => {
    it("Name hin und zurück, auch wenn er wie ein eigenes Profil heißt", () => {
        for (const name of ["Bank", "manual", "keepass:x", "Größe: 16"]) expect(keepassProfileName(keepassProfile(name))).toBe(name);
        for (const own of ["recommended", "manual", "words", "site", "", "keepass:", null]) expect(keepassProfileName(own)).toBeNull();
    });

    it("beide Seiten des Umschalters behalten ihr Profil", () => {
        const s = validSettings({ profile: "keepass:Bank", own: "manual", keepass: "keepass:Alt" });
        expect([s.profile, s.own, s.keepass]).toEqual(["keepass:Bank", "manual", "keepass:Bank"]);
        const wrong = validSettings({ profile: "words", own: "keepass:Bank", keepass: "manual" });
        expect([wrong.own, wrong.keepass]).toEqual(["words", ""]);
    });

    it("die Auswahl bleibt gespeichert, Unbekanntes wird zu Empfohlen", () => {
        expect(validSettings({ profile: "keepass:Bank" }).profile).toBe("keepass:Bank");
        expect(validSettings({ profile: "keepass:" }).profile).toBe("recommended");
        expect(validSettings({ profile: "bank" }).profile).toBe("recommended");
        expect(validSettings({ profile: 5 }).profile).toBe("recommended");
    });
});
