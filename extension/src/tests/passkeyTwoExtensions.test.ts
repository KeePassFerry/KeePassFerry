// @vitest-environment jsdom
import { beforeEach, describe, expect, it, vi } from "vitest";

// Normale und Prerelease-Erweiterung im selben Browser: Die pausierte reicht die Passkey-Anfrage an die verbundene weiter
const RELEASE = "keepassferry-webauthn-release";
const PRERELEASE = "keepassferry-webauthn-prerelease";
// Kanal der Versionen bis 1.0.51, gleich für beide Erweiterungen
const UNTIL_1_0_51 = "keepassferry-webauthn";

const native = vi.fn();
let log: string[];

beforeEach(() => {
    log = [];
    native.mockReset().mockImplementation(async () => {
        log.push("browser");
        return null;
    });
    const w = window as any;
    delete w["__" + RELEASE];
    delete w["__" + PRERELEASE];
    w.PublicKeyCredential = class {};
    w.AuthenticatorAssertionResponse = class {};
    Object.defineProperty(navigator, "credentials", { value: { create: native, get: native }, configurable: true });
    // jsdom nennt bei postMessage keine Quelle
    w.postMessage = (data: any) => setTimeout(() => window.dispatchEvent(new MessageEvent("message", { data, source: window })), 0);
});

async function install(channel: string) {
    vi.resetModules();
    vi.doMock("../common/webauthnChannel", () => ({ WEBAUTHN_CHANNEL: channel }));
    await import("../webauthn/webauthnMain");
}

// Inhaltsskript einer Erweiterung, antwortet nach der angegebenen Zeit
function bridge(channel: string, result: string, delay = 0) {
    window.addEventListener("message", ev => {
        const d = ev.data;
        if (d?.channel !== channel || d.dir !== "toBridge") return;
        if (d.type === "ping") window.postMessage({ channel, dir: "toPage", type: "ready" }, "*");
        if (d.type !== "request") return;
        log.push(channel + " gefragt");
        setTimeout(() => {
            log.push(channel + " " + result);
            window.postMessage({ channel, dir: "toPage", id: d.id, result }, "*");
        }, delay);
    });
}

const signIn = () => navigator.credentials.get({ publicKey: { challenge: new Uint8Array([1, 2, 3]), rpId: "example.org" } });

describe("Passkey-Anfrage mit zwei Erweiterungen", () => {
    it.each([
        ["pausierte zuerst eingehängt", true],
        ["verbundene zuerst eingehängt", false]
    ])("öffnet Windows nicht neben dem KeePass-Fenster (%s)", async (_name, pausedFirst) => {
        const paused = RELEASE + (pausedFirst ? "-a" : "-b");
        const active = PRERELEASE + (pausedFirst ? "-a" : "-b");
        for (const c of pausedFirst ? [paused, active] : [active, paused]) await install(c);
        bridge(paused, "fallback");
        bridge(active, "cancel", 50);
        await expect(signIn()).rejects.toMatchObject({ name: "NotAllowedError" });
        expect(log).toContain(active + " cancel");
        expect(native).not.toHaveBeenCalled();
    });

    it("fragt den Browser, wenn keine der beiden verbunden ist", async () => {
        await install(RELEASE + "-c");
        await install(PRERELEASE + "-c");
        bridge(RELEASE + "-c", "fallback");
        bridge(PRERELEASE + "-c", "fallback");
        await signIn();
        expect(native).toHaveBeenCalledTimes(1);
    });

    it("nutzt je Erweiterung einen eigenen Kanal, auch neben 1.0.51", async () => {
        const names: string[] = [];
        for (const prerelease of [false, true]) {
            vi.resetModules();
            vi.doUnmock("../common/webauthnChannel");
            vi.stubGlobal("__PRERELEASE__", prerelease);
            names.push((await import("../common/webauthnChannel")).WEBAUTHN_CHANNEL);
        }
        vi.unstubAllGlobals();
        expect(names).toEqual([RELEASE, PRERELEASE]);
        expect(names).not.toContain(UNTIL_1_0_51);
    });
});
