import { cryptoRandom } from "./passwordRules";

/*
passwordGenerator.ts: Die Profile "Empfohlen", "Manuell" und "Wörter" des Passwortgenerators. Alle gehören zur Erweiterung.
Dazu kommen die Generator-Profile von KeePass: nur Namen und fertige Passwörter, bearbeitet werden sie in KeePass. Aus jeder gewählten Zeichenart kommt mindestens ein
Zeichen vor.
*/

const LOOK_ALIKES = "O0Il1|";

export const CHAR_SETS = {
    upper: "ABCDEFGHIJKLMNOPQRSTUVWXYZ",
    lower: "abcdefghijklmnopqrstuvwxyz",
    digit: "0123456789",
    special: "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~"
};
// Sonderzeichen für "Empfohlen": ohne Anführungszeichen, Klammern, Schrägstriche und andere oft abgelehnte Zeichen
export const COMMON_SPECIAL = "!#$%&*+-=?@_";

export type CharSetName = keyof typeof CHAR_SETS;
export const ALL_SETS = Object.keys(CHAR_SETS) as CharSetName[];

export interface ManualProfile {
    length: number;
    sets: CharSetName[];
    exclude: string;
    noLookAlikes: boolean;
}

export interface WordsProfile {
    count: number;
    // Zwischen den Wörtern; darf leer sein
    separator: string;
    capitalize: boolean;
    // Eine Ziffer hinter einem der Wörter
    digit: boolean;
}

export type OwnProfile = "recommended" | "manual" | "words";
export type ChosenProfile = OwnProfile | KeePassProfile;
// Profil von KeePass: "keepass:" und der Name
export type KeePassProfile = `keepass:${string}`;

export interface GeneratorSettings {
    // Zuletzt gewähltes Profil
    profile: ChosenProfile;
    // Zuletzt gewählt je Seite des Umschalters; leer: noch keins von KeePass
    own: OwnProfile;
    keepass: KeePassProfile | "";
    manual: ManualProfile;
    words: WordsProfile;
}

export const MIN_LENGTH = 4;
export const MAX_LENGTH = 100;
const RECOMMENDED_LENGTH = 20;

export const MANUAL_DEFAULT: ManualProfile = { length: RECOMMENDED_LENGTH, sets: ALL_SETS, exclude: "", noLookAlikes: false };

export const MIN_WORDS = 4;
export const MAX_WORDS = 10;
export const MAX_SEPARATOR = 3;
export const WORDS_DEFAULT: WordsProfile = { count: 5, separator: "-", capitalize: true, digit: true };

// Eingetippte Anzahl auf den Bereich begrenzen, den das Fenster anbietet
export function validWordCount(value: unknown): number {
    return Math.min(MAX_WORDS, Math.max(MIN_WORDS, Math.round(Number(value)) || WORDS_DEFAULT.count));
}

// Eingetippte Länge auf den Bereich begrenzen, den das Fenster anbietet
export function validLength(value: unknown): number {
    return Math.min(MAX_LENGTH, Math.max(MIN_LENGTH, Math.round(Number(value)) || RECOMMENDED_LENGTH));
}

// Je Zeichenart die verwendbaren Zeichen
function usableSets(p: ManualProfile): string[][] {
    const excluded = new Set(Array.from(p.exclude + (p.noLookAlikes ? LOOK_ALIKES : "")));
    return p.sets.map(k => Array.from(CHAR_SETS[k]).filter(c => !excluded.has(c))).filter(chars => chars.length > 0);
}

// Wie viele verschiedene Zeichen zur Verfügung stehen
export function poolSize(p: ManualProfile): number {
    return usableSets(p).flat().length;
}

function shuffle<T>(list: T[], random: (n: number) => number): T[] {
    for (let i = list.length - 1; i > 0; i--) {
        const j = random(i + 1);
        [list[i], list[j]] = [list[j], list[i]];
    }
    return list;
}

function passwordFrom(sets: string[][], length: number, random: (n: number) => number): string {
    const pool = sets.flat();
    if (!pool.length) return "";
    // Mehr Zeichenarten als Stellen: eine zufällige Auswahl davon
    const chars = shuffle([...sets], random).slice(0, length).map(set => set[random(set.length)]);
    while (chars.length < length) chars.push(pool[random(pool.length)]);
    return shuffle(chars, random).join("");
}

// Passwort mit genau der gewählten Länge; "" wenn die Auswahl keine Zeichen enthält
export function manualPassword(p: ManualProfile, random: (n: number) => number = cryptoRandom): string {
    return passwordFrom(usableSets(p), p.length, random);
}

// Länge für "Empfohlen"; pageMaxLength: Höchstlänge am Passwortfeld der Seite (0: keine Angabe)
export function recommendedLength(pageMaxLength = 0): number {
    return pageMaxLength ? Math.min(RECOMMENDED_LENGTH, pageMaxLength) : RECOMMENDED_LENGTH;
}

export function recommendedPassword(pageMaxLength = 0, random: (n: number) => number = cryptoRandom): string {
    const sets = [CHAR_SETS.upper, CHAR_SETS.lower, CHAR_SETS.digit, COMMON_SPECIAL].map(s => Array.from(s));
    return passwordFrom(sets, recommendedLength(pageMaxLength), random);
}

// Wortlisten mit je 7776 Wörtern (Quellen in NOTICE.md), je Sprachordner in _locales; andere Sprachen nutzen die englische.
// Geladen wird eine Liste erst, wenn das Profil "Wörter" gewählt ist.
const WORD_LISTS: Record<string, () => Promise<{ default: string }>> = {
    de: () => import("./wordLists/de.txt?raw"),
    en: () => import("./wordLists/en.txt?raw")
};

export async function loadWordList(locale: string): Promise<string[]> {
    const list = await (WORD_LISTS[locale] ?? WORD_LISTS.en)();
    return list.default.split(/\r?\n/).filter(w => w);
}

// Jedes Wort wird unabhängig aus der ganzen Liste gezogen
export function wordsPassword(list: string[], p: WordsProfile, random: (n: number) => number = cryptoRandom): string {
    if (!list.length) return "";
    const words = Array.from({ length: p.count }, () => list[random(list.length)]);
    if (p.digit) words[random(words.length)] += CHAR_SETS.digit[random(CHAR_SETS.digit.length)];
    return words.map(w => (p.capitalize ? w.charAt(0).toUpperCase() + w.slice(1) : w)).join(p.separator);
}

const KEEPASS_PREFIX = "keepass:";

export function keepassProfile(name: string): KeePassProfile {
    return `${KEEPASS_PREFIX}${name}`;
}

// Name des KeePass-Profils; null bei den Profilen der Erweiterung
export function keepassProfileName(profile: string): string {
    return typeof profile === "string" && profile.startsWith(KEEPASS_PREFIX) && profile.length > KEEPASS_PREFIX.length ? profile.slice(KEEPASS_PREFIX.length) : null;
}

// Gespeicherte Einstellungen prüfen und ergänzen
export function validSettings(stored: any): GeneratorSettings {
    const m = stored?.manual;
    const manual: ManualProfile = {
        length: validLength(m?.length),
        sets: Array.isArray(m?.sets) ? ALL_SETS.filter(k => m.sets.includes(k)) : ALL_SETS,
        exclude: typeof m?.exclude === "string" ? m.exclude.slice(0, 100) : "",
        noLookAlikes: m?.noLookAlikes === true
    };
    const w = stored?.words;
    const words: WordsProfile = {
        count: validWordCount(w?.count),
        separator: typeof w?.separator === "string" ? w.separator.slice(0, MAX_SEPARATOR) : WORDS_DEFAULT.separator,
        capitalize: w?.capitalize !== false,
        digit: w?.digit !== false
    };
    const isOwn = (p: any) => ["recommended", "manual", "words"].includes(p);
    const isKeePass = (p: any) => keepassProfileName(p) !== null;
    const profile: ChosenProfile = isOwn(stored?.profile) || isKeePass(stored?.profile) ? stored.profile : "recommended";
    return {
        profile,
        // Speicherstand einer früheren Version: nur "profile"
        own: isOwn(profile) ? profile as OwnProfile : isOwn(stored?.own) ? stored.own : "recommended",
        keepass: isKeePass(profile) ? profile as KeePassProfile : isKeePass(stored?.keepass) ? stored.keepass : "",
        manual: poolSize(manual) ? manual : { ...MANUAL_DEFAULT },
        words
    };
}

const SETTINGS_KEY = "ferryPasswordGenerator";

export async function loadGeneratorSettings(): Promise<GeneratorSettings> {
    const stored = await chrome.storage.local.get(SETTINGS_KEY).catch(() => null);
    return validSettings(stored?.[SETTINGS_KEY]);
}

export function saveGeneratorSettings(settings: GeneratorSettings): void {
    chrome.storage.local.set({ [SETTINGS_KEY]: JSON.parse(JSON.stringify(settings)) }).catch(() => undefined);
}
