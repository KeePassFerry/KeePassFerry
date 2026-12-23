// Anmeldung einer anderen Website in dieser Seite, ermittelt vom Hintergrund und beim Verbinden mitgeschickt
let embedded = false;

export function setForeignEmbedded(value: boolean) {
    embedded = value;
}

// Fremd eingebettet: nichts von selbst ausfüllen, nur nach Auswahl in der Liste mit dem Hinweis
export function isForeignEmbedded(): boolean {
    return embedded || isSandboxed();
}

// Webseite in einer Sandbox ohne allow-same-origin (iframe oder Content-Security-Policy): undurchsichtiger Ursprung,
// obwohl die Adresse die der Website ist. file: hat ebenfalls keinen Ursprung und zählt nicht
export function isSandboxed(): boolean {
    return /^https?:$/.test(window.location.protocol) && self.origin === "null";
}
