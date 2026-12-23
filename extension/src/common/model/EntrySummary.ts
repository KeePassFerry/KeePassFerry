import { Entry } from "./Entry";
import { Icon } from "./Icon";
import { utils } from "../utils";
import { EntrySummaryDto } from "./PluginDTOs";

// Platzhalter für einen leeren Benutzernamen
export const NO_USERNAME = "<no username>";

export class EntrySummary {
    icon: Icon;
    usernameValue: string;
    usernameName: string;
    path: string;
    title: string;
    uRLs: string[];
    url: string;
    uuid: string;
    dbFileName: string;
    relevanceScore: number;
    fullDetails?: Entry; //TODO:5: remove circular reference by maintaining independent Entry lookup by uuid?
    isPreferredMatch?: boolean;
    hasNotes: boolean;
    attachmentCount: number;
    hasPasskey: boolean;
    hasOtp: boolean;
    passwordLeaked: boolean;
    passwordLeakCount: number;
    passwordLeakExcluded: boolean;
    // Ablaufdatum in KeePass (ISO UTC) oder null
    expiryTime: string;
    // Nur über eine zugehörige Domain gefunden (siehe Entry.relatedDomain)
    relatedDomain?: string;

    constructor(e: Partial<EntrySummary>) {
        this.icon = e.icon || { version: 1, iconImageData: "" };
        this.usernameValue = e.usernameValue || NO_USERNAME;
        this.usernameName = e.usernameName || NO_USERNAME;
        this.path = e.path || "UNKNOWN PATH";
        this.title = e.title || "";
        this.uRLs = e.uRLs || [];
        this.url = e?.url || "";
        this.uuid = e.uuid || utils.newGUID();
        this.dbFileName = e.dbFileName || "";
        this.relevanceScore = e.relevanceScore;
        this.fullDetails = e.fullDetails;
        this.isPreferredMatch = e.isPreferredMatch;
        this.hasNotes = !!e.hasNotes;
        this.attachmentCount = e.attachmentCount || 0;
        this.hasPasskey = !!e.hasPasskey;
        this.hasOtp = !!e.hasOtp;
        this.passwordLeaked = !!e.passwordLeaked;
        this.passwordLeakCount = e.passwordLeakCount ?? 0;
        this.passwordLeakExcluded = !!e.passwordLeakExcluded;
        this.expiryTime = e.expiryTime ?? null;
        this.relatedDomain = e.relatedDomain;
    }

    public static fromEntry(entry: Entry) {
        return new EntrySummary({
            icon: entry.icon,
            usernameValue: Entry.getUsernameField(entry)?.value,
            usernameName: Entry.getUsernameField(entry)?.name,
            title: entry.title,
            // Gruppe auch ohne geladene Details anzeigen (Treffer ohne Passwort, #56)
            path: entry.parentGroup?.path,
            uRLs: entry.URLs,
            url: entry?.URLs[0],
            uuid: entry.uuid,
            dbFileName: entry.database.fileName,
            // Ohne Passwort (Treffer für Seiten, #56): Details erst beim Aufklappen aus KeePass holen
            fullDetails: entry.secretsOmitted ? undefined : entry,
            isPreferredMatch: entry.isPreferredMatch,
            hasNotes: entry.hasNotes,
            attachmentCount: entry.attachmentCount,
            hasPasskey: entry.hasPasskey,
            hasOtp: entry.hasOtp,
            passwordLeaked: entry.passwordLeaked,
            passwordLeakCount: entry.passwordLeakCount,
            passwordLeakExcluded: entry.passwordLeakExcluded,
            expiryTime: entry.expiryTime,
            relatedDomain: entry.relatedDomain
        });
    }

    public static fromPluginEntrySummaryDTO(
        entrySummaryDto: EntrySummaryDto,
        path: string,
        dbFileName: string
    ) {
        return new EntrySummary({
            icon: { version: 1, iconImageData: entrySummaryDto.iconImageData },
            usernameValue: entrySummaryDto.usernameValue,
            usernameName: entrySummaryDto.usernameName,
            path,
            title: entrySummaryDto.title,
            uRLs: entrySummaryDto.uRLs,
            url: entrySummaryDto?.uRLs?.[0],
            uuid: entrySummaryDto.uniqueID,
            dbFileName,
            hasNotes: entrySummaryDto.hasNotes,
            attachmentCount: entrySummaryDto.attachmentCount,
            hasPasskey: entrySummaryDto.hasPasskey,
            hasOtp: entrySummaryDto.hasOtp,
            passwordLeaked: entrySummaryDto.passwordLeaked,
            passwordLeakCount: entrySummaryDto.passwordLeakCount,
            passwordLeakExcluded: entrySummaryDto.passwordLeakExcluded,
            expiryTime: entrySummaryDto.expiryTime
        });
    }
}
