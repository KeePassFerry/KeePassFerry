/*
panelTokens.ts: Schlüssel für die Panels in der Seite (Passwortgenerator, Liste am Feld). Die Panel-Seiten müssen für
jede Website ladbar sein (web_accessible_resources), sonst ließen sie sich nicht als iframe einblenden. Damit eine
fremde Seite, die panels.html selbst einbettet, weder Daten bekommt noch etwas auslösen kann, verbindet sich ein Panel
nur mit einem Schlüssel, den unser Inhaltsskript kurz vorher für diesen Tab geholt hat (Webseiten können der
Erweiterung keine Nachrichten schicken). Jeder Schlüssel gilt einmal und 60 Sekunden. Wie Bitwarden (portKeyForTab
in overlay.background.ts).
*/

const LIFETIME_MS = 60_000;
const tokens = new Map<string, { tabId: number; expires: number }>();

export function issuePanelToken(tabId: number, now = Date.now()): string {
    for (const [token, entry] of tokens) if (entry.expires < now) tokens.delete(token);
    const bytes = crypto.getRandomValues(new Uint8Array(16));
    const token = Array.from(bytes, b => b.toString(16).padStart(2, "0")).join("");
    tokens.set(token, { tabId, expires: now + LIFETIME_MS });
    return token;
}

// Gültig für diesen Tab? Verbraucht den Schlüssel in jedem Fall
export function takePanelToken(token: string, tabId: number, now = Date.now()): boolean {
    if (!token) return false;
    const entry = tokens.get(token);
    tokens.delete(token);
    return !!entry && entry.tabId === tabId && entry.expires >= now;
}
