import { describe, expect, it } from "vitest";
import { LoginCandidate, matchSubmittedLogin, submittedCredentials, usernameMatches } from "../common/submittedLogin";
import { supersedesSubmission } from "../common/submissionSite";

const entry = (uuid: string, username: string, password: string, dbFileName = "a.kdbx"): LoginCandidate => ({
    uuid,
    dbFileName,
    title: "Eintrag " + uuid,
    username,
    password
});
const form = (username: string, password: string) =>
    [
        username !== null ? { type: "text", value: username } : null,
        password !== null ? { type: "password", value: password } : null
    ].filter(Boolean);

describe("matchSubmittedLogin", () => {
    const max = entry("1", "max@example.com", "alt");

    it("gleicher Benutzer und gleiches Passwort ist bekannt (Groß-/Kleinschreibung beim Benutzer egal)", () => {
        expect(matchSubmittedLogin(form("Max@Example.com", "alt"), [max])).toEqual({ kind: "known" });
    });

    it("gleicher Benutzer mit anderem Passwort ist eine Passwortänderung", () => {
        expect(matchSubmittedLogin(form("max@example.com", "neu"), [max])).toEqual({ kind: "passwordChanged", entry: max });
    });

    it("anderer Benutzer mit gleichem Passwort ist neu (weiteres Konto)", () => {
        expect(matchSubmittedLogin(form("erika@example.com", "alt"), [max])).toEqual({ kind: "new" });
    });

    it("ohne passenden Eintrag ist neu", () => {
        expect(matchSubmittedLogin(form("max@example.com", "neu"), [])).toEqual({ kind: "new" });
    });

    it("mehrere Einträge mit diesem Benutzer: nur der gerade ausgefüllte, sonst nicht raten", () => {
        const zweiter = entry("2", "max@example.com", "anders", "b.kdbx");
        expect(matchSubmittedLogin(form("max@example.com", "neu"), [max, zweiter])).toEqual({ kind: "new" });
        expect(
            matchSubmittedLogin(form("max@example.com", "neu"), [max, zweiter], { uuid: "2", dbFileName: "b.kdbx" })
        ).toEqual({ kind: "passwordChanged", entry: zweiter });
    });

    it("derselbe Eintrag doppelt geliefert zählt einmal", () => {
        expect(matchSubmittedLogin(form("max@example.com", "neu"), [max, { ...max }])).toEqual({
            kind: "passwordChanged",
            entry: max
        });
    });

    it("ohne Benutzerfeld (zweiter Anmeldeschritt) zählt der gerade ausgefüllte Eintrag", () => {
        const erika = entry("3", "erika@example.com", "geheim");
        expect(matchSubmittedLogin(form(null, "neu"), [max, erika], { uuid: "3", dbFileName: "a.kdbx" })).toEqual({
            kind: "passwordChanged",
            entry: erika
        });
        expect(matchSubmittedLogin(form(null, "neu"), [max, erika])).toEqual({ kind: "new" });
        expect(matchSubmittedLogin(form(null, "geheim"), [max, erika], { uuid: "1", dbFileName: "a.kdbx" })).toEqual({
            kind: "known"
        });
    });

    it("nur Benutzername (erster Anmeldeschritt) ist bekannt oder neu, nie eine Passwortänderung", () => {
        expect(matchSubmittedLogin(form("max@example.com", null), [max])).toEqual({ kind: "known" });
        expect(matchSubmittedLogin(form("erika@example.com", null), [max], { uuid: "1", dbFileName: "a.kdbx" })).toEqual({
            kind: "new"
        });
    });

    it("ohne Werte ist neu", () => {
        expect(matchSubmittedLogin([], [max])).toEqual({ kind: "new" });
        expect(matchSubmittedLogin([{ type: "boolean", value: "true" }], [max])).toEqual({ kind: "new" });
    });
});

describe("supersedesSubmission", () => {
    const vorher = { url: "https://konto.example.com/login", username: "max@example.com" };

    it("gleicher Benutzer auf derselben Website erledigt das offene Angebot (auch mit anderer Groß-/Kleinschreibung)", () => {
        expect(supersedesSubmission(vorher, { url: "https://www.example.com/", username: "Max@Example.com" })).toBe(true);
    });

    it("ohne Benutzernamen (Passwortseite einer mehrstufigen Anmeldung) zählt die Website allein", () => {
        expect(supersedesSubmission(vorher, { url: "https://konto.example.com/passwort", username: null })).toBe(true);
        expect(supersedesSubmission({ ...vorher, username: null }, { url: vorher.url, username: "erika@example.com" })).toBe(true);
    });

    it("anderer Benutzer oder andere Website lässt das Angebot stehen", () => {
        expect(supersedesSubmission(vorher, { url: vorher.url, username: "erika@example.com" })).toBe(false);
        expect(supersedesSubmission(vorher, { url: "https://example.org/login", username: "max@example.com" })).toBe(false);
        expect(supersedesSubmission({ url: null, username: "max@example.com" }, vorher)).toBe(false);
    });
});

describe("Maskiertes Passwort", () => {
    it("zählt nur Sternchen nicht als neues Passwort", () => {
        expect(submittedCredentials([{ type: "text", value: "max" }, { type: "password", value: "**********" }]).password).toBeNull();
    });
});

describe("Mehrstufige Anmeldung", () => {
    it("Benutzername ohne @ passt zum Teil vor dem @ im Eintrag", () => {
        expect(usernameMatches("Erika", "erika@example.com")).toBe(true);
        expect(usernameMatches("erika@example.com", "Erika@example.com")).toBe(true);
        expect(usernameMatches("erik", "erika@example.com")).toBe(false);
        expect(usernameMatches("erika@example.org", "erika@example.com")).toBe(false);
        expect(usernameMatches("", "")).toBe(false);
    });

    it("neues Konto mit demselben Passwort wie ein vorhandenes ist neu", () => {
        const vorhanden = entry("1", "max@example.com", "geheim");
        expect(matchSubmittedLogin(form("erika", "geheim"), [vorhanden])).toEqual({ kind: "new" });
        expect(matchSubmittedLogin(form("max", "geheim"), [vorhanden])).toEqual({ kind: "known" });
    });
});

// #66: Passwort mit Platzhalter (z. B. "geheim{TIMEOTP}") wird beim Ausfüllen berechnet und ändert sich von selbst
describe("matchSubmittedLogin mit berechnetem Passwort", () => {
    const vpn: LoginCandidate = { ...entry("v", "max@example.com", "geheim111111"), passwordComputed: true };

    it("bietet kein Aktualisieren an, auch wenn der Code inzwischen ein anderer ist", () => {
        expect(matchSubmittedLogin(form("max@example.com", "geheim222222"), [vpn])).toEqual({ kind: "known" });
    });

    it("ohne Benutzernamen im Formular zählt der ausgefüllte berechnete Eintrag als bekannt", () => {
        expect(matchSubmittedLogin(form(null, "geheim222222"), [vpn], { uuid: "v", dbFileName: "a.kdbx" })).toEqual({ kind: "known" });
    });

    it("ein anderer Benutzer bleibt ein neues Konto", () => {
        expect(matchSubmittedLogin(form("erika@example.com", "geheim222222"), [vpn])).toEqual({ kind: "new" });
    });

    it("Gegenprobe: ohne Kennzeichen wäre es eine Passwortänderung", () => {
        const plain = entry("p", "max@example.com", "geheim111111");
        expect(matchSubmittedLogin(form("max@example.com", "geheim222222"), [plain])).toEqual({ kind: "passwordChanged", entry: plain });
    });
});
