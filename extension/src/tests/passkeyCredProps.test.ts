// @vitest-environment jsdom
import { beforeEach, describe, expect, it, vi } from "vitest";

const CHANNEL = "keepassferry-webauthn-credprops";
const native = vi.fn();
const bytes = new Uint8Array([1, 2, 3]);

// Antwort des Inhaltsskripts auf jede Passkey-Anfrage
function bridge(ev: MessageEvent) {
    const d = ev.data;
    if (d?.channel !== CHANNEL || d.dir !== "toBridge") return;
    if (d.type === "ping") window.postMessage({ channel: CHANNEL, dir: "toPage", type: "ready" }, "*");
    if (d.type !== "request") return;
    const credential = {
        credentialId: "AQID",
        clientDataJSON: "AQID",
        attestationObject: "AQID",
        authenticatorData: "AQID",
        publicKey: "AQID",
        signature: "AQID",
        userHandle: "AQID"
    };
    window.postMessage({ channel: CHANNEL, dir: "toPage", id: d.id, result: "ok", credential }, "*");
}

beforeEach(async () => {
    native.mockReset();
    const w = window as any;
    delete w["__" + CHANNEL];
    w.PublicKeyCredential = class {};
    w.AuthenticatorAssertionResponse = class {};
    w.AuthenticatorAttestationResponse = class {};
    Object.defineProperty(navigator, "credentials", { value: { create: native, get: native }, configurable: true });
    // jsdom nennt bei postMessage keine Quelle
    w.postMessage = (data: any) => setTimeout(() => window.dispatchEvent(new MessageEvent("message", { data, source: window })), 0);
    window.removeEventListener("message", bridge);
    window.addEventListener("message", bridge);
    vi.resetModules();
    vi.doMock("../common/webauthnChannel", () => ({ WEBAUTHN_CHANNEL: CHANNEL }));
    await import("../webauthn/webauthnMain");
});

const create = (extensions?: AuthenticationExtensionsClientInputs) =>
    navigator.credentials.create({
        publicKey: {
            challenge: bytes,
            rp: { id: "example.org", name: "Example" },
            user: { id: bytes, name: "max", displayName: "Max" },
            pubKeyCredParams: [{ type: "public-key", alg: -7 }],
            extensions
        }
    }) as Promise<any>;

// Beide Wege, auf denen eine Seite die Erweiterungsergebnisse liest
const results = (cred: any) => [cred.getClientExtensionResults(), cred.toJSON().clientExtensionResults];

describe("credProps in der Antwort an die Seite (#82)", () => {
    it("fehlt beim Anmelden", async () => {
        const cred = await navigator.credentials.get({ publicKey: { challenge: bytes, rpId: "example.org" } });
        expect(results(cred)).toEqual([{}, {}]);
    });

    it("kommt beim Erstellen, wenn die Seite es anfordert", async () => {
        const expected = { credProps: { rk: true } };
        expect(results(await create({ credProps: true }))).toEqual([expected, expected]);
    });

    it.each([[undefined], [{}], [{ credProps: false }]])("fehlt beim Erstellen ohne Anforderung (%j)", async extensions => {
        expect(results(await create(extensions))).toEqual([{}, {}]);
    });
});
