/*
passkeyPolicy.ts: Darf diese Seite Passkeys anlegen bzw. nutzen? Der Browser erlaubt es eingebetteten fremden Seiten nur mit
Freigabe der äußeren Seite (Permissions-Policy publickey-credentials-create/-get, WebAuthn § 5.9 und 5.10). Prüfung wie bei
KeePassXC (passkeys-inject.js, isAllowedByPolicy): Auskunft des Browsers, ohne sie nur bei gleichem Ursprung.
*/

interface FeaturePolicy {
    features(): string[];
    allowsFeature(feature: string): boolean;
}

export function passkeysAllowedInFrame(kind: "create" | "get", win: Window): boolean {
    const feature = "publickey-credentials-" + kind;
    const policy = (win.document as Document & { featurePolicy?: FeaturePolicy }).featurePolicy;
    if (policy?.features().includes(feature)) return policy.allowsFeature(feature);
    return sameOriginWithAncestors(win);
}

// Alle äußeren Seiten bis zur obersten haben denselben Ursprung; bei einer fremden wirft schon der Zugriff
function sameOriginWithAncestors(win: Window): boolean {
    try {
        for (let w = win; w !== w.parent; w = w.parent) {
            if (w.parent.location.origin !== win.location.origin) return false;
        }
        return true;
    } catch (e) {
        return false;
    }
}
