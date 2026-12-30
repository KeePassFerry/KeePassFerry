import type { SubmittedData } from "../common/SubmittedData";

export class PersistentDataItem {
    itemType: "submittedData";
    submittedData?: SubmittedData;
    creationDate: Date;
    // Kein Hinweis "Speichern?" in der Seite, das Popup öffnet sich gleich (NetworkAuth.ts)
    noticeDismissed?: boolean;
    // Hinweis wurde an die Seite geschickt
    noticeShown?: boolean;
    // Noch nicht mit den Einträgen verglichen: kein Hinweis, kein hervorgehobenes Symbol, kein Angebot im Popup
    unchecked?: boolean;
    // Verbindung der Seite, die das Formular abgeschickt hat
    port?: chrome.runtime.Port;
}
