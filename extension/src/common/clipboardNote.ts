// Hinweis im Tooltip der Kopieren-Knöpfe für Passwörter, geschützte Werte und Einmalcodes: wann die Zwischenablage
// geleert wird (Einstellung ferryClearClipboardSeconds); leer, wenn nicht geleert wird
import { configManager } from "./ConfigManager";
import { $STR } from "./DollarPolyfills";

const NOTE_KEYS: Record<number, string> = {
    30: "ferry_clipboard_note_30s",
    60: "ferry_clipboard_note_1m",
    120: "ferry_clipboard_note_2m",
    300: "ferry_clipboard_note_5m"
};

export function clipboardClearNote(): string {
    const key = NOTE_KEYS[Number(configManager.current?.ferryClearClipboardSeconds) || 0];
    return key ? $STR(key) : "";
}
