import { FerryURL } from "./FerryURL";
import { sameSite } from "./relatedDomains";
import { sameUsername } from "./submittedLogin";

// Erledigt eine neue Anmeldung ein noch offenes Angebot (z. B. für ein vertipptes Passwort)? Ja auf derselben Website
// mit demselben Benutzer; fehlt der Benutzername auf einer Seite (mehrstufige Anmeldung), zählt die Website allein
export function supersedesSubmission(
    previous: { url: string; username: string },
    current: { url: string; username: string }
): boolean {
    const domain = (url: string) => FerryURL.fromString(url ?? "")?.domainOrIPAddress;
    if (!sameSite(domain(previous.url), domain(current.url))) return false;
    return !previous.username || !current.username || sameUsername(previous.username, current.username);
}
