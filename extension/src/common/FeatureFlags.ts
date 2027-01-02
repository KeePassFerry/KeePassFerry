// Kleinste Plugin-Version, mit der diese Erweiterung vollständig zusammenarbeitet. Bei Änderungen am Plugin, die die
// Erweiterung voraussetzt, hier erhöhen: ältere Plugins bekommen dann den Hinweis "bitte aktualisieren".
export const MIN_PLUGIN_VERSION = "1.0.7";

// Version aus der Fähigkeitsliste des Plugins ("KEEPASSFERRY_VERSION_1.2.3"); null bei Plugins vor 1.0.4
export function pluginVersionFrom(features: string[]): string {
    const flag = (features ?? []).find(f => f.startsWith("KEEPASSFERRY_VERSION_"));
    return flag ? flag.substring("KEEPASSFERRY_VERSION_".length) : null;
}

// Ab dieser Plugin-Version blockiert "Jetzt aktualisieren" den Kanal nicht mehr (Update läuft in KeePass);
// ältere Plugins bekommen stattdessen die Release-Seite zum Herunterladen des Setups
export const BROWSER_UPDATE_PLUGIN_VERSION = "1.0.8";

// Plugin lädt beim Update genau die genannte Version (StartPluginUpdate mit Version, ab 1.0.53); ältere suchen selbst in
// version.txt bzw. version-prerelease.txt
export const UPDATE_TO_VERSION_FEATURE = "KEEPASSFERRY_UPDATE_TO_VERSION";

// In KeePass ist die Erweiterung "KeePassFerry Prerelease" gewählt (KeePass-Optionen, Reiter "Updates")
export const PRERELEASE_CHANNEL_FEATURE = "KEEPASSFERRY_CHANNEL_PRERELEASE";

// true, wenn in KeePass die andere Erweiterung gewählt ist (normale bzw. Prerelease): dann übernimmt die andere, diese verbindet sich nicht
export function isOtherChannel(features: string[]): boolean {
    // Ohne Build-Schalter (Kanal-Code direkt in Node, z. B. Plugin-Tests): normale Erweiterung
    const prerelease = typeof __PRERELEASE__ !== "undefined" && __PRERELEASE__;
    return (features ?? []).includes(PRERELEASE_CHANNEL_FEATURE) !== prerelease;
}

// Smart App Control (Windows 11) ist eingeschaltet: Zusatz im Update-Hinweis
export const SMART_APP_CONTROL_FEATURE = "KEEPASSFERRY_SMART_APP_CONTROL";

// Plugin kann den Schutz eigener Felder umschalten
export const FIELD_PROTECTION_FEATURE = "KEEPASSFERRY_FIELD_PROTECTION";

// Plugin kann einen Eintrag in den Papierkorb verschieben
export const ENTRY_RECYCLE_FEATURE = "KEEPASSFERRY_ENTRY_RECYCLE";
// Passwortprüfung bei Have I Been Pwned und Tipps (GetHibpCheck/SetHibpCheck/GetFerryTips)
export const HIBP_CHECK_FEATURE = "KEEPASSFERRY_HIBP_CHECK";
// Liste geleakter Einträge für den Hinweis im Popup (GetHibpLeaks)
export const HIBP_LEAKS_FEATURE = "KEEPASSFERRY_HIBP_LEAKS";
// Einstellungen zu KeePass im KeePassFerry-Optionsdialog (OpenOptions), Vorwarnung von dort (GetExpiryWarnDays)
export const OPTIONS_DIALOG_FEATURE = "KEEPASSFERRY_OPTIONS_DIALOG";
// Profile des Passwortgenerators von KeePass, nur zum Lesen (GetGeneratorProfiles, GenerateFromProfile, OpenPasswordGenerator)
export const GENERATOR_PROFILES_FEATURE = "KEEPASSFERRY_GENERATOR_PROFILES";
export const DIAG_FOLDER_FEATURE = "KEEPASSFERRY_DIAG_FOLDER";
// Ablaufdatum der Einträge (expiryTime) und neues Ablaufdatum beim Speichern (newExpiryTime)
export const EXPIRY_FEATURE = "KEEPASSFERRY_EXPIRY";
// Neuer Passkey-Eintrag in einer gewählten Gruppe (PasskeyCreateInGroup)
export const PASSKEY_GROUP_FEATURE = "KEEPASSFERRY_PASSKEY_GROUP";
// Ab dieser Plugin-Version nehmen die Passkey-Aufrufe userVerified an; ältere lehnen einen zusätzlichen Wert ab
export const PASSKEY_USER_VERIFIED_PLUGIN_VERSION = "1.0.55";
// Plugin meldet, ob KeeLiveSync noch Datenbanken öffnet (GetUnlockStatus, Signal 14)
export const UNLOCK_STATUS_FEATURE = "KEEPASSFERRY_UNLOCK_STATUS";

// true, wenn das Plugin mindestens diese Version meldet
export function pluginVersionAtLeast(features: string[], min: string): boolean {
    const v = pluginVersionFrom(features);
    return !!v && versionAtLeast(v, min);
}

function versionAtLeast(v: string, min: string): boolean {
    const a = v.split(".").map(n => parseInt(n, 10) || 0);
    const b = min.split(".").map(n => parseInt(n, 10) || 0);
    for (let i = 0; i < Math.max(a.length, b.length); i++) {
        if ((a[i] ?? 0) !== (b[i] ?? 0)) return (a[i] ?? 0) > (b[i] ?? 0);
    }
    return true;
}

// true, wenn das Plugin älter als MIN_PLUGIN_VERSION ist (oder seine Version nicht meldet)
export function pluginIsOutdated(features: string[]): boolean {
    return !pluginVersionAtLeast(features, MIN_PLUGIN_VERSION);
}

// Plugin-Version, die zu dieser Erweiterung gehört: Download für neue Nutzer und Ziel von "Jetzt aktualisieren".
// Das Release v<Version> muss es auf GitHub geben. Nur erhöhen, wenn sich das Plugin im Release
// geändert hat (nicht bei Releases, die nur die Erweiterung betreffen): ältere Plugins bekommen dann den Hinweis
// "Neue Version für KeePass verfügbar" mit "Jetzt aktualisieren". Ohne Abfrage im Netz.
export const RECOMMENDED_PLUGIN_VERSION = "1.0.65";

// Name des Hinweises "Plugin älter als die Erweiterung" im Popup
export const PLUGIN_UPDATE_NOTICE = "keepassferry-plugin-update";

// true, wenn das Plugin älter als RECOMMENDED_PLUGIN_VERSION ist (oder seine Version nicht meldet)
export function pluginUpdateAvailable(features: string[]): boolean {
    return !pluginVersionAtLeast(features, RECOMMENDED_PLUGIN_VERSION);
}

// Plugin meldet, dass eine neuere Version schon installiert ist (z. B. in einem anderen Windows-Konto), und startet KeePass
// auf Wunsch neu (GetRestartPendingVersion, RestartKeePass, Signal 15)
export const RESTART_FEATURE = "KEEPASSFERRY_RESTART";

// Plugin zeigt die Version, die diese Erweiterung braucht, in der Update-Überprüfung von KeePass (ReportNeededPluginVersion)
export const NEEDED_VERSION_FEATURE = "KEEPASSFERRY_NEEDED_VERSION";

// Name des Hinweises "KeePass neu starten" im Popup
export const PLUGIN_RESTART_NOTICE = "keepassferry-plugin-restart";

// Älteste KeePass-Version, die RECOMMENDED_PLUGIN_VERSION lädt: die Version, gegen die das Plugin gebaut wird. Gleich halten
// mit KEEPASS_VERSION in .github/workflows/release.yml, MinKeePass in installer/KeePassFerry.iss und der README
export const MIN_KEEPASS_VERSION = "2.61.1";

// Name des Hinweises "Für das Update ist KeePass zu alt" im Popup
export const KEEPASS_TOO_OLD_NOTICE = "keepassferry-keepass-too-old";

// Hinweis zum Plugin. installed: schon installierte neuere Version, die erst nach einem Neustart von KeePass läuft;
// reicht sie dieser Erweiterung nicht, ist trotzdem ein Update nötig. keepass: das Update liefe mit diesem KeePass nicht
// (keePassVersion leer = unbekannt: Update anbieten, das Setup prüft selbst)
export function pluginNotice(features: string[], installed: string, keePassVersion = ""): "restart" | "update" | "keepass" | null {
    const enough = !!installed && pluginVersionAtLeast(["KEEPASSFERRY_VERSION_" + installed], RECOMMENDED_PLUGIN_VERSION);
    if (pluginUpdateAvailable(features) && !enough) {
        return keePassVersion && !versionAtLeast(keePassVersion, MIN_KEEPASS_VERSION) ? "keepass" : "update";
    }
    return installed ? "restart" : null;
}

// Parameter für StartPluginUpdate: die benötigte Version; Plugins bis 1.0.52 kennen den Parameter nicht und laden die
// neueste freigegebene Version
export function pluginUpdateParams(features: string[]): string[] {
    return (features ?? []).includes(UPDATE_TO_VERSION_FEATURE) ? [RECOMMENDED_PLUGIN_VERSION] : [];
}

export class FeatureFlags {
    public static readonly offered: string[] = [
        // Grundumfang des Protokolls
        "KEEPASSFERRY_BASE"
    ];

    public static readonly required: string[] = [
        // Grundumfang des Protokolls
        "KEEPASSFERRY_BASE"
    ];
}
