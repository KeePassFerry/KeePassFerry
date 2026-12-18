// Gibt den Update-Hinweis in KeePass frei, sobald eine Version in allen Stores online ist und einen Tag dort war.
// pending.json (angelegt und lokal signiert von prepare-notice.ps1) enthält die fertigen Versionsdateien; hier wird nur geprüft
// und kopiert, der private Schlüssel ist nicht nötig. Läuft in .github/workflows/store-live.yml.
// Die Stände der Stores sind öffentlich, ohne Anmeldung.
import { createPublicKey, verify } from "node:crypto";
import { readFile, rm, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const DAY = 24 * 60 * 60 * 1000;
const EDGE_ID = { release: "ghkhbdnhojpeibdjdlgojfdjhedapmhg", prerelease: "angolndegdelnjcpligocioppklcocni" };
const CHROME_ID = { release: "fhciciajogahdkbmeliechblahlhpmga", prerelease: "lmkmlkpfplbclknbeicmhdfgklkhlbnf" };
const FILES = ["version.txt", "version-prerelease.txt"];

async function get(url) {
    const res = await fetch(url);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return res.text();
}
// "1.0.52 prerelease" -> "1.0.52"
const number = text => /\d+(\.\d+)+/.exec(text ?? "")?.[0] ?? null;

const edge = async id => number(JSON.parse(await get(`https://microsoftedge.microsoft.com/addons/getproductdetailsbycrxid/${id}`)).version);
const chrome = async id => number(/<updatecheck[^>]*\sversion="([^"]+)"/.exec(await get(
    `https://clients2.google.com/service/update2/crx?response=updatecheck&prodversion=140.0.0.0&acceptformat=crx3&x=id%3D${id}%26installsource%3Dondemand%26uc`))?.[1]);
const firefox = async () => number(JSON.parse(await get("https://addons.mozilla.org/api/v5/addons/addon/keepassferry/")).current_version?.version);

export function compare(a, b) {
    const x = a.split(".").map(Number), y = b.split(".").map(Number);
    for (let i = 0; i < Math.max(x.length, y.length); i++) if ((x[i] ?? 0) !== (y[i] ?? 0)) return (x[i] ?? 0) - (y[i] ?? 0);
    return 0;
}

// Version je Store; null, wenn ein Store gerade nicht antwortet (zählt als noch nicht online)
export async function storeVersions(prerelease) {
    const channel = prerelease ? "prerelease" : "release";
    const asked = { Edge: edge(EDGE_ID[channel]), Chrome: chrome(CHROME_ID[channel]), ...(prerelease ? {} : { Firefox: firefox() }) };
    const result = {};
    for (const [name, promise] of Object.entries(asked)) result[name] = await promise.catch(() => null);
    return result;
}

// Nächster Schritt: "wait" (noch nicht überall online), "live" (seit jetzt überall online), "hold" (Tag läuft), "release"
export function decide(pending, versions, now, immediately = false) {
    const everywhere = Object.values(versions).every(v => v && compare(v, pending.version) >= 0);
    if (!everywhere) return "wait";
    if (immediately) return "release";
    if (!pending.liveSince) return "live";
    return now - Date.parse(pending.liveSince) >= DAY ? "release" : "hold";
}

// Format und Signatur wie KeePass: ":<Signatur>", Zeilen, ":"
export function signedVersion(text, publicKey) {
    const lines = text.split("\n").map(l => l.trim()).filter(Boolean);
    const entries = lines.slice(1, -1);
    const signed = Buffer.from(entries.map(l => l + "\n").join(""), "utf8");
    if (!lines[0]?.startsWith(":") || lines.at(-1) !== ":" || !verify("sha512", signed, publicKey, Buffer.from(lines[0].slice(1), "base64"))) throw new Error("Signatur ungültig");
    return entries.find(l => l.startsWith("KeePassFerry:"))?.slice("KeePassFerry:".length).trim() ?? null;
}

export function releaseKey(source) {
    const part = name => Buffer.from(new RegExp(`<${name}>([^<]+)</${name}>`).exec(source)[1], "base64").toString("base64url");
    return createPublicKey({ key: { kty: "RSA", n: part("Modulus"), e: part("Exponent") }, format: "jwk" });
}

// Liefert die Commit-Meldung oder null, wenn sich nichts geändert hat
export async function run(root, { now = Date.now(), immediately = false, log = console.log } = {}) {
    const path = join(root, "stores", "pending.json");
    const pending = JSON.parse(await readFile(path, "utf8").catch(() => "null"));
    if (!pending) { log("Keine Version wartet auf die Stores."); return null; }
    const versions = await storeVersions(pending.prerelease);
    const name = `${pending.version}${pending.prerelease ? " (prerelease)" : ""}`;
    log(`Wartet auf ${name}: ${Object.entries(versions).map(([s, v]) => `${s} ${v ?? "nicht abrufbar"}`).join(", ")}`);

    const step = decide(pending, versions, now, immediately);
    if (step === "wait") { log("Noch nicht in allen Stores online."); return null; }
    if (step === "hold") { log(`Überall online seit ${pending.liveSince}, Freigabe einen Tag danach.`); return null; }
    if (step === "live") {
        await writeFile(path, JSON.stringify({ ...pending, liveSince: new Date(now).toISOString() }, null, 2) + "\n");
        log("Jetzt überall online, Freigabe in einem Tag.");
        return `Stores: ${name} is live`;
    }
    const key = releaseKey(await readFile(join(root, "plugin", "KeePassFerry", "FerryReleaseKey.cs"), "utf8"));
    for (const [file, text] of Object.entries(pending.files)) {
        if (!FILES.includes(file)) throw new Error(`Unerwartete Datei ${file}`);
        const next = signedVersion(text, key), current = signedVersion(await readFile(join(root, file), "utf8"), key);
        if (compare(next, current) <= 0) { log(`${file} nennt schon ${current}.`); continue; }
        await writeFile(join(root, file), text);
        log(`${file}: ${current} -> ${next}`);
    }
    await rm(path);
    return `Offer plugin ${name} in KeePass: available in all stores`;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    const message = await run(fileURLToPath(new URL("..", import.meta.url)), { immediately: process.env.IMMEDIATELY === "true" });
    if (message && process.env.GITHUB_OUTPUT) await writeFile(process.env.GITHUB_OUTPUT, `message=${message}\n`, { flag: "a" });
}
