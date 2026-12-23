import type { MatchedField } from "./MatchedField";
import { isEditable } from "./OtpFields";

/*
newPasswordFields.ts: Felder für ein neues Passwort (autocomplete="new-password") nicht von selbst ausfüllen, z. B. beim
Ändern des Passworts. Wie Bitwarden (autofill.service.ts, loadPasswordFields: "new-password" nur mit fillNewPassword).
Manche Seiten kennzeichnen so auch das Feld ihrer Anmeldung: ein Formular mit sichtbarem Benutzerfeld und genau einem
Passwortfeld zählt deshalb weiter als Anmeldung.
*/
export function fieldsToFillAutomatically(passwordFields: MatchedField[], usernameField: MatchedField): MatchedField[] {
    const fields = passwordFields ?? [];
    const username = usernameField?.DOMelement;
    if (fields.length === 1 && username instanceof HTMLInputElement && isEditable(username)) return fields;
    return fields.filter(f => !f.field.locators[0].autocompleteValues?.includes("new-password"));
}
