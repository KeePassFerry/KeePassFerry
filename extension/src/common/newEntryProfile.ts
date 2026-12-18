import { cryptoRandom } from "./passwordRules";

/*
newEntryProfile.ts: Das KeePass-Profil "(Automatisch generierte Passwörter für neue Einträge)" im Passwortgenerator der
Erweiterung. Länge und Zeichenarten gelten gemeinsam für KeePass und KeePassFerry (Plugin: NewEntryPasswordProfile.cs);
das Passwort erzeugt die Erweiterung selbst. Zeichensätze wie KeePassLib PwCharSet. Anders als in KeePass kommt aus
jeder gewählten Zeichenart und den zusätzlichen Zeichen mindestens eines vor.
*/

const LOOK_ALIKES = "O0Il1|";
// Lateinisch-1, Ergänzung: U+00A1 bis U+00FF ohne das unsichtbare weiche Trennzeichen U+00AD
const LATIN1 = Array.from({ length: 0xff - 0xa1 + 1 }, (_, i) => 0xa1 + i)
    .filter(c => c !== 0xad)
    .map(c => String.fromCharCode(c))
    .join("");

export const CHAR_SETS = {
    upper: "ABCDEFGHIJKLMNOPQRSTUVWXYZ",
    lower: "abcdefghijklmnopqrstuvwxyz",
    digit: "0123456789",
    minus: "-",
    underline: "_",
    space: " ",
    special: "!\"#$%&'*+,./:;=?@\\^`|~",
    brackets: "[]{}()<>",
    latin1: LATIN1
};

export type CharSetName = keyof typeof CHAR_SETS;
export const ALL_SETS = Object.keys(CHAR_SETS) as CharSetName[];

export interface NewEntryProfile {
    // false: in KeePass auf Muster oder eigenen Algorithmus gestellt; dann erzeugt KeePass das Passwort
    charSet: boolean;
    length: number;
    sets: CharSetName[];
    // Zusätzlich verwendete und ausgeschlossene Zeichen
    include: string;
    exclude: string;
    noLookAlikes: boolean;
    // Jedes Zeichen höchstens einmal
    noRepeat: boolean;
}

export const PROFILE_MIN_LENGTH = 4;
export const PROFILE_MAX_LENGTH = 100;

// Eingetippte Länge auf den Bereich begrenzen, den das Fenster anbietet
export function validLength(value: unknown, max = PROFILE_MAX_LENGTH): number {
    return Math.min(max, Math.max(PROFILE_MIN_LENGTH, Math.round(Number(value)) || 20));
}

function usableSets(s: NewEntryProfile): { required: string[][]; pool: string[] } {
    const excluded = new Set(Array.from((s.exclude ?? "") + (s.noLookAlikes ? LOOK_ALIKES : "")));
    const usable = (chars: string) => Array.from(chars).filter(c => !excluded.has(c));
    const required = s.sets.map(k => usable(CHAR_SETS[k] ?? "")).filter(chars => chars.length > 0);
    const included = usable(s.include ?? "");
    if (included.length) required.push(included);
    return { required, pool: Array.from(new Set(required.flat())) };
}

// Wie viele verschiedene Zeichen zur Verfügung stehen
export function profilePoolSize(s: NewEntryProfile): number {
    return usableSets(s).pool.length;
}

// Passwort mit genau der gewählten Länge; "" wenn die Auswahl keines zulässt
export function profilePassword(s: NewEntryProfile, random: (n: number) => number = cryptoRandom): string {
    const { required, pool } = usableSets(s);
    if (!pool.length || (s.noRepeat && pool.length < s.length)) return "";
    const shuffle = <T>(list: T[]) => {
        for (let i = list.length - 1; i > 0; i--) {
            const j = random(i + 1);
            [list[i], list[j]] = [list[j], list[i]];
        }
        return list;
    };
    for (let attempt = 0; attempt < 100; attempt++) {
        const chars: string[] = [];
        const add = (from: string[]) => {
            const free = s.noRepeat ? from.filter(c => !chars.includes(c)) : from;
            if (free.length) chars.push(free[random(free.length)]);
        };
        // Mehr Zeichenarten als Stellen: eine zufällige Auswahl davon
        for (const set of shuffle([...required]).slice(0, s.length)) add(set);
        while (chars.length < s.length) add(pool);
        shuffle(chars);
        // Leerzeichen am Anfang oder Ende schneiden viele Websites ab
        if (chars[0] !== " " && chars[chars.length - 1] !== " ") return chars.join("");
    }
    return "";
}
