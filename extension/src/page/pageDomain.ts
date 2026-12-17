import { registerDomainLookup } from "../common/utils";
import { FerryLog } from "../common/Logger";

// Domain dieses Frames, berechnet vom Hintergrund (Public Suffix List) und beim Verbinden mitgeschickt.
// Die Seite schlägt Domains nur für ihren eigenen Host nach (Website-Einstellungen)
const known = new Map<string, string>();

export function setPageDomain(host: string, domain: string) {
    if (typeof host === "string") known.set(host, domain ?? null);
}

registerDomainLookup({
    getDomain: hostname => {
        if (known.has(hostname)) return known.get(hostname);
        FerryLog.warn("Domain for " + hostname + " not known in this frame");
        return null;
    },
    getPublicSuffix: () => null
});
