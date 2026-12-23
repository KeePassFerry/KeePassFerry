export interface PasskeyCandidate {
    key: string;
    username: string;
    hasPasskey: boolean;
}

// Vorauswahl beim Anlegen eines Passkeys: der beste Treffer. Hat er schon einen Passkey, der Eintrag desselben Kontos
// ohne Passkey, sonst ein neuer Eintrag; ersetzt wird nur nach ausdrücklicher Auswahl
export function preselectedEntry(candidates: PasskeyCandidate[], userName: string, newEntryKey: string): string {
    const best = candidates[0];
    if (!best) return newEntryKey;
    if (!best.hasPasskey) return best.key;
    const wanted = (userName ?? "").trim().toLowerCase();
    if (!wanted) return newEntryKey;
    return candidates.find(c => !c.hasPasskey && (c.username ?? "").trim().toLowerCase() === wanted)?.key ?? newEntryKey;
}
