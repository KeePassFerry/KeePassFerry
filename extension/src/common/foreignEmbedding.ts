import type { Embedding } from "./Embedding";
import { FerryURL } from "./FerryURL";
import { sameSite } from "./relatedDomains";

/*
foreignEmbedding.ts: Anmeldung einer Website, die in einer anderen Website eingebettet ist (iframe, z. B. bank.de in
boese.de). Dort wird nichts von selbst ausgefüllt, und über der Liste steht immer ein Hinweis. Gleiche und zugehörige Domains (relatedDomains.ts, z. B. apple.com in icloud.com) zählen
nicht als fremd.
Vorbild: Bitwarden füllt in solchen iframes beim Laden nichts aus und fragt beim Ausfüllen nach (autofillIframeWarning);
KeePassXC-Browser blendet sie ohne Freigabe der Seite aus. Bereiche in einer Sandbox (undurchsichtiger Ursprung, self.origin
"null") behandeln beide unabhängig von der Adresse als nicht vertrauenswürdig.
*/
export function siteName(url: string): string {
    if (!url) return "";
    return (FerryURL.fromString(url)?.domainOrIPAddress || "").toLowerCase();
}

// null, wenn der Frame zur selben Website gehört oder keine eigene Webadresse hat
export function foreignEmbedding(frameUrl: string, topUrl: string): Embedding {
    if (!/^https?:/i.test(frameUrl ?? "")) return null;
    const site = siteName(frameUrl);
    const top = siteName(topUrl) || "?";
    return !site || sameSite(site, top) ? null : { site, top };
}

// Bereich in einer Sandbox, auch unter der Adresse der Website selbst
export function sandboxedEmbedding(frameUrl: string, topUrl: string): Embedding {
    const top = siteName(topUrl) || "?";
    return { site: siteName(frameUrl) || top, top, sandboxed: true };
}
