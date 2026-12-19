// KeePass-Platzhalter in Werten, die das Addon speichern will. Gleiche Namensliste wie References.ContainsPlaceholder im
// Plugin; das Plugin prüft zusätzlich durch Auflösen und lehnt beim Speichern endgültig ab
const KNOWN_PLACEHOLDER = new RegExp(
    "\\{(?:(?:REF|S|C|CMD|T-[A-Z0-9_-]+|CLIPBOARD-SET|PICKCHARS|PICKFIELD|NEWPASSWORD|HMACOTP|URL|BASE|VKEY|VKEY-NX|VKEY-EX" +
        "|DELAY|APPACTIVATE|BEEP):[^}]*\\}" +
        "|(?:TITLE|USERNAME|PASSWORD|PASSWORD_ENC|URL|NOTES|BASE|UUID|TIMEOTP|HMACOTP|TOTP|NEWPASSWORD|PICKCHARS|PICKFIELD" +
        "|CLIPBOARD|APPDIR|DOCDIR|INTERNETEXPLORER|FIREFOX|GOOGLECHROME|EDGE|SAFARI|OPERA|GROUP[A-Z_]*|DT_[A-Z_]+|DB_[A-Z_]+" +
        "|ENV_[A-Z0-9_]+|EXPIRYTIME[A-Z_]*|CREATIONTIME[A-Z_]*|LASTMODIFICATIONTIME[A-Z_]*|LASTACCESSTIME[A-Z_]*|TAGS|HOSTNAME" +
        "|USERDOMAIN|USERNAME_ENC)\\})",
    "i"
);

export function containsPlaceholder(value: string): boolean {
    return !!value && value.includes("{") && KNOWN_PLACEHOLDER.test(value);
}

// Neuer Platzhalter: erlaubt ist nur ein Wert, der genau so schon gespeichert war
export function isNewPlaceholder(value: string, ...stored: string[]): boolean {
    return containsPlaceholder(value) && !stored.some(s => s != null && s === value);
}
