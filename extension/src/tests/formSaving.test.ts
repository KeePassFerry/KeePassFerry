// @vitest-environment jsdom
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("../common/ConfigManager", () => ({ configManager: { siteConfigFor: () => ({}) } }));

import { FormSaving } from "../page/formSaving";
import { FormUtils } from "../page/formsUtils";
import { togglesPassword } from "../page/formFilling";

const logger = { debug: () => undefined, warn: () => undefined, info: () => undefined } as any;

// jsdom berechnet kein Layout; die Erkennung zählt nur sichtbare Felder
beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 100 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 20 });
});

beforeEach(() => {
    vi.useFakeTimers();
});

afterEach(() => {
    vi.useRealTimers();
});

// Anmeldeformular, das KeePassFerry mit benutzer/passwort ausgefüllt hat
function filledLoginForm(benutzer: string, passwort: string) {
    document.body.innerHTML = `
        <form>
            <input id="benutzer" type="email" autocomplete="username">
            <input id="passwort" type="password" autocomplete="current-password">
            <button type="submit">Anmelden</button>
        </form>`;
    const form = document.forms[0];
    // Wie eine Seite, die selbst prüft und nicht neu lädt
    form.addEventListener("submit", e => e.preventDefault());
    const user = document.getElementById("benutzer") as HTMLInputElement;
    const pass = document.getElementById("passwort") as HTMLInputElement;
    const button = form.querySelector("button");
    user.value = benutzer;
    pass.value = passwort;
    const port = { postMessage: vi.fn() };
    const saving = new FormSaving(port as any, logger, new FormUtils(logger));
    saving.updateMatchResult({
        lastFilledOther: [{ DOMelement: user, value: benutzer }],
        lastFilledPasswords: [{ DOMelement: pass, value: passwort }]
    } as any);
    saving.addSubmitHandler(button, form);
    const submit = () => form.dispatchEvent(new Event("submit", { cancelable: true }));
    return { button, pass, port, submit };
}

// Registrierung: Felder wie auf der Seite, abgeschickt ohne vorheriges Ausfüllen durch KeePassFerry
function submitRegistration(html: string) {
    document.body.innerHTML = `<form>${html}<button type="submit">Registrieren</button></form>`;
    const form = document.forms[0];
    form.addEventListener("submit", e => e.preventDefault());
    const port = { postMessage: vi.fn() };
    const saving = new FormSaving(port as any, logger, new FormUtils(logger));
    saving.addSubmitHandler(form.querySelector("button"), form);
    form.dispatchEvent(new Event("submit", { cancelable: true }));
    return port.postMessage.mock.calls[0][0].submittedData.fields.map((f: any) => [f.type, f.value]);
}

const sentPassword = (msg: any) => msg.submittedData?.fields.find((f: any) => f.type === "password").value;

describe("FormSaving beim Absenden", () => {
    it("meldet eine unverändert abgeschickte Anmeldung nur mit dem Benutzernamen, ohne Zugangsdaten", () => {
        const { port, submit } = filledLoginForm("max@example.com", "test3");
        submit();
        expect(port.postMessage).toHaveBeenCalledTimes(1);
        expect(port.postMessage).toHaveBeenCalledWith({ action: "filledLoginSubmitted", submittedUsername: "max@example.com" });
    });

    it("schickt geänderte Zugangsdaten wie bisher zum Speichern", () => {
        const { pass, port, submit } = filledLoginForm("max@example.com", "test3");
        pass.value = "test6";
        submit();
        expect(port.postMessage).toHaveBeenCalledTimes(1);
        const msg = port.postMessage.mock.calls[0][0];
        expect(msg.action).toBeUndefined();
        expect(sentPassword(msg)).toBe("test6");
    });

    it("übernimmt aus einer Registrierung nur Benutzername und Passwort", () => {
        const fields = submitRegistration(`
            <input name="strasse" value="Musterweg 1">
            <input name="plz" value="94469">
            <input type="checkbox" name="agb" checked>
            <select name="land"><option value="de" selected>DE</option></select>
            <input name="email" type="email" autocomplete="email" value="max@example.com">
            <input name="pw" type="password" value="geheim">
            <input name="pw2" type="password" value="geheim">`);
        expect(fields).toEqual([["text", "max@example.com"], ["password", "geheim"]]);
    });

    it("nimmt das E-Mail-Feld, wenn direkt vor dem Passwort ein anderes Textfeld steht", () => {
        const fields = submitRegistration(`
            <input name="mail" type="email" value="max@example.com">
            <input name="ort" value="Grafling">
            <input name="pw" type="password" value="geheim">`);
        expect(fields).toEqual([["text", "max@example.com"], ["password", "geheim"]]);
    });

    it("nimmt das Feld vor dem Passwort, wenn nichts auf ein anderes Anmeldefeld hinweist", () => {
        const fields = submitRegistration(`
            <input name="firma" value="Muster GmbH">
            <input name="kdnr" value="123456">
            <input name="pw" type="password" value="geheim">`);
        expect(fields).toEqual([["text", "123456"], ["password", "geheim"]]);
    });

    it("findet den Benutzernamen auch, wenn davor ein leeres Feld steht", () => {
        const fields = submitRegistration(`
            <input name="titel" value="">
            <input name="benutzer" value="max">
            <input name="pw" type="password" value="geheim">`);
        expect(fields).toEqual([["text", "max"], ["password", "geheim"]]);
    });

    it("wertet Klick auf den Absende-Knopf und das folgende Absenden nur einmal aus", () => {
        const { button, pass, port } = filledLoginForm("max@example.com", "test3");
        pass.value = "test6";
        button.click();
        expect(port.postMessage).toHaveBeenCalledTimes(1);
    });

    it("erkennt einen weiteren Versuch auf derselben Seite (vertippt, dann richtig, ohne Neuladen)", () => {
        const { pass, port, submit } = filledLoginForm("max@example.com", "test3");
        pass.value = "test6";
        submit();
        vi.advanceTimersByTime(3000);
        pass.value = "test3";
        submit();
        expect(port.postMessage).toHaveBeenCalledTimes(2);
        expect(sentPassword(port.postMessage.mock.calls[0][0])).toBe("test6");
        expect(port.postMessage.mock.calls[1][0]).toEqual({
            action: "filledLoginSubmitted",
            submittedUsername: "max@example.com"
        });
    });

    // Telekom-Registrierung, zweiter Schritt: Passwort per Auge eingeblendet, Wiederholung, Sicherheitsantwort verdeckt
    function submitAfterDetection(html: string, beforeSubmit: () => void) {
        document.body.innerHTML = `<form>${html}<button type="submit">Weiter</button></form>`;
        const form = document.forms[0];
        form.addEventListener("submit", e => e.preventDefault());
        const port = { postMessage: vi.fn() };
        const utils = new FormUtils(logger);
        utils.getFormFields(form, false, 50);
        const saving = new FormSaving(port as any, logger, utils);
        saving.addSubmitHandler(form.querySelector("button"), form);
        beforeSubmit();
        form.dispatchEvent(new Event("submit", { cancelable: true }));
        return port.postMessage.mock.calls[0][0].submittedData.fields.map((f: any) => [f.type, f.value]);
    }

    it("zählt ein eingeblendetes Passwortfeld weiter als Passwort, nicht als Benutzername", () => {
        const fields = submitAfterDetection(
            `<input id="pw" name="pw" type="password">
            <input id="pw2" name="pw2" type="password">
            <input id="antwort" name="antwort" type="password">`,
            () => {
                (document.getElementById("pw") as HTMLInputElement).value = "Geheim-1";
                (document.getElementById("pw2") as HTMLInputElement).value = "Geheim-1";
                (document.getElementById("antwort") as HTMLInputElement).value = "Bello";
                (document.getElementById("pw") as HTMLInputElement).type = "text";
            }
        );
        expect(fields).toEqual([["password", "Geheim-1"]]);
    });

    it("zählt ein Textfeld mit autocomplete=new-password als Passwort", () => {
        const fields = submitRegistration(`
            <input name="email" type="email" value="max@example.com">
            <input name="pw" type="text" autocomplete="new-password" value="geheim">`);
        expect(fields).toEqual([["text", "max@example.com"], ["password", "geheim"]]);
    });

    it("nimmt ein als new-password gekennzeichnetes Kontofeld neben dem Passwortfeld als Benutzernamen (#85)", () => {
        const fields = submitRegistration(`
            <input type="text" autocomplete="new-password" placeholder="账号" value="mein-konto">
            <input type="password" value="geheim">`);
        expect(fields).toEqual([["text", "mein-konto"], ["password", "geheim"]]);
    });

    it("übernimmt von verschiedenen Passwörtern nur das erste (Passwort vor Sicherheitsantwort)", () => {
        const fields = submitRegistration(`
            <input name="email" type="email" value="max@example.com">
            <input name="pw" type="password" value="geheim">
            <input name="antwort" type="password" value="Bello">`);
        expect(fields).toEqual([["text", "max@example.com"], ["password", "geheim"]]);
    });

    it("nimmt beim Ändern das neue Passwort, nicht das von KeePassFerry eingetragene alte", () => {
        document.body.innerHTML = `
            <form>
                <input id="alt" type="password" value="alt-1">
                <input id="neu" type="password" value="neu-2">
                <button type="submit">Speichern</button>
            </form>`;
        const form = document.forms[0];
        form.addEventListener("submit", e => e.preventDefault());
        const port = { postMessage: vi.fn() };
        const saving = new FormSaving(port as any, logger, new FormUtils(logger));
        saving.updateMatchResult({
            lastFilledOther: [],
            lastFilledPasswords: [{ DOMelement: document.getElementById("alt"), value: "alt-1" }]
        } as any);
        saving.addSubmitHandler(form.querySelector("button"), form);
        form.dispatchEvent(new Event("submit", { cancelable: true }));
        expect(sentPassword(port.postMessage.mock.calls[0][0])).toBe("neu-2");
    });

    it("nimmt nie ein Feld mit dem Passwort als Wert als Benutzernamen", () => {
        const fields = submitRegistration(`
            <input name="kopie" value="geheim">
            <input name="pw" type="password" value="geheim">`);
        expect(fields).toEqual([["password", "geheim"]]);
    });
});

describe("togglesPassword", () => {
    const button = (html: string) => {
        document.body.innerHTML = html;
        return document.body.firstElementChild;
    };

    it("erkennt das Auge zum Einblenden des Passworts", () => {
        expect(togglesPassword(button("<button type=\"button\" class=\"password-toggle\"><svg></svg></button>"))).toBe(true);
        expect(togglesPassword(button("<button type=\"button\" id=\"showPasswort\"></button>"))).toBe(true);
    });

    it("lässt beschriftete Absende-Knöpfe wie Googles passwordNext stehen", () => {
        expect(togglesPassword(button("<button type=\"button\" id=\"passwordNext\">Weiter</button>"))).toBe(false);
        expect(togglesPassword(button("<input type=\"submit\" class=\"password-submit\">"))).toBe(false);
        expect(togglesPassword(button("<button type=\"button\" class=\"eye\"></button>"))).toBe(false);
    });
});
