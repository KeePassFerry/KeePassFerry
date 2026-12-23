// Live-Prüfung mit nachgespielten Stores und eigenem Schlüssel. Aufruf: node --test stores/live.test.mjs
import assert from "node:assert/strict";
import { generateKeyPairSync, sign } from "node:crypto";
import { access, mkdir, mkdtemp, readFile, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { compare, run } from "./live.mjs";

const { privateKey, publicKey } = generateKeyPairSync("rsa", { modulusLength: 2048 });
const jwk = publicKey.export({ format: "jwk" });
const xml = v => Buffer.from(v, "base64url").toString("base64");
const signed = version => `:${sign("sha512", Buffer.from(`KeePassFerry:${version}\n`), privateKey).toString("base64")}\nKeePassFerry:${version}\n:\n`;
const T0 = Date.parse("2026-12-19T08:00:00Z"), HOUR = 3600000;

async function repo(pending) {
    const root = await mkdtemp(join(tmpdir(), "kpf-live-"));
    await mkdir(join(root, "stores"));
    await mkdir(join(root, "plugin", "KeePassFerry"), { recursive: true });
    await writeFile(join(root, "plugin", "KeePassFerry", "FerryReleaseKey.cs"), `"<RSAKeyValue><Modulus>${xml(jwk.n)}</Modulus><Exponent>${xml(jwk.e)}</Exponent></RSAKeyValue>"`);
    for (const f of ["version.txt", "version-prerelease.txt"]) await writeFile(join(root, f), signed("1.0.51"));
    if (pending) await writeFile(join(root, "stores", "pending.json"), JSON.stringify(pending));
    return root;
}
function stores(edge, chrome, firefox) {
    globalThis.fetch = async url => {
        const u = String(url);
        const v = u.includes("microsoftedge") ? edge : u.includes("clients2.google") ? chrome : firefox;
        if (!v) return new Response("", { status: 503 });
        return new Response(u.includes("microsoftedge") ? JSON.stringify({ version: v })
            : u.includes("clients2.google") ? `<gupdate><app status="ok"><updatecheck codebase="x" status="ok" version="${v}"/></app></gupdate>`
            : JSON.stringify({ current_version: { version: v } }));
    };
}
const go = (root, now, immediately) => run(root, { now, immediately, log: () => undefined });
const offered = async (root, f) => /KeePassFerry:(.+)/.exec(await readFile(join(root, f), "utf8"))[1];
const waiting = root => access(join(root, "stores", "pending.json")).then(() => true, () => false);
const pre = () => ({ version: "1.0.52", prerelease: true, liveSince: null, files: { "version-prerelease.txt": signed("1.0.52") } });

test("Versionen vergleichen", () => {
    assert.ok(compare("1.0.100", "1.0.52") > 0);
    assert.equal(compare("1.0.52", "1.0.52"), 0);
});

test("Nichts wartet", async () => assert.equal(await go(await repo(null), T0), null));

test("Vorabversion: erst wenn beide Stores online sind, dann einen Tag später", async () => {
    const root = await repo(pre());
    stores("1.0.52 prerelease", "1.0.51");
    assert.equal(await go(root, T0), null);
    stores("1.0.52 prerelease", "1.0.52");
    assert.match(await go(root, T0), /is live/);
    assert.equal(await go(root, T0 + 23 * HOUR), null);
    assert.equal(await offered(root, "version-prerelease.txt"), "1.0.51");
    assert.match(await go(root, T0 + 24 * HOUR), /Offer plugin 1\.0\.52 \(prerelease\)/);
    assert.equal(await offered(root, "version-prerelease.txt"), "1.0.52");
    assert.equal(await offered(root, "version.txt"), "1.0.51");
    assert.equal(await waiting(root), false);
});

test("Release wartet auch auf Firefox; ein Store ohne Antwort zählt als nicht online", async () => {
    const root = await repo({ version: "1.0.53", prerelease: false, liveSince: null, files: { "version.txt": signed("1.0.53"), "version-prerelease.txt": signed("1.0.53") } });
    stores("1.0.53", "1.0.53", "1.0.51");
    assert.equal(await go(root, T0, true), null);
    stores("1.0.53", null, "1.0.53");
    assert.equal(await go(root, T0, true), null);
    stores("1.0.53", "1.0.53", "1.0.53");
    assert.match(await go(root, T0, true), /Offer plugin/);
    assert.equal(await offered(root, "version.txt"), "1.0.53");
    assert.equal(await offered(root, "version-prerelease.txt"), "1.0.53");
});

test("Falsch signierte Datei wird nicht freigegeben", async () => {
    const p = pre();
    p.files["version-prerelease.txt"] = p.files["version-prerelease.txt"].replace("1.0.52", "1.0.99");
    const root = await repo(p);
    stores("1.0.52", "1.0.52");
    await assert.rejects(go(root, T0, true), /Signatur ungültig/);
    assert.equal(await offered(root, "version-prerelease.txt"), "1.0.51");
});

test("Eine ältere Version setzt den Hinweis nicht zurück", async () => {
    const root = await repo({ ...pre(), files: { "version-prerelease.txt": signed("1.0.50") } });
    stores("1.0.52", "1.0.52");
    await go(root, T0, true);
    assert.equal(await offered(root, "version-prerelease.txt"), "1.0.51");
});
