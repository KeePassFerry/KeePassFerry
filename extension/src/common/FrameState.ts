import { Entry } from "./model/Entry";
import type { Embedding } from "./Embedding";

export class FrameState {
    entries: Entry[] = [];
    // Alle zur Adresse passenden Einträge, auch ohne erkanntes Anmeldeformular (Kontextmenü "Einfügen")
    urlEntries: Entry[] = [];
    // Mehrere Einträge mit Einmalcode, zuletzt für das Codefeld dieses Frames angeboten (otpChoice.ts)
    otpEntries: Entry[] = [];
    url: string;
    // Anmeldung einer anderen Website in dieser Seite (null = nicht fremd eingebettet)
    embedding: Embedding = null;
}
