import type { EmbeddedPanel } from "../page/embeddedPanel";
import type { Field } from "./model/Field";
import { Action } from "./Action";
import type { Embedding } from "./Embedding";
import { FrameState } from "./FrameState";
import { FerryNotification } from "./FerryNotification";
import type { SubmittedData } from "./SubmittedData";
import type { FerryState } from "../store/FerryState";
import { Entry } from "./model/Entry";
import { Mutation } from "../store/Mutation";

// Do not use classes on this interface unless they are simple data
// objects that can be represented in JSON. This interface is used
// by the browser cross-process communication layer which we have
// no control over and thus we can only avoid bugs by ensuring that
// this rule is followed. In cases where a class with additional
// functionality is required, manually new up each object as and
// when required or use static methods instead.

export interface AddonMessage {
    frameState?: FrameState;
    isForegroundTab?: boolean;
    tabId?: number;
    frameId?: number;
    // Hinweis "Plugin veraltet": Update über das Plugin starten (Setup laden und ausführen)
    startPluginUpdate?: boolean;
    restartKeePass?: boolean;
    // Antwort darauf: "started", "busy", "uptodate", "failed" oder null
    keePassRestartResult?: string;
    // Antwort an das Popup: Ergebnis von "Jetzt aktualisieren" (Spinner im Knopf beenden)
    pluginUpdateResult?: string;
    addNotification?: FerryNotification;
    removeNotification?: string;
    // visible: mindestens ein Anmeldefeld ist zu sehen (nur für das Diagnoseprotokoll)
    findMatches?: { uri?: string; uuid?: string; DBfilename?: string; visible?: boolean };
    findMatchesResult?: Entry[];
    // Fremde Einbettung: des verbundenen Frames (Seite) bzw. des Frames mit den Treffern (Popup)
    embedding?: Embedding;
    // Seite → Hintergrund, erste Nachricht nach dem Verbinden: der Frame läuft in einer Sandbox
    sandboxed?: boolean;
    // RequestEntrySecrets/EntrySecrets (#56): Kennung der Anfrage und der Treffer mit Werten (null = nicht erlaubt/gefunden)
    // Popup: begonnenen neuen Eintrag fortsetzen (#54), "otp" = Zwei-Faktor-Auswahl, "selection" = Kontextmenü
    resumeCreate?: "otp" | "selection";
    secretsRequestId?: string;
    entrySecrets?: Entry;
    // Formulare ohne Passwortfeld: IDs und Namen der Felder, die Einträge dieser Seite ausfüllen (#47)
    fieldHints?: { uri: string };
    fieldHintsResult?: { ids: string[]; names: string[] };
    entries?: Entry[];
    action?: Action;
    // UpdateEntry aus dem Bearbeiten-Fenster, das danach selbst zur Liste zurückkehrt und seinen Zustand verwirft: der
    // Hintergrund schreibt den Bearbeiten-Zustand nicht zurück (sonst öffnete ihn der veraltete Stand erneut)
    editorResetsState?: boolean;
    selectedEntryIndex?: number;
    submittedData?: SubmittedData;
    loginEditor?: { uuid: string; DBfilename: string };
    // Stift im Feld-Panel: Eintrag im Popup bearbeiten
    editEntryInPopup?: { uuid: string; DBfilename: string };
    loginsFound?: boolean;
    initialState?: FerryState;
    // Domain des Frames (Public Suffix List nur im Hintergrund)
    pageDomain?: { host: string; domain: string };
    resetState?: FerryState;
    mutation?: Mutation;
    url?: string;
    copyToClipboard?: string;
    otpCode?: string;
    otpRemaining?: number;
    // Anfrage durch bewusste Nutzeraktion (z. B. Klick aufs Symbol): darf sofort entsperren
    userInitiated?: boolean;
    // Seite: Klick auf ein gesperrtes Feldsymbol -> entsperren
    requestUnlock?: boolean;
    ferryDiag?: { event: string; data?: Record<string, unknown> };
    otpPeriod?: number;
    // FillOtp ohne Code: derselbe Code wurde hier schon von selbst eingetragen, nur das Symbol am Feld zeigen
    otpIconOnly?: boolean;
    // FillOtp ohne Code: nicht eindeutig, welcher Eintrag; Symbol mit Anzahl, nach einem Klick (open) gleich die Liste.
    // texts und related bestimmen die Größe der Liste
    otpChoices?: { count: number; texts: string[]; related: number; open: boolean };
    // FillOtp: in der Liste ausgewählt, auch über einen vorhandenen Code eintragen
    otpPicked?: boolean;
    // FillPanelTarget: Eintrag (otpFor) in der Liste am Codefeld ausgewählt
    otpPick?: boolean;
    preferredUuid?: string;
    previousUsernameUnknown?: boolean;
    // Liste am Feld: neue Höhe (0 = ursprüngliche) bzw. Einmalcode dieses Eintrags statt fillValue eintragen
    panelHeight?: number;
    // ResizePanel: diese Höhe gilt ab jetzt als Höhe der Liste (Rückkehr aus der Aktionsansicht)
    panelListHeight?: boolean;
    // ShowMatchedLoginsPanel aus einem iframe: Größe der Liste und Lage des Felds
    embeddedPanel?: EmbeddedPanel;
    otpFor?: { uuid: string; dbFileName: string };
    fillHow?: string;
    otpIssuer?: string;
    // ShowSaveNotice: Passwort eines vorhandenen Eintrags geändert (Benutzername bzw. Titel des Eintrags)
    saveNoticeUpdateFor?: string;
    // Das Passwort dieses Eintrags stammt per Feldreferenz aus dem Eintrag mit diesem Titel (#62)
    saveNoticeUpdateFrom?: string;
    // Mit DetectForms: nach der neuen Suche genau diesen Eintrag ausfüllen (Adresse gerade hinzugefügt, #61)
    fillEntry?: { uuid: string; dbFileName: string };
    // ShowSaveNotice nach Weiterleitung auf eine andere Website: Website, auf der die Anmeldung abgeschickt wurde
    saveNoticeLoginSite?: string;
    // ShowExpiryNotice: abgelaufen oder bald ablaufend, fertige Überschrift und Zeile darunter
    expiryNotice?: { expired: boolean; title: string; text: string };
    // ShowSavedNotice: Titel des gespeicherten Eintrags
    savedEntryTitle?: string;
    // ShowSavedNotice nach "Speichern": die Zugangsdaten waren schon in KeePass
    alreadySaved?: boolean;
    // FilledLoginSubmitted: Benutzername der abgeschickten Anmeldung (fehlt bei reinen Passwortseiten)
    submittedUsername?: string;
    unlocked?: boolean;
    webauthn?: any;
    otpSetup?: {
        otpUri?: string;
        otpQrRects?: { x: number; y: number; w: number; h: number }[];
        otpQrImages?: string[];
        viewportWidth?: number;
        // Codefeld auf der Seite: auch nicht schwarz-weiße Bilder dekodieren, Bildschirmfoto erlaubt
        thorough?: boolean;
    };
    filledEntry?: { uuid: string; dbFileName: string };
    // Popup: welche Feldarten die Seite hat, und einzelnes Feld aus dem Popup füllen
    queryId?: number;
    fieldsAvailable?: PageFieldKinds;
    contextField?: ContextFieldResult;
    fillKind?: PageFieldKind;
    // FillField in einer fremd eingebetteten Seite: der Nutzer hat die Nachfrage im Popup bestätigt
    fillConfirmed?: boolean;
    fillValue?: string;
    // Eigene Felder des Eintrags (#64): welche davon die Seite sichtbar hat, und eines davon füllen
    queryTargets?: PageFieldTarget[];
    targetsFound?: boolean[];
    fillTarget?: PageFieldTarget;
    // Passwort-Generator per Rechtsklick in ein Eingabefeld geöffnet: "Einsetzen" anbieten bzw. ausführen
    canInsert?: boolean;
    insertGeneratedPassword?: string;
}

// Rechts angeklicktes Feld, das in einen Eintrag soll; problem: warum es sich dafür nicht eignet
export type ContextFieldProblem = "noTarget" | "noIdentifier" | "otp" | "masked";
export interface ContextFieldResult {
    field?: Field;
    problem?: ContextFieldProblem;
}

export type PageFieldKind = "username" | "password" | "otp";
export type PageFieldKinds = Record<PageFieldKind, boolean>;
// Feld der Seite, dem ein eigenes Feld des Eintrags zugeordnet ist (HTML id bzw. name)
export interface PageFieldTarget {
    id?: string;
    name?: string;
}
