// @vitest-environment jsdom
import { beforeAll, describe, expect, it } from "vitest";
import { FormUtils } from "../page/formsUtils";
import { findUsernameField } from "../page/loginFields";

const logger = { debug: () => {} } as any;

// jsdom berechnet kein Layout; die Erkennung zählt nur sichtbare Felder
beforeAll(() => {
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 100 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 20 });
});

const usernameOf = (result: ReturnType<FormUtils["getFormFields"]>) =>
    result.otherFields[result.actualUsernameIndex].DOMelement.id;

describe("getFormFields", () => {
    it("includes fields from open shadow roots hosted inside the form", () => {
        document.body.innerHTML = `
            <form>
                <input id="input-username" type="email" autocomplete="username">
                <lux-password></lux-password>
            </form>`;
        const shadowRoot = document.querySelector("lux-password").attachShadow({ mode: "open" });
        shadowRoot.innerHTML = "<input id='password' type='password'>";

        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);

        expect(result.pwFields.map(f => f.DOMelement)).toEqual([shadowRoot.getElementById("password")]);
        expect(usernameOf(result)).toBe("input-username");
    });

    it("treats a field with autocomplete=username as the username field", () => {
        document.body.innerHTML = `
            <form>
                <input id="search" type="text">
                <input id="input-username" type="email" autocomplete="username">
            </form>`;

        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);

        expect(result.pwFields).toEqual([]);
        expect(usernameOf(result)).toBe("input-username");
    });

    // Registrierung wie bei SourceForge: Name, E-Mail und Benutzername vor dem Passwort
    const registration = `
        <form>
            <input id="fullname" name="name" type="text" autocomplete="name">
            <input id="email" name="email" type="email" autocomplete="email">
            <input id="username" name="username" type="text" autocomplete="username">
            <input id="password" name="password" type="password" autocomplete="new-password">
            <input id="confirm" name="password_confirm" type="password" autocomplete="new-password">
            <input id="phone" name="phone" type="text" autocomplete="work tel-national">
        </form>`;

    it("saves the declared username field, not the name or e-mail field, of a registration form", () => {
        document.body.innerHTML = registration;
        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
        expect(usernameOf(result)).toBe("username");
    });

    it("fills the declared username field of a registration form", () => {
        document.body.innerHTML = registration;
        expect(findUsernameField().id).toBe("username");
    });

    describe("text field declared as new-password (#85)", () => {
        const passwords = () => new FormUtils(logger).getFormFields(document.forms[0], false, 50).pwFields.map(f => f.DOMelement.id);

        it("stays a text field next to a visible password field, also when that one is revealed", () => {
            document.body.innerHTML = '<form><input id="account" type="text" autocomplete="new-password"><input id="pw" type="password"></form>';
            expect(passwords()).toEqual(["pw"]);
            (document.getElementById("pw") as HTMLInputElement).type = "text";
            expect(passwords()).toEqual(["pw"]);
        });

        it("counts as password when revealed with the eye, next to another password field", () => {
            document.body.innerHTML = '<form><input id="old" type="password"><input id="new" type="password" autocomplete="new-password"></form>';
            passwords();
            (document.getElementById("new") as HTMLInputElement).type = "text";
            expect(passwords()).toEqual(["old", "new"]);
        });

        it("counts as password when the page swaps it with a hidden password field", () => {
            document.body.innerHTML = `<form><input id="hidden" type="password" style="display:none">
                <input id="shown" type="text" autocomplete="new-password"></form>`;
            expect(passwords()).toEqual(["hidden", "shown"]);
        });

        it("a text field declared as current-password always counts as password", () => {
            document.body.innerHTML = '<form><input id="old" type="text" autocomplete="current-password"><input id="new" type="password"></form>';
            expect(passwords()).toEqual(["old", "new"]);
        });
    });

    it("uses the text field right before the password when nothing is declared", () => {
        document.body.innerHTML = `
            <form>
                <input id="name" name="name" type="text">
                <input id="login" name="acct" type="text">
                <input id="password" type="password">
            </form>`;
        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
        expect(usernameOf(result)).toBe("login");
    });

    it("still treats an e-mail field as the username when the form has no username field", () => {
        document.body.innerHTML = `
            <form>
                <input id="email" type="email" autocomplete="email">
                <input id="password" type="password" autocomplete="current-password">
            </form>`;
        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
        expect(usernameOf(result)).toBe("email");
        expect(findUsernameField().id).toBe("email");
    });
});

// #51: Zählerstand-Formular mit Kontakt-E-Mail, ohne Passwort- und Benutzerfeld
describe("form without a username field", () => {
    it("does not take the first text field as the username", () => {
        document.body.innerHTML = `
            <form action="page.php">
                <input class="sch_input" maxlength="9" id="sch_1303678_num_1" name="sch_1303678_num_1" type="text">
                <input class="sch_input" maxlength="9" id="sch_1370385_num_2" name="sch_1370385_num_2" type="text">
                <input class="sch_input" maxlength="9" id="sch_1370386_num_3" name="sch_1370386_num_3" type="text">
                <input name="mobile" type="tel">
                <input name="email" type="email">
            </form>`;
        const result = new FormUtils(logger).getFormFields(document.forms[0], false, 50);
        expect(result.pwFields).toEqual([]);
        expect(result.actualUsernameIndex).toBe(-1);
    });
});
