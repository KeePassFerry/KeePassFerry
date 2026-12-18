/*
hostProblem.ts: Warum der Browser KeePassFerryHost.exe nicht starten konnte, aus der Fehlermeldung von Chromium bzw. Firefox
- "forbidden": Host eingerichtet, aber nicht für die ID dieser Erweiterung (entpackt geladen, in KeePass nicht zugelassen)
- "missing": Host nicht eingerichtet (Plugin fehlt oder KeePass lief damit noch nie)
*/
export type HostProblem = "forbidden" | "missing";

export function hostProblem(hostError: string): HostProblem {
    if (!hostError) return null;
    if (/native messaging host is forbidden/i.test(hostError)) return "forbidden";
    if (/not found|nicht gefunden|Specified native messaging host|No such native application/i.test(hostError)) return "missing";
    return null;
}

// Plugin fehlt: Popup und Auswahl-Fenster bieten "Plugin installieren" an (öffnet die Willkommensseite)
export function pluginMissing(hostError: string, otherChannel = false): boolean {
    return !otherChannel && hostProblem(hostError) === "missing";
}

// Schlüssel für Überschrift und Hinweis, wenn keine Verbindung zu KeePass besteht
export function offlineTexts(hostError: string, otherChannel = false): [string, string] {
    if (otherChannel) {
        return __PRERELEASE__
            ? ["ferry_status_other_channel_stable", "ferry_status_other_channel_stable_hint"]
            : ["ferry_status_other_channel_prerelease", "ferry_status_other_channel_prerelease_hint"];
    }
    switch (hostProblem(hostError)) {
        case "forbidden":
            return ["ferry_status_not_allowed", "ferry_status_not_allowed_hint"];
        case "missing":
            return ["ferry_status_no_host", "ferry_status_no_host_hint"];
        default:
            return ["ferry_status_not_running", "ferry_status_not_running_hint"];
    }
}
