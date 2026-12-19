/*
writableDatabases.ts: Geöffnete Datenbanken, in denen gespeichert werden kann. Schreibgeschützte (z. B. nur lesend
geteilte) sind kein Ziel für neue Passkeys, Zwei-Faktor-Schlüssel und Texte aus dem Kontextmenü.
*/

interface DatabaseState {
    fileName: string;
    readOnly?: boolean;
}

export function writableDatabases<T extends DatabaseState>(databases: T[]): T[] {
    return (databases ?? []).filter(db => !db.readOnly);
}

// Filter für Einträge: nicht aus einer schreibgeschützten Datenbank (unbekannte bleiben, das Plugin prüft selbst)
export function inWritableDatabase(databases: DatabaseState[]): (entry: { dbFileName: string }) => boolean {
    const readOnly = new Set((databases ?? []).filter(db => db.readOnly).map(db => db.fileName));
    return entry => !readOnly.has(entry.dbFileName);
}
