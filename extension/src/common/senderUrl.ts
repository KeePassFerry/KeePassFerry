import { withoutUserInfo } from "./urlUserInfo";

// Von der Seite gemeldete Adresse (ohne Benutzername und Passwort), wenn sie zu der passt, die der Browser für den Frame nennt, sonst null.
// Verglichen werden Protokoll, Server und Port: der Browser nennt die Adresse beim Verbinden, der Pfad kann sich
// seitdem ohne Neuladen geändert haben. Adressen ohne Server (lokale Dateien) müssen bis auf den Anker gleich sein
export function confirmedPageUrl(senderUrl: string | undefined, reported: string | undefined): string | null {
    try {
        const actual = new URL(senderUrl);
        const claimed = new URL(reported);
        if (actual.origin !== claimed.origin) return null;
        if (actual.origin === "null" && actual.href.split("#")[0] !== claimed.href.split("#")[0]) return null;
        return withoutUserInfo(reported);
    } catch (e) {
        return null;
    }
}
