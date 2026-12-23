// @vitest-environment jsdom
import { describe, expect, it } from "vitest";
import { isOtpField } from "../page/OtpFields";

// Codefeld ohne eigenen Hinweis: das Formular nennt die Zwei-Faktor-Abfrage (WHMCS-Kundenportale, z. B. United Hoster).
// Jede Bedingung für sich reicht nicht
const codeFields = (html: string) => {
    document.body.innerHTML = html;
    return Array.from(document.querySelectorAll("input")).filter(isOtpField).map(el => el.name);
};

describe("Formular weist sich als Zwei-Faktor-Abfrage aus", () => {
    it("WHMCS: key im Abfrage-Formular, nicht der Backup-Code daneben", () => {
        expect(codeFields(`
            <form id="frmTwoFactorChallenge" class="loginForm"><input type="hidden" name="token">
                <input type="text" name="key" maxlength="6" class="form-control input-lg"><input type="submit" value="Login"></form>
            <form id="frmTwoFactorBackup" class="loginForm hidden">
                <input type="text" name="twofabackupcode" placeholder="Bitte geben Sie Ihren Backup-Code ein"></form>`)).toEqual(["key"]);
    });

    it("mit Häkchen „Gerät merken“", () => {
        expect(codeFields("<form name='otpForm'><input name='key' maxlength='6'><input type='checkbox' name='remember'></form>")).toEqual(["key"]);
    });

    it.each([
        ["anderes Formular", "<form id='loginForm'><input name='key' maxlength='6'></form>"],
        ["ohne Formular", "<input name='key' maxlength='6'>"],
        ["ohne Länge", "<form id='twoFactorForm'><input name='key'></form>"],
        ["Telefonnummer", "<form id='twoFactorForm'><input name='nummer' maxlength='15'></form>"],
        ["Postleitzahl", "<form id='twoFactorForm'><input name='plz' maxlength='5'></form>"],
        ["mehrere Felder", "<form id='twoFactorSetup'><input name='user' maxlength='8'><input type='password' name='pw'></form>"],
        ["Feld neben einer Auswahl", "<form id='twoFactorSetup'><select name='land'></select><input name='vorwahl' maxlength='6'></form>"],
        ["SMS-Formular", "<form id='twoFactorSms'><input name='key' maxlength='6'></form>"],
        ["Backup-Formular", "<form id='frmTwoFactorBackup'><input name='key' maxlength='8'></form>"],
        ["Passwortfeld", "<form id='twoFactorForm'><input type='password' name='pw' maxlength='8'></form>"],
        ["Wort im Wort", "<form id='photoptForm'><input name='key' maxlength='6'></form>"]
    ])("nicht: %s", (_name, html) => {
        expect(codeFields(html)).toEqual([]);
    });
});
