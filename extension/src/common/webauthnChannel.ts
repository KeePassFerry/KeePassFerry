/*
webauthnChannel.ts: Nachrichtenkanal zwischen Seitenwelt (webauthnMain.ts) und Inhaltsskript (PasskeyBridge.ts).
Eigener Name je Erweiterung: Sind die normale und die Prerelease-Erweiterung installiert, hängen sich beide
hintereinander in navigator.credentials ein. Die ohne Verbindung zu KeePass reicht die Anfrage sofort weiter, die
verbundene zeigt ihr Fenster; erst danach kommt der Browser an die Reihe.
*/
export const WEBAUTHN_CHANNEL =
    typeof __PRERELEASE__ !== "undefined" && __PRERELEASE__ ? "keepassferry-webauthn-prerelease" : "keepassferry-webauthn-release";
