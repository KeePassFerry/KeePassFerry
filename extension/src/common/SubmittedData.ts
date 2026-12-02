import { Field } from "./model/Field";

export interface SubmittedData {
    url: string;
    fields: Field[];
    title: string;
    // Vom Hintergrund gesetzt: vorhandener Eintrag mit diesem Benutzernamen, aber anderem Passwort (Passwort geändert);
    // label ist der Benutzername bzw. Titel für den Hinweis
    // passwordFrom: Titel des Eintrags, aus dem das Passwort per Feldreferenz stammt (#62)
    updateTarget?: { uuid: string; dbFileName: string; label: string; passwordFrom?: string };
    // Nur bei HTTP-Anmeldung (Netzwerkanmeldung): Bereich des Servers, wird im neuen Eintrag mitgespeichert
    httpRealm?: string;
}
