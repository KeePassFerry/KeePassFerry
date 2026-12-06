import { FormUtils } from "./formsUtils";
import { MatchResult } from "./MatchResult";
import { FilledField } from "./FilledField";
import { FerryLogger } from "../common/Logger";
import { configManager } from "../common/ConfigManager";
import type { AddonMessage } from "../common/AddonMessage";
import { Action } from "../common/Action";
import { submittedCredentials } from "../common/submittedLogin";
import { MatchedField } from "./MatchedField";
import { looksLikeLoginField } from "./loginFields";
import punycode from "punycode/";

// Klick auf den Absende-Knopf und "submit" kurz danach gehören zu einem Versuch
const SAME_SUBMIT_MS = 1000;

interface SubmitHandlerAttachment {
    target: HTMLElement;
    handler: (e: Event) => void;
    form: HTMLFormElement;
}

export class FormSaving {
    private Logger: FerryLogger;
    private formUtils: FormUtils;
    private SubmitHandlerAttachments: SubmitHandlerAttachment[] = [];
    private EnterHandlerAttachments: { fields: HTMLElement[]; handler: (e: KeyboardEvent) => void }[] = [];
    private matchResult: MatchResult; //TODO:5: May be overkill to have all this data available for saving
    // Letztes ausgewertetes Absenden: Klick auf den Absende-Knopf und das folgende "submit" sind derselbe Versuch
    private lastSubmit: { form: HTMLFormElement; at: number } = null;

    constructor(private myPort: chrome.runtime.Port, logger: FerryLogger, formUtils: FormUtils) {
        this.Logger = logger;
        this.formUtils = formUtils;
    }

    public addSubmitHandler(target: HTMLElement, formToSubmit: HTMLFormElement, enterFields: HTMLElement[] = []) {
        const handler = (e: Event) => this.submitHandler(e, formToSubmit);
        this.SubmitHandlerAttachments.push({
            target: target,
            form: formToSubmit,
            handler: handler
        });
        if (target) target.addEventListener("click", handler);
        formToSubmit.addEventListener("submit", handler);
        // Seiten ohne <form> (z. B. Google) senden beim Drücken der Eingabetaste kein "submit"
        const enterHandler = (e: KeyboardEvent) => {
            if (e.key === "Enter" && !e.isComposing) handler(e);
        };
        for (const field of enterFields) field.addEventListener("keydown", enterHandler);
        this.EnterHandlerAttachments.push({ fields: enterFields, handler: enterHandler });
    }

    // Für die Seiten-Analyse: welcher Knopf je Formular als Absenden gilt, und das letzte erkannte Absenden
    public analysisSubmit(): Record<string, unknown> {
        const label = (el: HTMLElement) =>
            el ? (el.textContent || el.getAttribute("aria-label") || (el as HTMLInputElement).value || el.tagName).trim().slice(0, 40) : null;
        return {
            knoepfe: this.SubmitHandlerAttachments.map(a => ({
                formular: a.form.id === "Ferry-pseudo-form" ? "ohne <form>" : (a.form.getAttribute("action") ?? "").replace(/\?.*$/, "").slice(0, 60),
                knopf: label(a.target),
                eingabetaste: this.EnterHandlerAttachments.some(e => e.fields.length > 0)
            })),
            letztesAbsendenVorSek: this.lastSubmit ? Math.round((Date.now() - this.lastSubmit.at) / 1000) : null
        };
    }

    public removeAllSubmitHandlers() {
        this.SubmitHandlerAttachments.forEach(attachment => {
            if (attachment.target) {
                attachment.target.removeEventListener("click", attachment.handler);
            }
            attachment.form.removeEventListener("submit", attachment.handler);
        });
        this.SubmitHandlerAttachments = [];
        this.EnterHandlerAttachments.forEach(a => a.fields.forEach(f => f.removeEventListener("keydown", a.handler)));
        this.EnterHandlerAttachments = [];
    }

    public updateMatchResult(matchResult: MatchResult) {
        this.matchResult = matchResult;
    }

    // This won't always be called before all event handlers on the web page so on
    // some sites we will store invalid data (in cases where the login scripts
    // mangle the contents of the fields before submitting them).
    //TODO:5: Possibly could slightly reduce incidence of this problem by listening
    // to every click on the document body or tracking all input events but performance?
    private submitHandler(_e: Event, form: HTMLFormElement) {
        this.Logger.debug("submitHandler called");

        // Derselbe Versuch löst Klick und "submit" aus: nur einmal auswerten. Die Handler bleiben aktiv, damit ein
        // weiterer Versuch auf derselben Seite (z. B. nach "Passwort falsch" ohne Neuladen) wieder erkannt wird
        const now = Date.now();
        if (this.lastSubmit?.form === form && now - this.lastSubmit.at < SAME_SUBMIT_MS) return;
        this.lastSubmit = { form, at: now };

        const doc = form.ownerDocument;
        const url = new URL(doc.URL);
        url.hostname = punycode.toUnicode(url.hostname);

        const conf = configManager.siteConfigFor(url.href);
        if (conf.preventSaveNotification) return;

        // Get the appropriate fields from the form.
        const passwordFields: MatchedField[] = [];
        let scanResult: {
            otherFields: MatchedField[];
            actualUsernameIndex?: number;
            pwFields?: MatchedField[];
        };
        try {
            scanResult = this.formUtils.getFormFields(form, true, 50);
        } catch (ex) {
            this.Logger.warn("Lost interest in this form after finding too many fields" + ex);
            return;
        }
        const usernameIndex = scanResult.actualUsernameIndex;
        const passwords = scanResult.pwFields;
        const otherFields = scanResult.otherFields;

        if (passwords.length > 1) {
            // could be password change form or multi-password login form or sign up form
            // naive duplicate finder - more than sufficient for the number of passwords per domain
            let twoPasswordsMatchIndex = -1;
            for (let i = 0; i < passwords.length && twoPasswordsMatchIndex == -1; i++) {
                for (let j = i + 1; j < passwords.length && twoPasswordsMatchIndex == -1; j++) {
                    if (passwords[j].field.value == passwords[i].field.value) {
                        twoPasswordsMatchIndex = j;
                    }
                }
            }

            if (twoPasswordsMatchIndex == -1) {
                // Mehrere verschiedene Passwörter (z. B. Passwort und Antwort auf die Sicherheitsfrage, oder altes und
                // neues Passwort): nur eines übernehmen, wie KeePassXC
                this.Logger.debug("multiple passwords found (with no identical values)");
                passwordFields.push(pickPasswordField(passwords, this.matchResult?.lastFilledPasswords ?? []));
            } // it's probably a password change form, but may be a sign-up form
            else {
                // we need to ignore any fields that were presented to the
                // user as either "old password" or "retype new password"

                this.Logger.debug(
                    "Looks like a password change form or new registration form has been submitted"
                );
                // there may be more than one pair of matches - though, we're plucking for the first one
                // we know the index of one matching password

                // if there are only two passwords we already know that they match
                if (passwords.length == 2) {
                    // Passwort und Wiederholung (Registrierung oder neues Passwort ohne das alte)
                    passwordFields.push(passwords[0]);
                } else {
                    // Drei Felder: altes Passwort, neues Passwort und Wiederholung; das neue zählt
                    passwordFields.push(passwords[twoPasswordsMatchIndex]);
                }
            }
        } else if (passwords != null && passwords[0] != null && passwords[0] != undefined) {
            passwordFields.push(passwords[0]);
        }
        // at this point, at least one passwordField has been chosen

        const nonEmptyPasswordFields = this.removeEmptyFields(passwordFields);
        const nonEmptyOtherFields = this.removeEmptyFields(otherFields);

        // Find the first filled password that is not being submitted or has a changed value
        const differentPassword =
            !this.matchResult ||
            !this.matchResult.lastFilledPasswords ||
            this.hasFieldBeenModified(nonEmptyPasswordFields, this.matchResult.lastFilledPasswords);

        // Find the first filled other field that is not being submitted or has a changed value
        const differentOther =
            !this.matchResult ||
            !this.matchResult.lastFilledOther ||
            this.hasFieldBeenModified(nonEmptyOtherFields, this.matchResult.lastFilledOther);

        // Nur Benutzername und Passwort: Adresse, Häkchen und Ähnliches einer Registrierung gehören nicht in den Eintrag.
        // Ein weiteres Feld (z. B. PIN) fügt der Nutzer bei Bedarf selbst hinzu (Kontextmenü, selectionSave.ts)
        const username = pickUsernameField(otherFields, usernameIndex, nonEmptyPasswordFields.map(f => f.field.value));
        const fields = [...(username ? [username.field] : []), ...nonEmptyPasswordFields.map(f => f.field)];
        // Ohne von uns eingetragenen Benutzernamen (z. B. zweiter Schritt einer mehrstufigen Anmeldung) entscheidet der
        // Hintergrund mit dem Benutzernamen der Vorseite, ob das Konto schon in KeePass ist
        if (differentPassword || differentOther || !this.matchResult?.lastFilledOther?.length) {
            const submittedData = {
                url: url.href,
                fields,
                title: siteTitle(doc, url)
            };

            this.myPort.postMessage({ submittedData } as AddonMessage);
        } else {
            // Unverändert mit den eingetragenen Daten angemeldet: kein Speichern-Hinweis, aber ein noch offenes Angebot
            // desselben Benutzers (z. B. für ein vorher vertipptes Passwort) ist damit erledigt
            this.myPort.postMessage({
                action: Action.FilledLoginSubmitted,
                submittedUsername: submittedCredentials(fields).username
            } as AddonMessage);
        }
    }

    private removeEmptyFields(fields: MatchedField[]) {
        return fields.filter(f => f.field.value || f.field.type === "boolean");
    }

    private hasFieldBeenModified(
        newlySubmittedFields: MatchedField[],
        previouslyFilledFields: FilledField[]
    ) {
        return !!previouslyFilledFields.find(filledField => {
            const submittedField = newlySubmittedFields.find(
                f => filledField.DOMelement == f.DOMelement
            );

            // If we haven't submitted the same DOM element we filled in
            if (!submittedField) return true;

            if (submittedField.field.value != filledField.value) return true;

            return false;
        });
    }
}

// Benutzerfeld eines abgeschickten Formulars. Die Erkennung nimmt ohne weitere Angaben das letzte Textfeld vor dem
// Passwort; in einer Registrierung kann das z. B. der Ort sein, dann hat ein E-Mail- oder Anmeldefeld Vorrang
// Ein Feld mit dem abgeschickten Passwort als Wert ist nie der Benutzername
export function pickUsernameField(others: MatchedField[], detectedIndex: number, passwords: string[] = []): MatchedField {
    const usable = others.filter(f => f.field.type === "text" && f.field.value && !passwords.includes(f.field.value));
    const detected = usable.includes(others[detectedIndex]) ? others[detectedIndex] : null;
    const isLogin = (f: MatchedField) => looksLikeLoginField(f.DOMelement as HTMLInputElement);
    if (detected && isLogin(detected)) return detected;
    return usable.find(f => (f.DOMelement as HTMLInputElement).type === "email") ?? usable.find(isLogin) ?? detected ?? usable[0] ?? null;
}

// Von mehreren verschiedenen Passwörtern das erste, das KeePassFerry nicht selbst eingetragen hat (Passwort ändern:
// das neue statt des alten); sonst das erste (Registrierung: das Passwort vor Sicherheitsantwort o. Ä.)
export function pickPasswordField(passwords: MatchedField[], lastFilled: FilledField[]): MatchedField {
    const filledValues = lastFilled.map(f => f.value).filter(v => !!v);
    return passwords.find(p => !filledValues.includes(p.field.value)) ?? passwords[0];
}

// Titel für einen neuen Eintrag: der Name, den die Website selbst angibt (og:site_name, application-name),
// sonst der Hostname ohne "www." – der Seitentitel ("Register New Account - …") taugt dafür selten
function siteTitle(doc: Document, url: URL): string {
    const meta = (selector: string) => doc.querySelector<HTMLMetaElement>(selector)?.content?.trim();
    const name = meta('meta[property="og:site_name"]') || meta('meta[name="application-name"]');
    if (name && name.length <= 60) return name;
    return url.hostname.replace(/^www\./, "") || doc.title;
}
