import { FilledField } from "./FilledField";
import { Entry } from "../common/model/Entry";
import { MatchedField } from "./MatchedField";

export class MatchResult {
    entries: Entry[][];
    submitTargets: HTMLElement[];
    usernameIndexArray: number[];
    passwordFieldsArray: MatchedField[][];
    otherFieldsArray: MatchedField[][];
    // Formular nur wegen eines Eintragsfelds beachtet (kein Passwortfeld, #47): nur Felder mit passender ID/Name füllen
    locatorOnlyForms?: boolean[];
    // Formular ohne Passwortfeld, dessen einziges Textfeld wie ein Login aussieht (type="email", "user" …), aber kein
    // Merkmal trägt (autocomplete, verstecktes Passwortfeld, Eintragsfeld): Symbol und Liste ja, nicht von selbst füllen
    manualOnlyForms?: boolean[];
    currentPage: number;
    allMatchingLogins: any[];
    formRelevanceScores: number[];
    UUID: string;
    // Benutzername der Vorseite passt zu keinem Eintrag: nicht von selbst ausfüllen
    previousUsernameUnknown?: boolean;
    mustAutoFillForm: boolean;
    cannotAutoFillForm: boolean;
    mustAutoSubmitForm: boolean;
    cannotAutoSubmitForm: boolean;
    dbFileName: string;
    doc: Document;
    forms: HTMLFormElement[];
    formReadyForSubmit: boolean;
    autofillOnSuccess: boolean;
    autosubmitOnSuccess: boolean;
    notifyUserOnSuccess: boolean;
    wrappers: any[];
    requestCount: number;
    responseCount: number;
    requestIds: any[];
    mostRelevantFormIndex?: number;
    lastFilledOther: FilledField[];
    lastFilledPasswords: FilledField[];
}
