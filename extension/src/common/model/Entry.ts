import { Icon } from "./Icon";
import { Database } from "./Database";
import { utils } from "../utils";
import { Field } from "./Field";
import { EntryDto, FormFieldTypeDTO } from "./PluginDTOs";
import { DatabaseSummary } from "./DatabaseSummary";
import { GroupSummary } from "./GroupSummary";

// Although we use uuids for Fields and possibly Locators, we don't allow them to exist outside of their parent entry.

export class Entry {
    // array of URL strings (normally just one is needed
    // but a given entry can be associated with more than one site
    // or with multiple pages on that site)
    readonly URLs: string[];

    // How accurate is the best URL match for this entry (only set if entry
    // was supplied in response to certain search requests). Higher = closer match
    readonly matchAccuracy: number;

    // The realm of a HTTP authentication request
    readonly httpRealm: string;

    // The index of the otherField which we will treat as the username in KeePass
    // readonly usernameIndex: number;

    readonly fields: Field[];

    // The KeePass entry's uniqueID (if known)
    readonly uuid: string;

    // The title of the KeePass entry (auto-generated from the page title by default,
    // or the page URL's hostname if no title is set)
    readonly title: string;

    readonly icon: Icon;

    readonly parentGroup: GroupSummary;

    readonly alwaysAutoFill: boolean;
    readonly alwaysAutoSubmit: boolean;
    readonly neverAutoFill: boolean;
    readonly neverAutoSubmit: boolean;

    readonly database: DatabaseSummary;

    // Notizen, Anhänge, Passkey bzw. OTP am Eintrag (Hinweis in der Liste; Inhalt über GetEntryExtras)
    readonly hasNotes: boolean;
    readonly attachmentCount: number;
    readonly hasPasskey: boolean;
    readonly hasOtp: boolean;
    // Passwort laut "HIBP Offline Check" in KeePass geleakt (Anzahl, falls bekannt)
    readonly passwordLeaked: boolean;
    readonly passwordLeakCount: number;
    readonly passwordLeakExcluded: boolean;
    // Ablaufdatum in KeePass ("Gültig bis", ISO UTC; null = kein Ablauf) und geschätzter Zeitraum, mit dem es gesetzt wurde
    readonly expiryTime: string;
    readonly expiryIntervalDays: number;
    // Nur beim Speichern: neues Ablaufdatum aus dem Bearbeiten-Fenster (siehe expiry.ts newExpiryTime)
    newExpiryTime?: string;

    // How relevant this entry is to the current form in
    // the browser - transient (not stored in KeePass)
    //TODO:5 put all match data into a new object?
    relevanceScore: number;
    lowFieldMatchRatio: any;
    formIndex: number;
    entryIndex: number;
    isPreferredMatch?: boolean;
    // Nur über eine zugehörige Domain gefunden (z. B. Eintrag für outlook.com auf login.live.com): diese Domain
    relatedDomain?: string;
    // Passwort bzw. geschützte Werte nicht enthalten (Suche für Seiten, #56): vor dem Ausfüllen oder Anzeigen holen
    readonly secretsOmitted: boolean;
    // Benutzername bzw. Passwort sind eine Feldreferenz: Titel des Eintrags, aus dem sie stammen (#62)
    readonly userNameFrom: string;
    readonly passwordFrom: string;
    // Passwort wird beim Ausfüllen berechnet (Platzhalter wie {TIMEOTP}): kein "Aktualisieren" anbieten (#66)
    readonly passwordComputed: boolean;

    constructor(e: Partial<Entry>) {
        this.alwaysAutoFill = e.alwaysAutoFill || false;
        this.alwaysAutoSubmit = e.alwaysAutoSubmit || false;
        this.neverAutoFill = e.neverAutoFill || false;
        this.neverAutoSubmit = e.neverAutoSubmit || false;
        this.URLs = e.URLs || [];
        this.fields = e.fields || [];
        this.httpRealm = e.httpRealm || "";
        this.parentGroup = e.parentGroup || null;
        this.uuid = e.uuid || utils.newGUID();
        this.title = e.title || "";
        this.matchAccuracy = e.matchAccuracy || 0;
        this.icon = e.icon || { version: 1, iconImageData: "" };
        this.database = e.database || new Database({});
        this.hasNotes = !!e.hasNotes;
        this.attachmentCount = e.attachmentCount || 0;
        this.hasPasskey = !!e.hasPasskey;
        this.hasOtp = !!e.hasOtp;
        this.passwordLeaked = !!e.passwordLeaked;
        this.passwordLeakCount = e.passwordLeakCount ?? 0;
        this.passwordLeakExcluded = !!e.passwordLeakExcluded;
        this.expiryTime = e.expiryTime ?? null;
        this.expiryIntervalDays = e.expiryIntervalDays ?? 0;
        this.newExpiryTime = e.newExpiryTime;
        this.relevanceScore = e.relevanceScore;
        this.lowFieldMatchRatio = e.lowFieldMatchRatio;
        this.formIndex = e.formIndex;
        this.entryIndex = e.entryIndex;
        this.isPreferredMatch = e.isPreferredMatch;
        this.relatedDomain = e.relatedDomain;
        this.secretsOmitted = !!e.secretsOmitted || this.fields.some(f => f.valueOmitted);
        this.userNameFrom = e.userNameFrom ?? null;
        this.passwordFrom = e.passwordFrom ?? null;
        this.passwordComputed = !!e.passwordComputed;
    }

    // Zum Bearbeiten und Speichern: berechnete Felder mit ihrem gespeicherten Wert (Platzhalter), damit beim Speichern
    // nicht der einmal berechnete Wert im Eintrag landet (#66)
    public static withStoredValues(entry: Entry): Entry {
        if (!entry) return entry;
        const fields = (entry.fields ?? []).map(f =>
            f.storedValue !== undefined ? new Field({ ...f, value: f.storedValue, resetValue: f.storedValue, storedValue: undefined }) : f
        );
        return new Entry({ ...entry, fields });
    }

    public static getUsernameField(entry: Entry) {
        return entry.fields.find(f => f.type === "text");
    }
    public static getPasswordField(entry: Entry) {
        return entry.fields.find(f => f.type === "password");
    }

    public static fromPluginEntryDTO(entryDto: EntryDto, db: DatabaseSummary) {
        const sortedFields: Field[] = [];
        let maximumPage = 1;
        const usernameIndex = entryDto.formFieldList.findIndex(
            f => f.type === FormFieldTypeDTO.username
        );

        const unsortedFields = entryDto.formFieldList.map(f => {
            if (f.page > maximumPage) maximumPage = f.page;

            return Field.fromPluginFieldDTO(f);
        });
        const firstPasswordIndex = unsortedFields.findIndex(f => f.type === "password");

        if (usernameIndex > -1) {
            sortedFields.push(unsortedFields[usernameIndex]);
        }
        if (firstPasswordIndex > -1) {
            sortedFields.push(unsortedFields[firstPasswordIndex]);
        }
        unsortedFields.forEach((f, i) => {
            if (i !== usernameIndex && i !== firstPasswordIndex) {
                sortedFields.push(f);
            }
        });

        const entry = new Entry({
            URLs: entryDto.uRLs,
            neverAutoFill: entryDto.neverAutoFill,
            alwaysAutoFill: entryDto.alwaysAutoFill,
            neverAutoSubmit: entryDto.neverAutoSubmit,
            alwaysAutoSubmit: entryDto.alwaysAutoSubmit,
            icon: { version: 1, iconImageData: entryDto.iconImageData },
            parentGroup: GroupSummary.fromPluginGroupSummaryDTO(entryDto.parent),
            database: db,
            matchAccuracy: entryDto.matchAccuracy,
            httpRealm: entryDto.hTTPRealm,
            uuid: entryDto.uniqueID,
            title: entryDto.title,
            fields: sortedFields,
            hasNotes: entryDto.hasNotes,
            attachmentCount: entryDto.attachmentCount,
            hasPasskey: entryDto.hasPasskey,
            hasOtp: entryDto.hasOtp,
            passwordLeaked: entryDto.passwordLeaked,
            passwordLeakCount: entryDto.passwordLeakCount,
            passwordLeakExcluded: entryDto.passwordLeakExcluded,
            expiryTime: entryDto.expiryTime,
            expiryIntervalDays: entryDto.expiryIntervalDays,
            userNameFrom: entryDto.userNameFrom,
            passwordFrom: entryDto.passwordFrom,
            passwordComputed: entryDto.passwordComputed
        });

        return entry;
    }

    public static toPluginEntryDTO(entry: Entry) {
        const entryDto = new EntryDto();
        entryDto.alwaysAutoFill = entry.alwaysAutoFill;
        entryDto.alwaysAutoSubmit = entry.alwaysAutoSubmit;
        entryDto.formFieldList = entry.fields.map((f, i) => Field.toPluginFieldDTO(f, i === 0));
        entryDto.hTTPRealm = entry.httpRealm;
        entryDto.iconImageData = entry.icon.iconImageData;
        entryDto.neverAutoFill = entry.neverAutoFill;
        entryDto.neverAutoSubmit = entry.neverAutoSubmit;
        entryDto.title = entry.title;
        entryDto.uRLs = entry.URLs;
        if (entry.newExpiryTime) entryDto.newExpiryTime = entry.newExpiryTime;
        return entryDto;
    }
}
