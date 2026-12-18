// Spielt die Schnittstellen der Stores nach (kein Netzwerk). Aufruf: node --test stores/stores.test.mjs
import assert from "node:assert/strict";
import { createHmac, createVerify, generateKeyPairSync } from "node:crypto";
import { mkdtemp, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { beforeEach, test } from "node:test";
import { run } from "./stores.mjs";

const dir = await mkdtemp(join(tmpdir(), "kpf-stores-"));
const file = join(dir, "paket.zip"), source = join(dir, "quelle.zip");
await writeFile(file, "PAKET");
await writeFile(source, "QUELLE");

let calls, log;
beforeEach(() => { calls = []; log = []; });

// Antworten der Reihe nach: [Status, JSON, Kopfzeilen]
function answer(...replies) {
    globalThis.fetch = async (url, options = {}) => {
        calls.push({ method: options.method ?? "GET", url: String(url), headers: options.headers ?? {}, body: options.body });
        const [status, body, headers] = replies.shift() ?? assert.fail("unerwarteter Aufruf " + url);
        return new Response(body === null ? null : JSON.stringify(body), { status, headers });
    };
    return replies;
}
const go = (action, ...stores) => run({ action, stores }, text => log.push(text));
const route = () => calls.map(c => `${c.method} ${c.url.replace(/^https:\/\/[^/]+/, "")}`);

const edge = { store: "edge", keys: { clientId: "CID", apiKey: "GEHEIM" }, productId: "P", file, notes: "Testanleitung", waitMs: 0 };

test("Edge: hochladen, warten, mit Prüfertext einreichen", async () => {
    const rest = answer([202, null, { location: "op1" }], [200, { status: "InProgress" }], [200, { status: "Succeeded" }],
        [202, null, { location: "https://host/v1/products/P/submissions/operations/op2" }], [200, { status: "Succeeded" }]);
    assert.equal(await go("upload", edge), 0);
    assert.deepEqual(route(), [
        "POST /v1/products/P/submissions/draft/package", "GET /v1/products/P/submissions/draft/package/operations/op1",
        "GET /v1/products/P/submissions/draft/package/operations/op1", "POST /v1/products/P/submissions", "GET /v1/products/P/submissions/operations/op2"]);
    assert.equal(calls[0].headers.Authorization, "ApiKey GEHEIM");
    assert.equal(calls[0].headers["X-ClientID"], "CID");
    assert.equal(String(calls[0].body), "PAKET");
    assert.equal(calls[3].body, "Testanleitung");
    assert.equal(rest.length, 0);
});

test("Edge: vorige Version noch in Prüfung", async () => {
    answer([202, null, { location: "op1" }], [200, { status: "Succeeded" }], [202, null, { location: "op2" }],
        [200, { status: "Failed", errorCode: "InProgressSubmission", message: "in progress" }]);
    assert.equal(await go("upload", edge), 1);
    assert.match(log.at(-1), /vorige Version ist noch in Prüfung/);
});

const { privateKey, publicKey } = generateKeyPairSync("rsa", { modulusLength: 2048, privateKeyEncoding: { type: "pkcs8", format: "pem" }, publicKeyEncoding: { type: "spki", format: "pem" } });
const chrome = { store: "chrome", keys: { publisherId: "PUB", clientEmail: "dienst@konto", privateKey }, itemId: "ITEM", file, waitMs: 0 };

test("Chrome: Dienstkonto anmelden, hochladen, warten, einreichen", async () => {
    answer([200, { access_token: "TOKEN" }], [200, { uploadState: "IN_PROGRESS" }], [200, { lastAsyncUploadState: "SUCCEEDED" }], [200, { state: "PENDING_REVIEW" }]);
    assert.equal(await go("upload", chrome), 0);
    assert.deepEqual(route(), ["POST /token", "POST /upload/v2/publishers/PUB/items/ITEM:upload",
        "GET /v2/publishers/PUB/items/ITEM:fetchStatus", "POST /v2/publishers/PUB/items/ITEM:publish"]);
    const [head, claims, signature] = calls[0].body.get("assertion").split(".");
    assert.ok(createVerify("RSA-SHA256").update(`${head}.${claims}`).verify(publicKey, signature, "base64url"));
    assert.equal(JSON.parse(Buffer.from(claims, "base64url")).iss, "dienst@konto");
    assert.equal(calls[1].headers.Authorization, "Bearer TOKEN");
    assert.equal(String(calls[1].body), "PAKET");
});

test("Chrome: Version in Prüfung nur auf Wunsch zurückziehen", async () => {
    answer([200, { access_token: "TOKEN" }], [200, { submittedItemRevisionStatus: { state: "PENDING_REVIEW" } }], [200, {}],
        [200, { uploadState: "SUCCEEDED" }], [200, { state: "PENDING_REVIEW" }]);
    assert.equal(await go("upload", { ...chrome, replace: true }), 0);
    assert.equal(route()[2], "POST /v2/publishers/PUB/items/ITEM:cancelSubmission");
    calls = [];
    answer([200, { access_token: "TOKEN" }], [200, {}], [200, { uploadState: "SUCCEEDED" }], [200, { state: "PENDING_REVIEW" }]);
    assert.equal(await go("upload", { ...chrome, replace: true }), 0);
    assert.ok(!route().some(r => r.includes("cancelSubmission")));
});

test("Chrome: abgelehntes Paket wird nicht eingereicht", async () => {
    answer([200, { access_token: "TOKEN" }], [200, { uploadState: "FAILED" }]);
    assert.equal(await go("upload", chrome), 1);
    assert.equal(calls.length, 2);
});

const firefox = { store: "firefox", keys: { issuer: "user:1:2", secret: "GEHEIM" }, version: "1.0.53", file, source, notes: "Bauen", releaseNotes: "Neu", waitMs: 0 };

test("Firefox: Paket prüfen lassen, Version mit Quellcode, dann Hinweise", async () => {
    answer([201, { uuid: "U" }], [200, { processed: false }], [200, { processed: true, valid: true }], [201, {}], [200, {}]);
    assert.equal(await go("upload", firefox), 0);
    assert.deepEqual(route(), ["POST /api/v5/addons/upload/", "GET /api/v5/addons/upload/U/", "GET /api/v5/addons/upload/U/",
        "POST /api/v5/addons/addon/keepassferry@keepassferry/versions/", "PATCH /api/v5/addons/addon/keepassferry@keepassferry/versions/v1.0.53/"]);
    const [head, claims, signature] = calls[0].headers.Authorization.replace("JWT ", "").split(".");
    assert.equal(createHmac("sha256", "GEHEIM").update(`${head}.${claims}`).digest("base64url"), signature);
    const { iat, exp } = JSON.parse(Buffer.from(claims, "base64url"));
    assert.ok(exp - iat <= 300);
    assert.equal(calls[0].body.get("channel"), "listed");
    assert.equal(await calls[3].body.get("source").text(), "QUELLE");
    assert.deepEqual(JSON.parse(calls[4].body), { approval_notes: "Bauen", release_notes: { "en-US": "Neu" } });
});

test("Firefox: ungültiges Paket wird nicht eingereicht", async () => {
    answer([201, { uuid: "U" }], [200, { processed: true, valid: false, validation: { messages: [{ type: "error", message: "kaputt" }] } }]);
    assert.equal(await go("upload", firefox), 1);
    assert.match(log.at(-1), /kaputt/);
});

test("Scheitert ein Store, läuft der nächste; Schlüssel stehen nie in der Ausgabe", async () => {
    answer([401, { message: "unauthorized" }], [201, { uuid: "U" }], [200, { processed: true, valid: true }], [201, {}], [200, {}]);
    assert.equal(await go("upload", edge, firefox), 1);
    assert.match(log[0], /FEHLER Edge Paket: HTTP 401 unauthorized/);
    assert.match(log.at(-1), /Versionshinweise/);
    assert.ok(!log.join().includes("GEHEIM"));
});

test("Prüfung der Schlüssel liest nur", async () => {
    answer([404, {}], [200, { access_token: "T" }], [200, { publishedItemRevisionStatus: { state: "PUBLISHED", distributionChannels: [{ crxVersion: "1.0.51" }] } }], [200, {}]);
    assert.equal(await go("check", edge, chrome, firefox), 0);
    assert.ok(calls.every(c => c.method === "GET" || c.url.endsWith("/token")));
    assert.match(log[1], /im Store: 1\.0\.51 PUBLISHED/);
});
