import "../common/psl";
import { expect, it, vi } from "vitest";

vi.mock("../background/KF", () => ({ ferry: {} }));
vi.stubGlobal("self", globalThis);
vi.stubGlobal("chrome", {
    runtime: { id: "test", getManifest: () => ({ version: "0" }) },
    storage: { onChanged: { addListener: () => undefined }, session: { get: async () => ({}), set: async () => undefined } },
    tabs: { get: async () => ({ url: "https://konto.shop.de/" }) }
});

it("erster Code nach dem Speichern des Schlüssels: nur an die Website der Einrichtung", async () => {
    const { ferry } = await import("../background/KF");
    const { applyOtpSetup, handleOtpSetupCandidate } = await import("../background/otpSetup");
    const { foreignEmbedding, sandboxedEmbedding } = await import("../common/foreignEmbedding");
    const { Action } = await import("../common/Action");
    const page = "https://konto.shop.de/sicherheit";
    const urls = [page, "https://werbung.de/", "https://login.shop.de/", "https://konto.shop.de/vorschau"];
    const codes: number[] = [];
    const embeddings = urls.map((u, i) => (i === 3 ? sandboxedEmbedding(u, page) : i ? foreignEmbedding(u, page) : null));
    const framePorts = new Map(
        urls.map((url, id) => [id, { sender: { url }, postMessage: (m: any) => m.action === Action.FillOtp && m.otpCode && codes.push(id) }] as [number, any])
    );
    Object.assign(ferry, {
        store: { state: { connected: true, KeePassDatabases: [{ fileName: "db" }] } },
        tabStates: new Map([[1, { framePorts, frames: new Map(), url: page }]]),
        persistentTabStates: new Map(),
        foreignEmbeddingOf: (_t: number, id: number) => embeddings[id],
        configureBrowserActionIcon: () => undefined,
        rpc: {
            findLogins: async (): Promise<any[]> => [],
            setTotp: async () => ({ status: "ok", code: "123456" }),
            getTotp: async () => ({ code: "123456", remainingSeconds: 20, period: 30 })
        }
    });
    await handleOtpSetupCandidate(1, page, { otpUri: "otpauth://totp/Shop:a?secret=JBSWY3DPEHPK3PXP&issuer=Shop", manual: true } as any);
    expect(await applyOtpSetup(1, "u1", "db", false)).toEqual({ status: "ok" });
    expect(codes).toEqual([0, 2]);
});
