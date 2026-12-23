// Lädt Pakete über die Schnittstellen der Stores hoch und reicht sie zur Prüfung ein. Aufruf über upload.ps1 und keys.ps1:
// Auftrag und Schlüssel kommen als JSON über die Standardeingabe, nie als Parameter oder Datei.
// Edge:    https://learn.microsoft.com/microsoft-edge/extensions/update/api/using-addons-api (v1.1)
// Chrome:  https://developer.chrome.com/docs/webstore/using-api (v2, Dienstkonto)
// Firefox: https://mozilla.github.io/addons-server/topics/api/addons.html (v5)
import { createHmac, createSign, randomUUID } from "node:crypto";
import { readFile } from "node:fs/promises";
import { basename } from "node:path";
import { pathToFileURL } from "node:url";

const EDGE = "https://api.addons.microsoftedge.microsoft.com/v1/products";
const CHROME = "https://chromewebstore.googleapis.com";
const GOOGLE_TOKEN = "https://oauth2.googleapis.com/token";
const AMO = "https://addons.mozilla.org/api/v5/addons";
const AMO_ID = "keepassferry@keepassferry";

const b64 = data => Buffer.from(data).toString("base64url");
const now = () => Math.floor(Date.now() / 1000);

async function request(what, url, options = {}, okStatus = null) {
    const res = await fetch(url, options);
    const text = await res.text();
    let body = null;
    try { body = JSON.parse(text); } catch { /* keine JSON-Antwort */ }
    if (!(okStatus ? okStatus.includes(res.status) : res.ok)) {
        const detail = body?.error?.message ?? body?.message ?? body?.detail ?? text.slice(0, 600);
        throw new Error(`${what}: HTTP ${res.status} ${typeof detail === "string" ? detail : JSON.stringify(detail)}`);
    }
    return { res, body };
}

// Fragt ab, bis done(Antwort) zutrifft (höchstens etwa 10 Minuten)
async function poll(what, get, done, waitMs) {
    for (let i = 0; i < 120; i++) {
        const value = await get();
        if (done(value)) return value;
        await new Promise(r => setTimeout(r, waitMs));
    }
    throw new Error(`${what}: nach 10 Minuten noch nicht fertig, bitte im Store nachsehen`);
}

// ---------- Edge ----------
const edgeHeaders = keys => ({ Authorization: `ApiKey ${keys.apiKey}`, "X-ClientID": keys.clientId });

export async function edgeUpload({ keys, productId, file, notes, log, waitMs = 5000 }) {
    const headers = edgeHeaders(keys);
    const operation = (what, path) => poll(what,
        async () => (await request(what, `${EDGE}/${productId}/${path}`, { headers })).body,
        b => b?.status && b.status !== "InProgress", waitMs);
    const finished = (what, b) => {
        if (b.status === "Succeeded") return;
        const hint = b.errorCode === "InProgressSubmission" ? " (Die vorige Version ist noch in Prüfung. Das Paket liegt im Entwurf; nach der Freigabe erneut starten.)" : "";
        throw new Error(`${what}: ${b.errorCode ?? ""} ${b.message ?? ""} ${b.errors ? JSON.stringify(b.errors) : ""}${hint}`);
    };

    const up = await request("Edge Paket", `${EDGE}/${productId}/submissions/draft/package`,
        { method: "POST", headers: { ...headers, "Content-Type": "application/zip" }, body: await readFile(file) }, [202]);
    finished("Edge Paket", await operation("Edge Paket", `submissions/draft/package/operations/${operationId(up.res)}`));
    log("Edge: Paket hochgeladen");

    const pub = await request("Edge Einreichen", `${EDGE}/${productId}/submissions`,
        { method: "POST", headers: { ...headers, "Content-Type": "text/plain; charset=utf-8" }, body: notes }, [202]);
    finished("Edge Einreichen", await operation("Edge Einreichen", `submissions/operations/${operationId(pub.res)}`));
    log("Edge: zur Prüfung eingereicht");
}

function operationId(res) {
    const id = (res.headers.get("location") ?? "").split("/").filter(Boolean).pop();
    if (!id) throw new Error("Edge: Antwort ohne Vorgangsnummer");
    return id;
}

// Nur lesend: ein erfundener Vorgang; ein ungültiger Schlüssel ergibt 401/403
export async function edgeCheck({ keys, productId }) {
    const res = await fetch(`${EDGE}/${productId}/submissions/operations/${randomUUID()}`, { headers: edgeHeaders(keys) });
    if (res.status === 401 || res.status === 403) throw new Error(`Edge: Schlüssel abgelehnt (HTTP ${res.status})`);
    if (res.status >= 500) throw new Error(`Edge: Dienst nicht erreichbar (HTTP ${res.status})`);
    return "Schlüssel angenommen";
}

// ---------- Chrome ----------
export async function chromeToken(keys) {
    const part = `${b64(JSON.stringify({ alg: "RS256", typ: "JWT" }))}.${b64(JSON.stringify({
        iss: keys.clientEmail, scope: "https://www.googleapis.com/auth/chromewebstore", aud: GOOGLE_TOKEN, iat: now(), exp: now() + 3600
    }))}`;
    const assertion = `${part}.${createSign("RSA-SHA256").update(part).sign(keys.privateKey).toString("base64url")}`;
    const { body } = await request("Chrome Anmeldung", GOOGLE_TOKEN,
        { method: "POST", body: new URLSearchParams({ grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer", assertion }) });
    return body.access_token;
}

const chromeStatus = async (keys, itemId, headers) =>
    (await request("Chrome Status", `${CHROME}/v2/publishers/${keys.publisherId}/items/${itemId}:fetchStatus`, { headers })).body;

export async function chromeUpload({ keys, itemId, file, replace = false, log, waitMs = 5000 }) {
    const headers = { Authorization: `Bearer ${await chromeToken(keys)}` };
    const item = `publishers/${keys.publisherId}/items/${itemId}`;
    // Wartet noch eine Version auf die Prüfung: auf Wunsch zurückziehen
    if (replace && (await chromeStatus(keys, itemId, headers)).submittedItemRevisionStatus?.state === "PENDING_REVIEW") {
        await request("Chrome Abbrechen", `${CHROME}/v2/${item}:cancelSubmission`, { method: "POST", headers });
        log("Chrome: Version in Prüfung zurückgezogen");
    }
    let state = (await request("Chrome Paket", `${CHROME}/upload/v2/${item}:upload`,
        { method: "POST", headers: { ...headers, "Content-Type": "application/zip" }, body: await readFile(file) })).body?.uploadState;
    const running = s => s === "IN_PROGRESS" || s === "UPLOAD_IN_PROGRESS";
    if (running(state)) state = await poll("Chrome Paket", async () => (await chromeStatus(keys, itemId, headers)).lastAsyncUploadState, s => !running(s), waitMs);
    if (state !== "SUCCEEDED") throw new Error(`Chrome Paket: ${state}`);
    log("Chrome: Paket hochgeladen");

    const { body } = await request("Chrome Einreichen", `${CHROME}/v2/${item}:publish`, { method: "POST", headers });
    if (["REJECTED", "CANCELLED"].includes(body?.state)) throw new Error(`Chrome Einreichen: ${body.state}`);
    for (const w of body?.warningInfo?.warnings ?? []) log(`Chrome Hinweis: ${JSON.stringify(w)}`);
    log(`Chrome: zur Prüfung eingereicht (${body?.state})`);
}

export async function chromeCheck({ keys, itemId }) {
    const s = await chromeStatus(keys, itemId, { Authorization: `Bearer ${await chromeToken(keys)}` });
    const live = s.publishedItemRevisionStatus, sent = s.submittedItemRevisionStatus;
    const show = r => `${r.distributionChannels?.[0]?.crxVersion ?? "?"} ${r.state}`;
    return [live && `im Store: ${show(live)}`, sent && `eingereicht: ${show(sent)}`].filter(Boolean).join(", ") || "Zugriff in Ordnung";
}

// ---------- Firefox ----------
export function amoToken(keys) {
    const part = `${b64(JSON.stringify({ alg: "HS256", typ: "JWT" }))}.${b64(JSON.stringify({ iss: keys.issuer, jti: randomUUID(), iat: now(), exp: now() + 240 }))}`;
    return `${part}.${createHmac("sha256", keys.secret).update(part).digest("base64url")}`;
}
const amoHeaders = keys => ({ Authorization: `JWT ${amoToken(keys)}` });
const zip = async path => [new Blob([await readFile(path)], { type: "application/zip" }), basename(path)];

export async function firefoxUpload({ keys, version, file, source, releaseNotes, notes, log, waitMs = 5000 }) {
    const form = new FormData();
    form.append("upload", ...await zip(file));
    form.append("channel", "listed");
    const { uuid } = (await request("Firefox Paket", `${AMO}/upload/`, { method: "POST", headers: amoHeaders(keys), body: form })).body;
    const checked = await poll("Firefox Prüfung", async () => (await request("Firefox Prüfung", `${AMO}/upload/${uuid}/`, { headers: amoHeaders(keys) })).body, u => u.processed, waitMs);
    if (!checked.valid) {
        const errors = (checked.validation?.messages ?? []).filter(m => m.type === "error").map(m => m.message);
        throw new Error(`Firefox Prüfung: Paket abgelehnt: ${errors.join("; ") || "ohne Angabe"}`);
    }
    log("Firefox: Paket hochgeladen und geprüft");

    const v = new FormData();
    v.append("upload", uuid);
    v.append("source", ...await zip(source));
    await request("Firefox Einreichen", `${AMO}/addon/${AMO_ID}/versions/`, { method: "POST", headers: amoHeaders(keys), body: v });
    log("Firefox: Version mit Quellcode eingereicht");

    // Hinweise sind nur als JSON möglich, der Quellcode nur als Formular: deshalb zwei Aufrufe
    await request("Firefox Hinweise", `${AMO}/addon/${AMO_ID}/versions/v${version}/`, {
        method: "PATCH", headers: { ...amoHeaders(keys), "Content-Type": "application/json" },
        body: JSON.stringify({ approval_notes: notes, release_notes: { "en-US": releaseNotes } })
    });
    log("Firefox: Versionshinweise eingetragen");
}

export async function firefoxCheck({ keys }) {
    await request("Firefox", "https://addons.mozilla.org/api/v5/accounts/profile/", { headers: amoHeaders(keys) });
    return "Schlüssel angenommen";
}

// ---------- Ablauf ----------
const ACTIONS = {
    upload: { edge: edgeUpload, chrome: chromeUpload, firefox: firefoxUpload },
    check: { edge: edgeCheck, chrome: chromeCheck, firefox: firefoxCheck }
};

// Jeder Store für sich: scheitert einer, laufen die anderen weiter
export async function run(job, log = console.log) {
    let failed = 0;
    for (const { store, ...options } of job.stores) {
        try {
            const text = await ACTIONS[job.action][store]({ ...options, log });
            if (text) log(`${options.label ?? store}: ${text}`);
        } catch (e) {
            failed++;
            log(`FEHLER ${e.message}${e.cause?.code ? ` (${e.cause.code})` : ""}`);
        }
    }
    return failed;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    let input = "";
    for await (const chunk of process.stdin) input += chunk;
    process.exitCode = await run(JSON.parse(input.replace(/^\uFEFF/, ""))) ? 1 : 0;
}
