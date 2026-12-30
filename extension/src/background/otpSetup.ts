import { inWritableDatabase } from "../common/writableDatabases";
import jsQR from "jsqr";
import { ferry } from "./KF";
import { FerryURL } from "../common/FerryURL";
import { Action } from "../common/Action";
import { FerryLog } from "../common/Logger";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { Locator } from "../common/model/Locator";
import type { AddonMessage } from "../common/AddonMessage";
import { diag } from "./ferryDiag";
import { rememberAutoFill } from "./otpRepeat";
import { siteName } from "../common/foreignEmbedding";
import { sameSite } from "../common/relatedDomains";
import { loadPageImage } from "../common/pageImage";
import { totpMatches } from "../common/totp";
import { parseOtpauth } from "../common/otpauth";

/*
otpSetup.ts: Einrichtung eines Zwei-Faktor-Schlüssels (TOTP) von einer Webseite.
Die Seite meldet Hinweise (otpauth-Link, QR-artiges Bild). QR-Codes werden direkt aus den Bilddaten
gelesen; nur wenn das keinen Schlüssel ergibt, wird der sichtbare Tab abfotografiert. Der Fund wird je
Tab vorgehalten, bis der Nutzer ihn in einem Eintrag speichert oder verwirft. Das Secret geht nur an
das KeePass-Plugin.
*/

type Source = "uri" | "qr";
// none: kein gültiger Schlüssel; stored: schon in einem Eintrag; offered: Hinweis gezeigt; declined: "Nicht jetzt"
type SetupOutcome = "none" | "stored" | "offered" | "declined";

interface PendingOtpSetup {
    uri: string;
    issuer: string;
    account: string;
    url: string;
    domain: string;
    source: Source;
    at: number;
    // Seite (Dokument des Hauptframes), auf der der Schlüssel erkannt wurde: Neu laden oder eine andere Seite verwirft
    // den Fund, denn viele Websites (z. B. Amazon) erzeugen dabei einen neuen Schlüssel und der alte gilt nicht mehr
    documentId?: string;
    // Bei gesperrter oder noch nicht verbundener Datenbank gefunden: noch nicht mit den Einträgen verglichen
    unchecked?: boolean;
    // Auswahl im Popup war offen (#54): schließt es sich von selbst, öffnet das Symbol in diesem Tab sie wieder
    viewing?: boolean;
    // Vergleich nach dem Entsperren (gleichzeitige Anfragen warten auf dasselbe Ergebnis)
    check?: Promise<boolean>;
}

export interface OtpSetupCandidate {
    uuid: string;
    dbFileName: string;
    title: string;
    username: string;
    icon: string;
    hasTotp: boolean;
}

const pending = new Map<number, PendingOtpSetup>();
// "Nicht jetzt" je Tab: der Schlüssel selbst ist verworfen, nur sein Fingerabdruck bleibt, damit dieselbe Seite ihn
// nicht gleich wieder anbietet
interface DismissedOtpSetup {
    fingerprint: string;
    domain: string;
    at: number;
    documentId?: string;
}
const dismissed = new Map<number, DismissedOtpSetup>();
// Laufende Auswertung je Tab (z. B. QR-Dekodierung), damit eine gleichzeitige Code-Anfrage darauf warten kann
const inFlight = new Map<number, Promise<void>>();
const lastQrScan = new Map<number, number>();
const MAX_AGE_MS = 30 * 60 * 1000;
const SESSION_KEY = "ferryOtpPending";
const DISMISSED_KEY = "ferryOtpDismissed";

// Funde auch über einen Neustart des Hintergrunds hinweg merken (Edge/Chrome beenden ihn bei Leerlauf).
// chrome.storage.session liegt nur im Arbeitsspeicher, ist für Inhaltsskripte gesperrt und endet mit dem Browser
function persistPending() {
    const data: Record<string, Omit<PendingOtpSetup, "check">> = {};
    for (const [tabId, setup] of pending) {
        // eslint-disable-next-line @typescript-eslint/no-unused-vars
        const { check, ...rest } = setup;
        data[String(tabId)] = rest;
    }
    chrome.storage.session?.set({ [SESSION_KEY]: data, [DISMISSED_KEY]: Object.fromEntries(dismissed) }).catch(() => undefined);
    // Offener Fund hebt das Symbol in der Leiste hervor (hasPendingOtpSetup)
    ferry?.configureBrowserActionIcon?.();
}

const restored: Promise<void> = (async () => {
    try {
        const r = await chrome.storage.session?.get([SESSION_KEY, DISMISSED_KEY]);
        const data = (r?.[SESSION_KEY] ?? {}) as Record<string, PendingOtpSetup>;
        for (const [tabId, setup] of Object.entries<PendingOtpSetup>(data)) {
            if (!pending.has(Number(tabId)) && Date.now() - setup.at <= MAX_AGE_MS) pending.set(Number(tabId), setup);
        }
        for (const [tabId, entry] of Object.entries((r?.[DISMISSED_KEY] ?? {}) as Record<string, DismissedOtpSetup>)) {
            if (!dismissed.has(Number(tabId)) && Date.now() - entry.at <= MAX_AGE_MS) dismissed.set(Number(tabId), entry);
        }
    } catch (e) {
        // ohne Wiederherstellung
    }
})();

// QR-Codes bestehen fast nur aus sehr hellen und sehr dunklen Pixeln; Fotos, Avatare und Logos nicht
function looksTwoTone(data: Uint8ClampedArray): boolean {
    let dark = 0;
    let light = 0;
    let total = 0;
    for (let i = 0; i < data.length; i += 16) {
        const lum = 0.299 * data[i] + 0.587 * data[i + 1] + 0.114 * data[i + 2];
        if (lum < 80) dark++;
        else if (lum > 175) light++;
        total++;
    }
    return total > 0 && (dark + light) / total > 0.85 && dark / total > 0.12 && light / total > 0.2;
}

// Schnelle Vorprüfung auf verkleinertem Bild (transparente Flächen als Weiß, wie der Dekoder sie sieht).
// Ohne Glättung verkleinern, sonst entstehen an den Modulkanten Graustufen
function bitmapLooksTwoTone(bitmap: ImageBitmap): boolean {
    const size = 128;
    const canvas = new OffscreenCanvas(size, size);
    const context = canvas.getContext("2d", { willReadFrequently: true });
    context.imageSmoothingEnabled = false;
    context.fillStyle = "#fff";
    context.fillRect(0, 0, size, size);
    context.drawImage(bitmap, 0, 0, size, size);
    return looksTwoTone(context.getImageData(0, 0, size, size).data);
}

// Screenshot des sichtbaren Tabs, nur die gemeldeten Ausschnitte prüfen; liefert die erste otpauth-TOTP-URI
async function decodeOtpQrFromVisibleTab(
    windowId: number,
    rects: { x: number; y: number; w: number; h: number }[],
    viewportWidth: number
): Promise<string> {
    const dataUrl = await chrome.tabs.captureVisibleTab(windowId, { format: "png" });
    const blob = await (await fetch(dataUrl)).blob();
    const bitmap = await createImageBitmap(blob);
    // Screenshot-Pixel je CSS-Pixel (Bildschirmskalierung und Seitenzoom)
    const scale = viewportWidth > 0 ? bitmap.width / viewportWidth : 1;
    try {
        for (const r of rects) {
            const margin = Math.round(8 * scale);
            const sx = Math.max(0, Math.round(r.x * scale) - margin);
            const sy = Math.max(0, Math.round(r.y * scale) - margin);
            const sw = Math.min(bitmap.width - sx, Math.round(r.w * scale) + 2 * margin);
            const sh = Math.min(bitmap.height - sy, Math.round(r.h * scale) + 2 * margin);
            if (sw < 40 || sh < 40) continue;
            const canvas = new OffscreenCanvas(sw, sh);
            const context = canvas.getContext("2d", { willReadFrequently: true });
            context.drawImage(bitmap, sx, sy, sw, sh, 0, 0, sw, sh);
            const image = context.getImageData(0, 0, sw, sh);
            if (!looksTwoTone(image.data)) continue;
            const result = jsQR(image.data, sw, sh, { inversionAttempts: "attemptBoth" });
            if (result?.data && /^otpauth:\/\/totp\//i.test(result.data)) return result.data;
        }
    } finally {
        bitmap.close();
    }
    return null;
}

// Bildschirmfoto als Rückfall: höchstens eines alle 2 Sekunden je Tab, nur im aktiven Tab
async function decodeOtpQrFromTab(tabId: number, rects: { x: number; y: number; w: number; h: number }[], viewportWidth: number): Promise<string> {
    if (Date.now() - (lastQrScan.get(tabId) ?? 0) < 2000) return null;
    lastQrScan.set(tabId, Date.now());
    const tab = await chrome.tabs.get(tabId);
    if (!tab?.active) return null;
    try {
        const data = await decodeOtpQrFromVisibleTab(tab.windowId, rects.slice(0, 8), viewportWidth);
        diag("hintergrund", "qr bildschirmfoto geprüft", { ausschnitte: rects.length, otpauth: !!data });
        return data;
    } catch (e) {
        FerryLog.debug("QR scan failed: " + e);
        return null;
    }
}

// Von der Seite gelieferte Bilder (Daten-URL oder https-Adresse) dekodieren; liefert die erste otpauth-TOTP-URI.
// twoToneOnly: nur Bilder dekodieren, die schwarz-weiß wie ein QR-Code sind (Fotos, Vorschaubilder fallen vorher raus)
async function decodeOtpQrFromImages(images: string[], frameUrl: string, twoToneOnly = false): Promise<string> {
    for (const src of images.slice(0, 4)) {
        if (!/^(data:image\/|https:)/i.test(src)) continue;
        try {
            const blob = await loadPageImage(src, frameUrl);
            const bitmap = await createImageBitmap(blob);
            try {
                if (twoToneOnly && !bitmapLooksTwoTone(bitmap)) {
                    diag("hintergrund", "qr bild übersprungen", { art: src.startsWith("data:") ? "daten" : "adresse", grund: "nicht schwarz-weiß" });
                    continue;
                }
                const w = Math.min(bitmap.width, 1600);
                const h = Math.min(bitmap.height, 1600);
                const canvas = new OffscreenCanvas(w, h);
                const context = canvas.getContext("2d", { willReadFrequently: true });
                context.fillStyle = "#fff";
                context.fillRect(0, 0, w, h);
                context.drawImage(bitmap, 0, 0, w, h);
                const image = context.getImageData(0, 0, w, h);
                const result = jsQR(image.data, w, h, { inversionAttempts: "attemptBoth" });
                const isOtp = !!result?.data && /^otpauth:\/\/totp\//i.test(result.data);
                diag("hintergrund", "qr bild geprüft", { art: src.startsWith("data:") ? "daten" : "adresse", w, h, qr: !!result?.data, otpauth: isOtp });
                if (isOtp) return result.data;
            } finally {
                bitmap.close();
            }
        } catch (e) {
            diag("hintergrund", "qr bild fehler", { art: src.startsWith("data:") ? "daten" : "adresse", fehler: String(e) });
        }
    }
    return null;
}

const sourceRank: Record<Source, number> = { qr: 1, uri: 2 };

// Hinweis einer Seite auswerten; bei einem gültigen Fund den Hinweis in der Seite anzeigen
export function handleOtpSetupCandidate(
    tabId: number,
    frameUrl: string,
    candidate: Parameters<typeof evaluateCandidate>[2]
): Promise<SetupOutcome> {
    // Synchron eintragen, bevor die nächste Nachricht der Seite (Code-Anfrage) bearbeitet wird
    const previous = inFlight.get(tabId) ?? Promise.resolve();
    const work = previous.then(() => evaluateCandidate(tabId, frameUrl, candidate)).catch((): SetupOutcome => "none");
    const done = work.then(() => undefined);
    inFlight.set(tabId, done);
    done.finally(() => {
        if (inFlight.get(tabId) === done) inFlight.delete(tabId);
    });
    return work;
}

// Auf einer Seite mit neu gefundenem, noch nicht gespeichertem Schlüssel keinen vorhandenen Code eintragen
// (der vorhandene Code gehört zu einem anderen Schlüssel und würde die Einrichtung verfälschen)
export async function isOtpSetupPending(tabId: number, frameUrl: string): Promise<boolean> {
    await restored;
    await inFlight.get(tabId);
    const setup = pending.get(tabId);
    if (!setup || Date.now() - setup.at > MAX_AGE_MS) return false;
    if (FerryURL.fromString(frameUrl)?.domainOrIPAddress !== setup.domain) return false;
    return !(await settleIfStored(tabId, setup));
}

// Jede Plugin-Anfrage bei gesperrter Datenbank stößt in KeePass die Entsperrabfrage an
function databaseOpen() {
    return ferry.store.state.connected && ferry.store.state.KeePassDatabases.length > 0;
}

// Steht der Schlüssel schon in einem Eintrag der Seite? Vergleicht nur Codes: das Plugin liefert den aktuellen
// Code des Eintrags, die Erweiterung berechnet ihn selbst aus dem gefundenen Schlüssel (Secret bleibt hier)
async function isAlreadyStored(url: string, domain: string, tabId: number, uri: string): Promise<boolean> {
    const candidates: { uuid: string; dbFileName: string }[] = [];
    const last = ferry.persistentTabStates.get(tabId)?.lastFilledEntry;
    if (last && sameSite(last.domain, domain)) candidates.push({ uuid: last.uuid, dbFileName: last.dbFileName });
    try {
        const found: Entry[] = (await ferry.rpc.findLogins(url, null, null, null, null, null)) ?? [];
        for (const e of found.slice(0, 10)) {
            if (!candidates.some(c => c.uuid === e.uuid)) candidates.push({ uuid: e.uuid, dbFileName: e.database.fileName });
        }
    } catch (e) {
        diag("hintergrund", "otp einrichtung: suche fehlgeschlagen", { fehler: String(e) });
    }
    let withTotp = 0;
    for (const c of candidates) {
        try {
            const totp = await ferry.rpc.getTotp(c.uuid, c.dbFileName);
            if (totp?.code) withTotp++;
            if (totp?.code && (await totpMatches(uri, totp.code, Date.now()))) {
                diag("hintergrund", "otp einrichtung: schlüssel schon gespeichert", { uuid: c.uuid });
                return true;
            }
        } catch (e) {
            // Eintrag ohne TOTP oder Abfrage fehlgeschlagen: nächster Eintrag
        }
    }
    diag("hintergrund", "otp einrichtung: schlüssel nicht gespeichert", { eintraege: candidates.length, mitOtp: withTotp });
    return false;
}

// Tabs, deren Fund nach dem Entsperren schon in KeePass stand: die Auswahl meldet das statt "nicht gefunden"
const settledAt = new Map<number, number>();
const SETTLED_NOTICE_MS = 60 * 1000;

// Ohne offene Datenbank gemerkten Fund prüfen, sobald sie verfügbar ist; schon gespeichert -> Fund verwerfen
// und den bereits gezeigten Hinweis in der Seite schließen
function settleIfStored(tabId: number, setup: PendingOtpSetup): Promise<boolean> {
    if (!setup.check) {
        if (!setup.unchecked || !databaseOpen()) return Promise.resolve(false);
        setup.check = isAlreadyStored(setup.url, setup.domain, tabId, setup.uri)
            .catch(() => false)
            .then(stored => {
                if (stored && pending.get(tabId) === setup) {
                    pending.delete(tabId);
                    settledAt.set(tabId, Date.now());
                    persistPending();
                    hideNotice(tabId);
                }
                return stored;
            });
    }
    return setup.check;
}

// Datenbank ist verfügbar geworden (Start, Verbinden, Entsperren): offene Funde aller Tabs nachprüfen
export function recheckPendingOtpSetups() {
    for (const tabId of new Set([...pending.keys(), ...inFlight.keys()])) {
        (inFlight.get(tabId) ?? Promise.resolve()).then(() => {
            const setup = pending.get(tabId);
            if (setup) settleIfStored(tabId, setup);
        });
    }
}

async function evaluateCandidate(
    tabId: number,
    frameUrl: string,
    candidate: {
        otpUri?: string;
        otpQrRects?: { x: number; y: number; w: number; h: number }[];
        otpQrImages?: string[];
        viewportWidth?: number;
        thorough?: boolean;
        // Auf Wunsch (Kontextmenü): Hinweis auch für einen schon angebotenen Schlüssel erneut zeigen
        manual?: boolean;
    }
): Promise<SetupOutcome> {
    const domain = FerryURL.fromString(frameUrl)?.domainOrIPAddress;
    if (!domain) return "none";
    await restored;

    let uri: string = null;
    let source: Source = null;
    if (candidate.otpUri) {
        uri = candidate.otpUri;
        source = candidate.manual ? "qr" : "uri";
    } else {
        if (candidate.otpQrImages?.length) uri = await decodeOtpQrFromImages(candidate.otpQrImages, frameUrl, !candidate.thorough);
        if (!uri && candidate.otpQrRects?.length) uri = await decodeOtpQrFromTab(tabId, candidate.otpQrRects, candidate.viewportWidth ?? 0);
        source = "qr";
    }
    if (!uri) return "none";
    const info = parseOtpauth(uri);
    if (!info) return "none";

    // Schlüssel schon in einem Eintrag: kein Hinweis, Code wird normal eingetragen.
    // Gesperrte oder noch nicht verbundene Datenbank (z. B. kurz nach dem Browserstart): nicht anfragen
    // (Entsperrabfrage), Hinweis wie bisher; nachgeprüft wird, sobald die Datenbank verfügbar ist
    const open = databaseOpen();
    if (!open) diag("hintergrund", "otp einrichtung: datenbank nicht verfügbar -> später prüfen");
    if (open && (await isAlreadyStored(frameUrl, domain, tabId, uri))) {
        if (pending.get(tabId)?.uri === uri) {
            pending.delete(tabId);
            persistPending();
        }
        return "stored";
    }

    // Auf dieser Seite schon abgelehnt; ein anderer Schlüssel oder der Weg über das Kontextmenü wird angeboten
    const declined = dismissed.get(tabId);
    if (declined && !candidate.manual && declined.domain === domain && Date.now() - declined.at < MAX_AGE_MS) {
        if (declined.fingerprint === (await secretFingerprint(uri))) return "declined";
    }

    const existing = pending.get(tabId);
    if (existing && existing.domain === domain && Date.now() - existing.at < MAX_AGE_MS) {
        // Derselbe Schlüssel erneut gemeldet (die Seite sucht nach Klicks noch einmal): Karte nicht wieder zeigen,
        // sie wurde für diese Seite schon angeboten (danach weiter über das Popup)
        if (!candidate.manual && (existing.uri === uri || sourceRank[existing.source] > sourceRank[source])) return "offered";
    }
    const documentId: string = (ferry.tabStates.get(tabId)?.framePorts?.get(0)?.sender as any)?.documentId;
    const entry: PendingOtpSetup = { uri, ...info, url: frameUrl, domain, source, at: Date.now(), unchecked: !open, documentId };
    pending.set(tabId, entry);
    dismissed.delete(tabId);
    persistPending();
    showNotice(tabId, entry);
    return "offered";
}

// QR-Code auf Wunsch (Kontextmenü „QR-Code als Zwei-Faktor-Schlüssel übernehmen“): zuerst das angeklickte Bild,
// sonst das ganze sichtbare Tab-Bild wie bei Bitwarden (Bildschirmfoto auf Klick). Ergebnis als Hinweis in der Seite,
// sonst als Systembenachrichtigung
export async function readOtpQrOnRequest(tab: chrome.tabs.Tab, srcUrl?: string): Promise<void> {
    if (tab?.id == null || !tab.url) return;
    let uri: string = null;
    if (srcUrl) uri = await decodeOtpQrFromImages([srcUrl], tab.url);
    if (!uri && tab.active) {
        try {
            uri = await decodeOtpQrFromWholeTab(tab.windowId);
        } catch (e) {
            FerryLog.debug("QR capture failed: " + e);
        }
    }
    diag("hintergrund", "qr auf wunsch geprüft", { bild: !!srcUrl, otpauth: !!uri });
    if (!uri) {
        notifyOtpSetup($STR("ferry_qr_none"));
        return;
    }
    const outcome = await handleOtpSetupCandidate(tab.id, tab.url, { otpUri: uri, manual: true });
    if (outcome === "stored") notifyOtpSetup($STR("ferry_qr_stored"));
    else if (outcome === "none") notifyOtpSetup($STR("ferry_qr_none"));
}

function notifyOtpSetup(message: string) {
    chrome.notifications.create({
        type: "basic",
        iconUrl: chrome.runtime.getURL("/assets/images/128.png"),
        title: "KeePassFerry",
        message
    });
}

// Ganzes sichtbares Tab-Bild nach einem QR-Code durchsuchen; liefert die otpauth-TOTP-URI
async function decodeOtpQrFromWholeTab(windowId: number): Promise<string> {
    const dataUrl = await chrome.tabs.captureVisibleTab(windowId, { format: "png" });
    const bitmap = await createImageBitmap(await (await fetch(dataUrl)).blob());
    try {
        const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
        const context = canvas.getContext("2d", { willReadFrequently: true });
        context.drawImage(bitmap, 0, 0);
        const image = context.getImageData(0, 0, bitmap.width, bitmap.height);
        const result = jsQR(image.data, bitmap.width, bitmap.height, { inversionAttempts: "attemptBoth" });
        return result?.data && /^otpauth:\/\/totp\//i.test(result.data) ? result.data : null;
    } finally {
        bitmap.close();
    }
}

function showNotice(tabId: number, setup: PendingOtpSetup) {
    try {
        ferry.tabStates.get(tabId)?.framePorts?.get(0)?.postMessage({
            action: Action.ShowOtpSetupNotice,
            otpIssuer: setup.issuer || setup.domain
        } as AddonMessage);
    } catch (e) {
        // Seite lädt gerade neu
    }
}

function hideNotice(tabId: number) {
    try {
        ferry.tabStates.get(tabId)?.framePorts?.get(0)?.postMessage({ action: Action.HideOtpSetupNotice } as AddonMessage);
    } catch (e) {
        // Seite lädt gerade neu
    }
}

// Hauptframe verbindet sich: neue Seite oder neu geladen -> Fund verwerfen (die Seite erkennt einen sichtbaren
// QR-Code erneut). Dieselbe Seite (Neustart des Hintergrunds, Port neu verbunden) -> Fund erneut anbieten
export async function offerPendingOtpSetup(tabId: number, url: string, documentId?: string) {
    await restored;
    const declined = dismissed.get(tabId);
    if (declined?.documentId && documentId && declined.documentId !== documentId) {
        dismissed.delete(tabId);
        persistPending();
    }
    const setup = pending.get(tabId);
    if (!setup) return;
    if (setup.documentId && documentId && setup.documentId !== documentId) {
        diag("hintergrund", "otp einrichtung: neue seite -> fund verworfen");
        forgetOtpSetup(tabId);
        return;
    }
    if (Date.now() - setup.at > MAX_AGE_MS) return;
    if (FerryURL.fromString(url)?.domainOrIPAddress !== setup.domain) return;
    if (await settleIfStored(tabId, setup)) return;
    showNotice(tabId, setup);
}

// Fingerabdruck nur des Secrets: QR-Code und Text derselben Seite unterscheiden sich in Aussteller und Konto
async function secretFingerprint(uri: string): Promise<string> {
    const secret = (new URL(uri).searchParams.get("secret") ?? "").replace(/[\s=]/g, "").toUpperCase();
    const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode("otp-setup:" + secret));
    return Array.from(new Uint8Array(digest), b => b.toString(16).padStart(2, "0")).join("");
}

// "Nicht jetzt" im Hinweis der Seite: Fund ganz verwerfen, auch Symbol und Angebot im Popup (#90)
export async function dismissOtpSetup(tabId: number) {
    await restored;
    const setup = pending.get(tabId);
    if (!setup) return;
    const fingerprint = await secretFingerprint(setup.uri);
    if (pending.get(tabId) !== setup) return;
    pending.delete(tabId);
    dismissed.set(tabId, { fingerprint, domain: setup.domain, at: Date.now(), documentId: setup.documentId });
    persistPending();
}

// Für das Symbol in der Leiste: im Tab gefundener, noch nicht gespeicherter Schlüssel, solange
// der Tab auf derselben Domain ist, wie der Hinweis im Popup
export function hasPendingOtpSetup(tabId: number): boolean {
    const setup = pending.get(tabId);
    if (!setup || Date.now() - setup.at > MAX_AGE_MS) return false;
    const tabUrl = ferry.tabStates.get(tabId)?.url;
    return !tabUrl || FerryURL.fromString(tabUrl)?.domainOrIPAddress === setup.domain;
}

export function setOtpSetupViewing(tabId: number, on: boolean) {
    const setup = pending.get(tabId);
    if (setup && !!setup.viewing !== on) {
        setup.viewing = on;
        persistPending();
    }
}

export function otpSetupViewing(tabId: number): boolean {
    return hasPendingOtpSetup(tabId) && !!pending.get(tabId)?.viewing;
}

export function forgetOtpSetup(tabId: number) {
    const known = pending.delete(tabId);
    if (dismissed.delete(tabId) || known) persistPending();
    settledAt.delete(tabId);
    lastQrScan.delete(tabId);
}

// Noch nicht gespeicherter Fund im Tab, solange der Tab auf derselben Domain ist:
// das normale Popup bietet dann die Auswahl erneut an (die Seite muss nichts neu erkennen)
export async function getOtpSetupSummary(tabId: number): Promise<{ issuer: string }> {
    await restored;
    const setup = pending.get(tabId);
    if (!setup || Date.now() - setup.at > MAX_AGE_MS) {
        diag("hintergrund", "otp hinweis im popup: kein fund", { tab: tabId, offen: pending.size, abgelaufen: !!setup });
        return null;
    }
    try {
        const tab = await chrome.tabs.get(tabId);
        if (FerryURL.fromString(tab?.url)?.domainOrIPAddress !== setup.domain) {
            diag("hintergrund", "otp hinweis im popup: andere domain");
            return null;
        }
    } catch (e) {
        return null;
    }
    if (await settleIfStored(tabId, setup)) return null;
    return { issuer: setup.issuer || setup.domain };
}

// Daten für die Popup-Ansicht: Fund (ohne Secret) und vorgeschlagene Einträge
export async function getOtpSetupForPopup(tabId: number) {
    await restored;
    const setup = pending.get(tabId);
    if (!setup && Date.now() - (settledAt.get(tabId) ?? 0) < SETTLED_NOTICE_MS) return { stored: true };
    if (!setup || Date.now() - setup.at > MAX_AGE_MS) return null;

    const candidates: OtpSetupCandidate[] = [];
    const seen = new Set<string>();
    const last = ferry.persistentTabStates.get(tabId)?.lastFilledEntry;
    // Ohne geöffnete Datenbank nicht suchen: das Popup zeigt "KeePass ist gesperrt" und lädt nach dem Entsperren neu
    const locked = !databaseOpen();
    if (!locked) {
        await ferry.waitBrieflyForAllDatabases();
        if (await settleIfStored(tabId, setup)) return { stored: true };
    }
    const found: Entry[] = locked ? [] : (await ferry.rpc.findLogins(setup.url, null, null, null, null, null, true)) ?? [];
    // Nur Einträge, in die der Schlüssel gespeichert werden kann
    const writable = inWritableDatabase(ferry.store.state.KeePassDatabases);
    const targets = found.filter(e => writable({ dbFileName: e.database.fileName }));
    const ordered = last && sameSite(last.domain, setup.domain)
        ? [...targets.filter(e => e.uuid === last.uuid), ...targets.filter(e => e.uuid !== last.uuid)]
        : targets;
    for (const e of ordered.slice(0, 8)) {
        if (seen.has(e.uuid)) continue;
        seen.add(e.uuid);
        const totp = await ferry.rpc.getTotp(e.uuid, e.database.fileName);
        candidates.push({
            uuid: e.uuid,
            dbFileName: e.database.fileName,
            title: e.title,
            username: Entry.getUsernameField(e)?.value ?? "",
            icon: e.icon?.iconImageData ?? "",
            hasTotp: !!totp?.code
        });
    }
    let origin = setup.url;
    try {
        origin = new URL(setup.url).origin + "/";
    } catch (e) {
        // ungültige Adresse: unverändert übernehmen
    }
    return {
        issuer: setup.issuer,
        account: setup.account,
        domain: setup.domain,
        origin,
        locked,
        candidates,
        lastFilledUuid: last && sameSite(last.domain, setup.domain) ? last.uuid : null
    };
}

// Benutzername und Passwort aus dem Bearbeiten-Fenster als Felder für AddLogin: leere weglassen, Benutzername zuerst
// (das erste Feld ist für das Plugin der Benutzername), jedes mit Locator (daraus liest Field.toPluginFieldDTO den Typ)
export function newEntryFields(fields: Partial<Field>[]): Field[] {
    return (fields ?? [])
        .filter(f => (f.value ?? "") !== "")
        .sort((a, b) => Number(a.type === "password") - Number(b.type === "password"))
        .map(f => {
            const type = f.type === "password" ? "password" : "text";
            return new Field({ name: f.name, value: f.value, type, locators: [new Locator({ type })] });
        });
}

// Noch kein Eintrag für die Seite (#54): neuen Eintrag mit Titel, Benutzername und Passwort aus dem Bearbeiten-Fenster
// in der gewählten Gruppe anlegen (Adresse = Ursprung der Seite), dann den Schlüssel hineinschreiben wie bei einem
// gewählten Eintrag. Erst "Speichern" im Fenster ruft das auf; Abbrechen hinterlässt nichts.
export async function createOtpEntry(
    tabId: number,
    title: string,
    fields: Partial<Field>[],
    dbFileName: string,
    groupUuid: string
): Promise<{ uuid: string; dbFileName: string }> {
    await restored;
    const setup = pending.get(tabId);
    const db = ferry.store.state.KeePassDatabases.find(d => d.fileName === dbFileName && !d.readOnly);
    if (!setup || !db) return null;
    let origin = setup.url;
    try {
        origin = new URL(setup.url).origin + "/";
    } catch (e) {
        // ungültige Adresse: unverändert übernehmen
    }
    const created = await ferry.rpc.addLogin(
        new Entry({
            title: (title ?? "").trim() || setup.issuer || setup.domain,
            URLs: [origin],
            fields: newEntryFields(fields)
        }),
        groupUuid || null,
        db.fileName
    );
    if (!created) return null;
    const target = { uuid: created.uuid, dbFileName: created.database?.fileName ?? db.fileName };
    const result = await applyOtpSetup(tabId, target.uuid, target.dbFileName, false);
    await ferry.refreshAfterEntryChange();
    return result.status === "ok" ? target : null;
}

// Schlüssel in den gewählten Eintrag schreiben; bei Erfolg den ersten Code in die Seite eintragen
export async function applyOtpSetup(tabId: number, uuid: string, dbFileName: string, overwrite: boolean) {
    await restored;
    const setup = pending.get(tabId);
    if (!setup) return { status: "nothing" };
    const result = await ferry.rpc.setTotp(uuid, dbFileName, setup.uri, overwrite);
    if (result?.status === "ok") {
        forgetOtpSetup(tabId);
        // Gewählter Eintrag gilt ab jetzt als benutzt: weitere Code-Anfragen dieser Seite nehmen genau ihn
        if (!ferry.persistentTabStates.get(tabId)) ferry.persistentTabStates.set(tabId, { items: [] });
        ferry.persistentTabStates.get(tabId).lastFilledEntry = { uuid, dbFileName, domain: setup.domain, at: Date.now() };
        const totp = await ferry.rpc.getTotp(uuid, dbFileName);
        const code = totp?.code ?? result.code;
        if (code) {
            // Lädt die Seite nach dem Absenden neu (z. B. "ungültig"), denselben Code nicht noch einmal von selbst eintragen
            await rememberAutoFill(tabId, setup.domain, code);
            // Nur an die Website der Einrichtung, nicht an andere eingebettete Seiten oder Bereiche in einer Sandbox
            ferry.tabStates.get(tabId)?.framePorts?.forEach((port, frameId) => {
                if (ferry.foreignEmbeddingOf(tabId, frameId)?.sandboxed || !sameSite(siteName(port.sender?.url), setup.domain)) return;
                try {
                    // Mit Restzeit, damit am Feld der Gültigkeitsring startet
                    port.postMessage({
                        action: Action.FillOtp,
                        otpCode: code,
                        otpRemaining: totp?.code ? totp.remainingSeconds : undefined,
                        otpPeriod: totp?.code ? totp.period || 30 : undefined
                    } as AddonMessage);
                } catch (e) {
                    // Frame ist weg
                }
            });
        }
    }
    return { status: result?.status ?? "error" };
}
