// Adresse ohne Benutzername und Passwort vor dem Server ("https://name:pw@host/" wird "https://host/"), sonst unverändert.
// Der Server-Teil endet beim ersten "/", "?" oder "#" (im Plugin: URLSummary.WithoutUserInfo)
export function withoutUserInfo(url: string): string {
    return url?.replace(/^([a-z][a-z0-9+.-]*:\/\/)[^/\\?#]*@/i, "$1");
}
