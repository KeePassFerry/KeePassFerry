import { describe, expect, it } from "vitest";
import { passkeysAllowedInFrame } from "../page/passkeyPolicy";

// Passkeys in eingebetteten Seiten nur mit Freigabe (Permissions-Policy), wie im Browser selbst
describe("passkeysAllowedInFrame", () => {
    const frame = (origins: (string | null)[], policy?: { known?: string[]; allowed?: string[] }) => {
        // origins: von außen nach innen; null = fremder Ursprung, Zugriff wirft
        const wins: any[] = origins.map(() => ({}));
        wins.forEach((w, i) => {
            w.parent = wins[Math.max(0, i - 1)];
            w.top = wins[0];
            const origin = origins[i];
            Object.defineProperty(w, "location", {
                get: () => {
                    if (origin === null) throw new Error("SecurityError");
                    return { origin };
                }
            });
            w.document = policy
                ? { featurePolicy: { features: () => policy.known ?? [], allowsFeature: (f: string) => (policy.allowed ?? []).includes(f) } }
                : {};
        });
        return wins.at(-1) as Window;
    };
    const both = ["publickey-credentials-get", "publickey-credentials-create"];
    const shop = "https://shop.example";

    it("oberste Seite immer, auch ohne Auskunft des Browsers", () => {
        expect(passkeysAllowedInFrame("create", frame([shop]))).toBe(true);
        expect(passkeysAllowedInFrame("get", frame([shop]))).toBe(true);
    });
    it("eingebettet: Freigabe des Browsers entscheidet, je Art", () => {
        const f = frame([null, shop], { known: both, allowed: ["publickey-credentials-get"] });
        expect(passkeysAllowedInFrame("get", f)).toBe(true);
        expect(passkeysAllowedInFrame("create", f)).toBe(false);
    });
    it("Seite verbietet Passkeys für sich selbst", () => {
        expect(passkeysAllowedInFrame("get", frame([shop], { known: both }))).toBe(false);
    });
    it("ohne Auskunft des Browsers nur, wenn alle äußeren Seiten denselben Ursprung haben", () => {
        expect(passkeysAllowedInFrame("get", frame([shop, shop]))).toBe(true);
        expect(passkeysAllowedInFrame("get", frame([null, shop]))).toBe(false);
        expect(passkeysAllowedInFrame("get", frame([shop, null, shop]))).toBe(false);
        expect(passkeysAllowedInFrame("create", frame([null, shop], { known: ["camera"] }))).toBe(false);
    });
});
