import { isVisible } from "./visibility";
import { isEditable } from "./OtpFields";

interface FieldRef {
    DOMelement: HTMLInputElement | HTMLSelectElement;
}

/*
Erster Schritt einer zweistufigen Anmeldung, deren Passwortfeld schon im Formular steht, aber erst nach "Weiter"
eingeblendet wird (#63, signin.ea.com): Ist jedes Passwortfeld unsichtbar und das erkannte Benutzerfeld sichtbar,
zählt das Formular als Formular ohne Passwortfeld. Wie Bitwarden (autofill.service.ts, generateLoginFillScript:
loadPasswordFields(pageDetails, canBeHidden = false, …), ohne sichtbares Passwortfeld nur das Benutzerfeld).
*/
export function passwordStepHidden(
    passwordFields: FieldRef[] | undefined,
    otherFields: FieldRef[] | undefined,
    usernameIndex: number | undefined
): boolean {
    if (!passwordFields?.length || usernameIndex == null || usernameIndex < 0) return false;
    const username = otherFields?.[usernameIndex]?.DOMelement;
    if (!(username instanceof HTMLInputElement) || !isEditable(username)) return false;
    return passwordFields.every(f => !(f?.DOMelement instanceof HTMLElement) || !isVisible(f.DOMelement));
}
