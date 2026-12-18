// Anmeldung einer anderen Website in dieser Seite, ermittelt vom Hintergrund und beim Verbinden mitgeschickt
let embedded = false;

export function setForeignEmbedded(value: boolean) {
    embedded = value;
}

// Fremd eingebettet: nichts von selbst ausfüllen, nur nach Auswahl in der Liste mit dem Hinweis
export function isForeignEmbedded(): boolean {
    return embedded;
}
