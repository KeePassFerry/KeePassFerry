import { timeWork } from "./pageLoad";
import { Port } from "../common/port";
import { Action } from "../common/Action";
import type { AddonMessage } from "../common/AddonMessage";
import { findInputsInOpenShadowRoots } from "./shadowDom";
import { isVisible } from "./visibility";
import { FerryFieldIcon } from "./ferryFieldIcon";
import { FloatingFieldIcons } from "./FloatingFieldIcons";
import { pageDiag } from "./ferryDiagPage";
import { configManager } from "../common/ConfigManager";
import { pageCodeChannel } from "./codeChannel";

/*
OtpFields.ts erkennt Eingabefelder für Einmalcodes (TOTP) und füllt den Code ein,
den der Hintergrund vom KeePass-Plugin holt. Das Secret bleibt in KeePass.

Erkannt werden:
- ein Feld mit autocomplete="one-time-code" oder typischen Namen/Beschriftungen (otp, 2fa, Bestätigungscode …)
- das einzige Feld (maxlength 6 bis 8) eines Formulars, dessen ID, Name oder Klasse eine Zwei-Faktor-Abfrage nennt
- 6 bis 8 aufeinanderfolgende Einzelziffernfelder (maxlength=1)
Felder, deren Beschriftung auf SMS oder E-Mail hindeutet, werden ausgelassen (dort passt kein TOTP-Code).
*/

const OTP_HINT =
    // eslint-disable-next-line @stylistic/max-len
    /(one[-_ ]?time|totp|(?<![a-z])(otp|otc|2fa|mfa)(?![a-z])|oath[-_ ]?token|two[-_ ]?factor|2[-_ ]?step|zwei[-_ ]?faktor|einmal[-_ ]?(code|(pass|kenn)wort)|((best(ä|ae)tigungs|sicherheits)|(verif(y|ication)|security|auth(entication)?|otp|mfa|app)[-_ ]?)code|authenticator)/i;
// Kein TOTP: SMS/E-Mail/Telefon, Captcha, Wiederherstellungs- und Backup-Codes
const NOT_TOTP_HINT =
    /(\bsms\b|e-?mail|text message|textnachricht|\bphone\b|telefonnummer|handynummer|captcha|recovery|backup|wiederherstellung|sicherungscode|notfallcode)/i;
const TEXT_TYPES = ["text", "tel", "number", ""];

// Allgemeine Feldnamen, die erst zusammen mit einem Zwei-Faktor-Kontext der Seite als OTP-Feld gelten
const WEAK_HINT = /(?<![a-z])(code|pin|token)(?![a-z])/i;
// Zwei-Faktor-Kontext im sichtbaren Text der Seite (Überschrift, Erklärung)
const PAGE_2FA_CONTEXT =
    /(authenticator|authentifizierungs[-\s]?app|zwei[-\s]?(faktor|schritt)|two[-\s]?(factor|step)|2[-\s]?step|\b2fa\b|\bmfa\b|einmal[-\s]?(kennwort|passwort|code)|one[-\s]?time[-\s]?(code|password|passcode)|\botp\b|\btotp\b)/i;

let pageContextCache: { at: number; value: boolean } = null;
export function pageHas2faContext(): boolean {
    if (pageContextCache && Date.now() - pageContextCache.at < 1500) return pageContextCache.value;
    const text = (document.body?.innerText ?? "").slice(0, 50000);
    const value = PAGE_2FA_CONTEXT.test(text) || PAGE_2FA_CONTEXT.test(document.title ?? "");
    pageContextCache = { at: Date.now(), value };
    return value;
}

export function isOtpField(el: HTMLInputElement): boolean {
    if (!(el instanceof HTMLInputElement)) return false;
    const type = (el.getAttribute("type") ?? "").toLowerCase();
    // Manche Seiten bauen das Codefeld als Passwortfeld (Sharekhan: type=password name=totp): dann zählen nur eindeutige
    // Hinweise, sonst bekäme es das Passwort
    const passwordType = type === "password";
    if (!TEXT_TYPES.includes(type) && !passwordType) return false;
    const hints = hintText(el);
    if (NOT_TOTP_HINT.test(hints)) return false;
    if ((el.getAttribute("autocomplete") ?? "").toLowerCase().includes("one-time-code")) return true;
    const max = el.maxLength;
    // Eindeutige Hinweise: Länge egal (manche Seiten erlauben 20+ Zeichen), mindestens 4
    if (OTP_HINT.test(hints)) return max <= 0 || max >= 4;
    if (passwordType) return false;
    // Allgemeiner Name ("Code", "PIN") nur mit Zwei-Faktor-Kontext auf der Seite und passender Länge
    if (WEAK_HINT.test(hints) && pageHas2faContext()) return max <= 0 || (max >= 4 && max <= 20);
    return isOnlyFieldOfOtpForm(el);
}

// Feld ohne eigenen Hinweis in einem Formular, das sich selbst als Zwei-Faktor-Abfrage ausweist (WHMCS-Kundenportale:
// name=key in form#frmTwoFactorChallenge). Nur das einzige Eingabefeld des Formulars und nur mit der Länge eines Codes
function isOnlyFieldOfOtpForm(el: HTMLInputElement): boolean {
    if (el.maxLength < 6 || el.maxLength > 8 || !el.form) return false;
    // getAttribute: form.id und form.name wären bei gleichnamigen Feldern das Feld
    const formHints = splitWords(["id", "name", "class"].map(a => el.form.getAttribute(a) ?? "").join(" "));
    if (!OTP_HINT.test(formHints) || NOT_TOTP_HINT.test(formHints)) return false;
    const noEntry = ["hidden", "submit", "button", "reset", "image", "checkbox", "radio"];
    return !Array.from(el.form.elements).some(
        e => e !== el && (e instanceof HTMLSelectElement || e instanceof HTMLTextAreaElement || (e instanceof HTMLInputElement && !noEntry.includes(e.type)))
    );
}

// Namen/IDs in Wörter zerlegen, damit Wortgrenzen greifen: "otpCode" → "otp Code", "auth-mfa-otp" → "auth mfa otp"
function splitWords(s: string): string {
    return s.replace(/([a-z])([A-Z])/g, "$1 $2").replace(/[-_.:[\]]+/g, " ");
}

function hintText(el: HTMLInputElement): string {
    return splitWords(rawHintText(el));
}

function rawHintText(el: HTMLInputElement): string {
    const parts = [
        el.name,
        el.id,
        el.placeholder,
        el.getAttribute("aria-label"),
        el.getAttribute("data-testid"),
        el.getAttribute("autocomplete"),
        el.className
    ];
    if (el.labels) for (const label of Array.from(el.labels)) parts.push(label.textContent);
    const labelledBy = el.getAttribute("aria-labelledby");
    if (labelledBy) {
        for (const id of labelledBy.split(/\s+/)) parts.push(document.getElementById(id)?.textContent);
    }
    return parts.filter(Boolean).join(" ");
}

export function isEditable(el: HTMLInputElement): boolean {
    return !el.disabled && !el.readOnly && isVisible(el);
}

export function allInputs(): HTMLInputElement[] {
    return [
        ...Array.from(document.querySelectorAll("input")),
        ...findInputsInOpenShadowRoots(document.body)
    ].filter(el => el instanceof HTMLInputElement) as HTMLInputElement[];
}

// Merkmale eines Felds für das Diagnoseprotokoll (ohne Inhalt) und die Entscheidung der Erkennung
function describeInput(el: HTMLInputElement) {
    const hints = hintText(el);
    return {
        name: el.name,
        id: el.id,
        typ: el.getAttribute("type") ?? "",
        maxlength: el.maxLength,
        autocomplete: el.getAttribute("autocomplete"),
        gefuellt: !!el.value,
        sichtbar: isEditable(el),
        hinweise: hints.slice(0, 160),
        stark: OTP_HINT.test(hints),
        schwach: WEAK_HINT.test(hints),
        ausschluss: (hints.match(NOT_TOTP_HINT) ?? [null])[0],
        ergebnis: isOtpField(el)
    };
}

let lastDiagKey = "";
function diagScan(target: HTMLInputElement[] | null) {
    const inputs = allInputs().filter(el => TEXT_TYPES.includes((el.getAttribute("type") ?? "").toLowerCase()));
    const key = (target ? "T" : "N") + inputs.map(el => el.id + el.name + (el.value ? 1 : 0)).join("|");
    if (key === lastDiagKey) return;
    lastDiagKey = key;
    if (target) {
        pageDiag("otp-feld gefunden", { anzahl: target.length, feld: describeInput(target[0]) });
    } else if (inputs.length > 0 && pageHas2faContext()) {
        pageDiag("kein otp-feld trotz 2fa-text", { felder: inputs.slice(0, 10).map(describeInput) });
    }
}

// Liefert entweder ein einzelnes Feld oder eine Gruppe von Einzelziffernfeldern.
// allowFilled: auch schon ausgefüllte Felder (Knopf "in die Seite eintragen" im Popup)
export function findOtpTarget(allowFilled = false): HTMLInputElement[] | null {
    const empty = (el: HTMLInputElement) => allowFilled || !el.value;
    const inputs = allInputs().filter(isEditable);

    // Mehrere Felder mit OTP-Hinweis (z. B. "twoFaCode1" … "twoFaCode6"): je Feld eine Ziffer
    // (wie Bitwarden: Anzahl der Felder = Codelänge; das prüft fill())
    const hinted = inputs.filter(el => isOtpField(el) && el.maxLength !== 1);
    if (hinted.length >= 6 && hinted.length <= 8 && hinted.every(empty)) return hinted;

    // Einzelziffernfelder: maxlength=1 oder schmales Feld ohne Längenangabe (z. B. type=number),
    // 6 bis 8 Stück direkt hintereinander (kein anderes sichtbares Feld dazwischen), egal wie tief verschachtelt:
    // UI-Frameworks hüllen jedes Kästchen einzeln ein (MUI bei Autodesk, #48). Vor dem Einzelfeld prüfen,
    // sonst gilt das erste Kästchen als Codefeld
    const isDigitBox = (el: HTMLInputElement) =>
        TEXT_TYPES.includes((el.getAttribute("type") ?? "").toLowerCase()) &&
        (el.maxLength === 1 || (el.maxLength <= 0 && el.offsetWidth > 0 && el.offsetWidth <= 64));
    const rows: HTMLInputElement[][] = [];
    let row: HTMLInputElement[] = [];
    for (const el of inputs) {
        if (isDigitBox(el) && (row.length === 0 || el.getRootNode() === row[0].getRootNode())) {
            row.push(el);
            continue;
        }
        if (row.length) rows.push(row);
        row = isDigitBox(el) ? [el] : [];
    }
    if (row.length) rows.push(row);
    const grouped = new Set<HTMLInputElement>();
    for (const group of rows) {
        if (group.length < 6 || group.length > 8) continue;
        group.forEach(el => grouped.add(el));
        if (NOT_TOTP_HINT.test(group.map(hintText).join(" "))) continue;
        if (group.every(empty)) return group;
    }

    const single = inputs.find(el => !grouped.has(el) && isOtpField(el) && el.maxLength !== 1 && empty(el));
    return single ? [single] : null;
}

const OTPAUTH_RE = /otpauth:\/\/totp\/[^\s"'<>]+/i;
const SETUP_SCAN_INTERVAL_MS = 2000;
// otpauth-Link zum Antippen: gezielte Suche, auf jeder Seite
function findOtpauthLink(): string {
    const link = document.querySelector("a[href^='otpauth:' i]") as HTMLAnchorElement;
    return link && OTPAUTH_RE.test(link.href) ? link.href.match(OTPAUTH_RE)[0] : null;
}

// otpauth-URI irgendwo im Dokument (Attribut, Skript): liest die ganze Seite, nur bei Zwei-Faktor-Kontext
function findOtpauthInDocument(): string {
    const html = document.documentElement.outerHTML.slice(0, 2000000).replace(/&amp;/g, "&");
    const m = html.match(OTPAUTH_RE);
    return m ? m[0] : null;
}

export interface QrRect {
    x: number;
    y: number;
    w: number;
    h: number;
}

// Für „Seite für Diagnose erfassen“: was die Erkennung einer Zwei-Faktor-Einrichtung hier sieht.
// Nie Bildadressen oder Inhalte (eine QR-Adresse kann den Schlüssel enthalten), nur Art, Größe und Lage
export function otpSetupDiagnostics() {
    const kind = (el: HTMLElement) => {
        if (el instanceof HTMLCanvasElement) return "canvas";
        if (!(el instanceof HTMLImageElement)) return "svg";
        const src = el.currentSrc || el.src;
        return "img-" + (/^https:/i.test(src) ? "https" : /^data:/i.test(src) ? "daten" : /^blob:/i.test(src) ? "blob" : "andere");
    };
    return {
        codefeld: !!findOtpTarget(true),
        otpauthLink: !!findOtpauthLink(),
        bilderGesamt: document.querySelectorAll("img, canvas, svg").length,
        kandidaten: qrCandidateElements(false).map(el => {
            const r = el.getBoundingClientRect();
            return {
                art: kind(el),
                element: el.tagName.toLowerCase() + (el.id ? "#" + el.id : "") + (el.getAttribute("class") ? "." + el.getAttribute("class").trim().split(/\s+/).slice(0, 3).join(".") : ""),
                pos: [r.left, r.top, r.width, r.height].map(Math.round).join(",")
            };
        })
    };
}

// Sichtbare, annähernd quadratische Bilder/Canvas/SVG als mögliche QR-Codes (Viewport-Koordinaten in CSS-Pixeln).
// Welche davon wirklich OTP-QR-Codes sind, entscheidet erst der Inhalt (otpauth://totp/...) nach dem Dekodieren.
function qrCandidateElements(inViewportOnly: boolean): HTMLElement[] {
    const found: HTMLElement[] = [];
    const nodes = Array.from(document.querySelectorAll("img, canvas, svg")) as HTMLElement[];
    for (const el of nodes) {
        if (el instanceof HTMLImageElement && !el.complete) continue;
        const r = el.getBoundingClientRect();
        if (r.width < 80 || r.width > 800 || r.height < 80) continue;
        if (Math.abs(r.width - r.height) / r.width > 0.15) continue;
        if (inViewportOnly && (r.bottom <= 0 || r.top >= window.innerHeight || r.right <= 0 || r.left >= window.innerWidth)) continue;
        if (!isVisible(el)) continue;
        // Verschachtelte SVG-Teile nicht doppelt melden
        if (el instanceof SVGElement && el.ownerSVGElement) continue;
        found.push(el);
        if (found.length >= 8) break;
    }
    return found;
}

function qrCandidateRects(): QrRect[] {
    return qrCandidateElements(true).map(el => {
        const r = el.getBoundingClientRect();
        return { x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) };
    });
}

// Bildinhalt als PNG-Daten-URL mit weißem Rand (Ruhezone für den QR-Dekoder); wirft bei fremden Bildern ohne CORS
async function elementToDataUrl(el: HTMLElement): Promise<string> {
    let source: CanvasImageSource;
    let w = 0;
    let h = 0;
    if (el instanceof HTMLCanvasElement) {
        source = el;
        w = el.width;
        h = el.height;
    } else if (el instanceof HTMLImageElement) {
        source = el;
        w = el.naturalWidth;
        h = el.naturalHeight;
    } else if (el instanceof SVGSVGElement) {
        const r = el.getBoundingClientRect();
        const img = new Image();
        img.src = "data:image/svg+xml;charset=utf-8," + encodeURIComponent(new XMLSerializer().serializeToString(el));
        await img.decode();
        source = img;
        w = Math.round(r.width) * 2;
        h = Math.round(r.height) * 2;
    }
    if (!source || !w || !h) return null;
    const scale = Math.min(1, 1024 / Math.max(w, h));
    const dw = Math.round(w * scale);
    const dh = Math.round(h * scale);
    const pad = Math.round(Math.max(dw, dh) * 0.1);
    const canvas = document.createElement("canvas");
    canvas.width = dw + 2 * pad;
    canvas.height = dh + 2 * pad;
    const context = canvas.getContext("2d");
    context.fillStyle = "#fff";
    context.fillRect(0, 0, canvas.width, canvas.height);
    context.drawImage(source, pad, pad, dw, dh);
    return canvas.toDataURL("image/png");
}

// QR-Kandidaten als Bilddaten (auch in iframes, deren Lage im Bildschirmfoto unbekannt ist).
// Nicht auslesbare fremde Bilder gehen als Adresse an den Hintergrund, der sie selbst lädt.
// Schon geprüfte Elemente mit unveränderter Quelle werden übersprungen.
async function qrCandidateImages(seen: WeakMap<Element, string>): Promise<string[]> {
    const images: string[] = [];
    for (const el of qrCandidateElements(false)) {
        const signature = el instanceof HTMLImageElement ? el.currentSrc : el instanceof HTMLCanvasElement ? `${el.width}x${el.height}` : el.outerHTML.length.toString();
        if (seen.get(el) === signature && !(el instanceof HTMLCanvasElement)) continue;
        seen.set(el, signature);
        // Rasterbilder mit Adresse lädt der Hintergrund selbst (keine Kopie im Tab). Canvas, SVG (auch als <img>,
        // der Hintergrund kann SVG nicht dekodieren) und blob:-Bilder im Tab kopieren
        const src = el instanceof HTMLImageElement ? el.currentSrc || el.src : "";
        const svgImage = /^data:image\/svg/i.test(src) || /^https:[^?#]*\.svgz?([?#]|$)/i.test(src);
        if (/^(https:|data:image\/)/i.test(src) && !svgImage) {
            images.push(src);
        } else {
            try {
                const data = await elementToDataUrl(el);
                if (data) images.push(data);
            } catch (e) {
                // fremdes Bild ohne CORS: Adresse versuchen, sonst nur über das Bildschirmfoto
                if (/^https:/i.test(src)) images.push(src);
            }
        }
        if (images.length >= 4) break;
    }
    return images;
}

// Von KeePassFerry eingetragene Werte außerhalb des Anmelde-Ausfüllens (Einmalcode, Popup, Kontextmenü), für die
// Seiten-Analyse: nur die Art, der Wert dient nur dem Vergleich und landet nie im Protokoll
const kpfFilled = new WeakMap<HTMLElement, { value: string; how: string }>();

export function markKpfFilled(el: HTMLElement, value: string, how: string) {
    kpfFilled.set(el, { value, how });
}

// Art des Eintrags, wenn der aktuelle Wert noch der von KeePassFerry eingetragene ist
export function kpfFilledHow(el: HTMLInputElement): string {
    const filled = kpfFilled.get(el);
    return filled && el.value && filled.value === el.value ? filled.how : null;
}

export function setValue(el: HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement, value: string, how = "popup") {
    markKpfFilled(el as HTMLInputElement, value, how);
    el.focus();
    // Über den nativen Setter des jeweiligen Elementtyps, damit React/Vue die Änderung mitbekommen
    const proto =
        el instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : el instanceof HTMLSelectElement ? HTMLSelectElement.prototype : HTMLInputElement.prototype;
    const setter = Object.getOwnPropertyDescriptor(proto, "value")?.set;
    if (setter) setter.call(el, value);
    else el.value = value;
    el.dispatchEvent(new Event("input", { bubbles: true }));
    el.dispatchEvent(new Event("change", { bubbles: true }));
}

export class OtpFields {
    // onCodeRequested: z. B. um bei gesperrter DB auf das Entsperren zu warten; isLocked: Datenbank gesperrt
    // isListOpen: Liste am Feld offen, dann kein Tooltip am Symbol
    constructor(
        private onCodeRequested: () => void = () => undefined,
        private isLocked: () => boolean = () => false,
        isListOpen: () => boolean = () => false
    ) {
        this.icons.tipsBlocked = isListOpen;
    }

    private target: HTMLInputElement[] = null;
    private requestedFor: HTMLInputElement = null;
    private scanTimer: number = null;

    // Sucht nach einem OTP-Feld und fordert einmal pro Feld einen Code an
    public scanSoon() {
        if (this.scanTimer !== null) return;
        this.scanTimer = window.setTimeout(() => {
            this.scanTimer = null;
            this.scan();
        }, 300);
    }

    private setupReported = new Set<string>();
    private qrImagesSeen = new WeakMap<Element, string>();
    private observer: MutationObserver = null;
    private onImageLoad = (e: Event) => {
        if (e.target instanceof HTMLImageElement) this.scanSoon();
    };

    // Nachgeladene QR-Codes und erst später sichtbare Codefelder erkennen (viele Seiten zeigen sie erst nach einem Klick)
    public observe() {
        if (this.observer || !document.body) return;
        this.observer = new MutationObserver(mutations => {
            for (const m of mutations) {
                if (m.type === "attributes") {
                    this.scanSoon();
                    return;
                }
                for (const node of Array.from(m.addedNodes)) {
                    if (node.nodeType !== Node.ELEMENT_NODE) continue;
                    const el = node as Element;
                    if (el.matches?.("img, canvas, svg, input, a") || el.querySelector?.("img, canvas, svg, input, a")) {
                        this.scanSoon();
                        return;
                    }
                }
            }
        });
        // open/hidden: Codefeld erscheint erst beim Aufklappen (<details>, <dialog>) oder Einblenden, z. B. "App entfernen"
        this.observer.observe(document.body, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["src", "href", "open", "hidden"]
        });
        document.addEventListener("load", this.onImageLoad, true);
        // Aufklappen per Klasse oder Stil (z. B. Amazon: Option "Authentifizierungs-App" wählen) meldet der Observer
        // nicht: nach Klicks und Änderungen erneut suchen, einmal sofort und einmal nach der Aufklapp-Animation
        document.addEventListener("click", this.onInteraction, true);
        document.addEventListener("change", this.onInteraction, true);
    }

    private onInteraction = () => {
        this.scanSoon();
        window.setTimeout(() => this.scanSoon(), 800);
    };

    private scan() {
        // Nach dem Entsperren auch ein ausgefülltes Codefeld: Symbol wie an den Anmeldefeldern wieder zeigen
        const target = findOtpTarget() ?? (this.includeFilled ? findOtpTarget(true) : null);
        this.includeFilled = false;
        // Codefeld wieder ausgeblendet (z. B. "Abbrechen"): beim nächsten Einblenden gilt es als neues Codefeld
        if (this.requestedFor && !isVisible(this.requestedFor)) this.requestedFor = null;
        // Neues Codefeld: Einrichtung ohne Wartezeit suchen, denn die Code-Anfrage unten wartet auf das Ergebnis
        const newTarget = !!target && this.requestedFor !== target[0];
        const setupReported = timeWork("zwei-faktor einrichtung", () => this.scanSetup(newTarget));
        diagScan(target);
        if (!target) return;
        if (this.requestedFor === target[0] && document.contains(target[0])) return;
        this.target = target;
        this.requestedFor = target[0];
        // Gesperrt: auch ein erst später erschienenes Codefeld bekommt gleich das Gesperrt-Symbol, wie die Anmeldefelder
        if (this.isLocked()) {
            this.showIcon(target);
            this.onLocked();
        }
        // Einstellung "Einmalcodes automatisch eintragen" aus, oder der Code kommt laut Seite per SMS/E-Mail:
        // nur das Symbol zeigen, ein Klick holt den App-Code
        const channel = pageCodeChannel();
        pageDiag("codefeld herkunft", { herkunft: channel });
        // Steht noch der von KeePassFerry eingetragene Code im Feld, wird er durch den aktuellen ersetzt
        this.renewOwnCode = this.hasOwnCode(target);
        if (!this.renewOwnCode && (configManager.current.ferryAutoFillOtp === false || channel === "other")) {
            setupReported.finally(() => {
                this.showIcon(target);
                this.onCodeRequested();
            });
            return;
        }
        // Erst nach der Einrichtungsmeldung (QR-Auslesen ist asynchron) nach einem Code fragen,
        // sonst trägt der Hintergrund auf einer Einrichtungsseite den Code eines anderen Schlüssels ein
        setupReported.finally(() => {
            Port.postMessage({ action: Action.RequestOtp, url: window.location.href } as AddonMessage);
            this.onCodeRequested();
        });
    }

    private lastSetupScan = 0;
    private setupRetryTimer: number = null;
    private lastThorough: boolean = null;

    // Hinweise auf eine Zwei-Faktor-Einrichtung melden (je Art einmal pro Seite).
    // Höchstens alle SETUP_SCAN_INTERVAL_MS (außer mit now); eine dazwischen fallende Suche wird danach nachgeholt
    private scanSetup(now = false): Promise<void> {
        if (!document.body || configManager.current.ferryDetectOtpSetup === false) return Promise.resolve();
        const wait = this.lastSetupScan + SETUP_SCAN_INTERVAL_MS - Date.now();
        if (wait > 0 && !now) {
            if (this.setupRetryTimer === null) {
                this.setupRetryTimer = window.setTimeout(() => {
                    this.setupRetryTimer = null;
                    this.scanSoon();
                }, wait);
            }
            return Promise.resolve();
        }
        this.lastSetupScan = Date.now();
        const send = (otpSetup: AddonMessage["otpSetup"]) => Port.postMessage({ action: Action.OtpSetupCandidate, otpSetup } as AddonMessage);

        // Codefeld auf der Seite (Einrichtung verlangt fast immer einen Bestätigungscode): gründlicher suchen
        const thorough = !!findOtpTarget(true);

        // 1. otpauth-Link: eindeutig, in jeder Sprache. Im ganzen Quelltext nur mit Codefeld
        const uri = findOtpauthLink() ?? (thorough ? findOtpauthInDocument() : null);
        if (uri) {
            const key = "uri:" + uri;
            if (!this.setupReported.has(key)) {
                this.setupReported.add(key);
                pageDiag("otp-einrichtung als link", {});
                send({ otpUri: uri });
            }
            return Promise.resolve();
        }

        if (thorough !== this.lastThorough) {
            this.lastThorough = thorough;
            pageDiag("otp-einrichtung suche", { codefeld: thorough });
        }

        // 2. QR-Code-Kandidaten (quadratische Bilder, Canvas, SVG): jedes einmal an den Hintergrund, der vor dem
        // Dekodieren prüft, ob es schwarz-weiß wie ein QR-Code ist. Bildschirmfoto-Ausschnitte nur mit Codefeld
        // und nur im Hauptframe; das Foto nimmt der Hintergrund nur, wenn die Bilddaten keinen Schlüssel ergeben
        return qrCandidateImages(this.qrImagesSeen)
            .catch(() => [] as string[])
            .then(found => {
                const rects = thorough && window.top === window ? qrCandidateRects() : [];
                const imagesKey = "img:" + found.map(i => i.length + i.slice(-32)).join(";");
                const rectsKey = "qr:" + rects.map(r => `${r.x},${r.y},${r.w}`).join(";");
                const images = found.length > 0 && !this.setupReported.has(imagesKey) ? found : [];
                const newRects = rects.length > 0 && !this.setupReported.has(rectsKey) ? rects : [];
                if (images.length === 0 && newRects.length === 0) return;
                this.setupReported.add(imagesKey);
                this.setupReported.add(rectsKey);
                if (images.length > 0) {
                    pageDiag("qr kandidaten", {
                        hauptframe: window.top === window,
                        anzahl: images.length,
                        arten: images.map(i => (i.startsWith("data:") ? "daten" : "adresse"))
                    });
                }
                send({ otpQrImages: images, otpQrRects: newRects, viewportWidth: window.innerWidth, thorough });
            });
    }

    // Symbol zeigt gerade "gesperrt"
    private iconLocked = false;

    // Datenbank gesperrt: Zeitkreis anhalten, Symbol bleibt (Klick entsperrt und trägt den aktuellen Code ein).
    // Der Code im Feld bleibt stehen, damit eine laufende Eingabe nicht verloren geht.
    public onLocked() {
        clearInterval(this.countdownTimer);
        this.countdownTimer = null;
        // Noch kein Symbol (Seite bei gesperrter DB geladen): erkanntes Codefeld bekommt das Gesperrt-Symbol
        if (!this.iconField?.isConnected) {
            const target = findOtpTarget(true);
            if (!target) return;
            this.target = target;
            this.showIcon(target);
        }
        const el = this.iconField;
        if (!el?.isConnected) return;
        this.iconLocked = true;
        this.choices = 0;
        this.icons.setLabel(el, $STR("ferry_otp_icon_locked"));
        FerryFieldIcon.lockedIcon().then(image => {
            if (this.iconField === el && this.iconLocked) this.icons.setImage(el, image, FerryFieldIcon.LOCKED_ICON_WIDTH);
        });
    }

    // Nach dem Entsperren erneut nach einem OTP-Feld fragen (vorherige Anfrage lief bei gesperrter DB ins Leere)
    public rescan() {
        this.requestedFor = null;
        const clicked = this.iconClicked && this.iconField?.isConnected ? (this.iconTarget ?? [this.iconField]) : null;
        // Gesperrt-Symbol weg wie an den Anmeldefeldern; das normale kommt mit dem Code wieder. Ohne Code in KeePass
        // (z. B. beim Einrichten) bleibt das Feld ohne Symbol
        if (this.iconLocked) this.removeIcon();
        // Klick aufs Symbol bei gesperrter DB: nach dem Entsperren den Code für dieses Feld holen,
        // auch wenn dort noch ein alter Code steht (normale Suche nimmt nur leere Felder)
        if (clicked) {
            this.target = clicked;
            Port.postMessage({ action: Action.RequestOtp, url: window.location.href, userInitiated: true } as AddonMessage);
            return;
        }
        this.includeFilled = true;
        this.scanSoon();
    }

    // Nächste Suche nimmt auch ausgefüllte Codefelder
    private includeFilled = false;
    // Symbol angeklickt, Code noch nicht da
    private iconClicked = false;
    // Der nächste Code ersetzt den eigenen, solange dieser unverändert im Feld steht
    private renewOwnCode = false;
    // Zuletzt eingetragener Code und wie lange er gilt
    private lastFilled: { code: string; endsAt: number; period: number } = null;

    private hasOwnCode(target: HTMLInputElement[]): boolean {
        return !!this.lastFilled && target.map(el => el.value).join("").replace(/[\s-]/g, "") === this.lastFilled.code;
    }

    // Nichts von selbst eintragen, nur das Symbol (Klick trägt ein): derselbe Code stand hier schon, fremde Einbettung oder
    // unverschlüsselte Seite. Ein abgelaufener Zeitkreis wird wieder zum normalen Symbol
    public showIconOnly() {
        this.forceNextFill = false;
        this.iconClicked = false;
        this.renewOwnCode = false;
        this.choices = 0;
        clearInterval(this.countdownTimer);
        this.countdownTimer = null;
        if (this.iconField?.isConnected) {
            this.icons.setImage(this.iconField, FerryFieldIcon.FERRY_ICON_32, 16);
            this.icons.setLabel(this.iconField, $STR("ferry_otp_icon_label"));
        }
        const target = this.target && document.contains(this.target[0]) ? this.target : findOtpTarget(true);
        if (!target) return;
        this.target = target;
        try {
            this.showIcon(target);
            // Der eingetragene Code gilt noch: Zeitkreis weiterführen
            if (this.hasOwnCode(target)) {
                this.startCountdown(target, this.lastFilled.code, (this.lastFilled.endsAt - Date.now()) / 1000, this.lastFilled.period);
            }
        } catch (e) {
            console.debug("KeePassFerry: OTP icon failed", e);
        }
    }

    // Anzahl der Einträge am Symbol, solange keiner ausgewählt ist
    private choices = 0;

    // Mehrere Einträge mit Einmalcode: Symbol mit Anzahl, ein Klick öffnet die Liste. Gibt das Feld mit dem Symbol zurück
    public showChoices(count: number): HTMLInputElement {
        this.showIconOnly();
        clearInterval(this.countdownTimer);
        this.countdownTimer = null;
        const el = this.iconField;
        if (!el?.isConnected) return null;
        this.icons.hideTip();
        this.icons.setLabel(el, $STR("ferry_otp_icon_choices"));
        this.choices = count;
        if (count > 1) {
            FerryFieldIcon.labelledIcon(count > 9 ? "9+" : String(count)).then(({ image, width }) => {
                if (this.iconField === el && this.choices === count) this.icons.setImage(el, image, width);
            });
        }
        return el;
    }

    // In der Liste ausgewählt: in das Feld mit dem Symbol eintragen, auch wenn dort schon ein Code steht
    public fillPicked(code: string, remaining?: number, period?: number) {
        this.target = this.iconField?.isConnected ? (this.iconTarget ?? [this.iconField]) : findOtpTarget(true);
        if (!this.target) return;
        this.requestedFor = this.target[0];
        this.forceNextFill = true;
        this.fill(code, remaining, period);
    }

    // Für das Popup: hat die Seite ein Codefeld (auch schon ausgefülltes)?
    public hasTarget(): boolean {
        return !!findOtpTarget(true);
    }

    // Knopf "in die Seite eintragen" im Popup: Code eintragen, auch wenn dort schon ein Code steht
    public fillFromPopup(code: string, remaining?: number, period?: number) {
        this.target = findOtpTarget(true);
        if (!this.target) return;
        this.requestedFor = this.target[0];
        this.forceNextFill = true;
        this.fill(code, remaining, period);
    }

    public fill(code: string, remaining?: number, period?: number) {
        if (!this.target || !document.contains(this.target[0])) this.target = findOtpTarget();
        const target = this.target;
        const renew = this.renewOwnCode && !!target && this.hasOwnCode(target);
        const force = this.forceNextFill || renew;
        this.forceNextFill = false;
        this.iconClicked = false;
        this.renewOwnCode = false;
        pageDiag("otp eintragen", {
            feld: target ? describeInput(target[0]) : null,
            gruppe: target?.length ?? 0,
            erneut: force
        });
        if (!target || !code || !target[0].isConnected) return;
        // Einzelziffernfelder: je Feld eine Ziffer, nur wenn die Länge passt
        if (target.length > 1 && code.length !== target.length) return;
        const filled = target.every(el => !el.value) || force;
        // Derselbe Code steht schon da: nicht noch einmal eintragen, nur Symbol und Zeitkreis
        if (filled && !(renew && this.lastFilled.code === code)) {
            if (target.length === 1) setValue(target[0], code, "code");
            else target.forEach((el, i) => setValue(el, code[i], "code"));
            this.autoFilled = force ? null : { target, code };
        }
        if (filled) this.lastFilled = { code, endsAt: Date.now() + (remaining ?? 0) * 1000, period };
        // Symbol und Zeitkreis sind Zusatz: ein Fehler dort darf das Eintragen nicht verhindern
        try {
            if (this.choices > 0) this.showIconOnly();
            this.showIcon(target);
            if (filled) this.startCountdown(target, code, remaining, period);
        } catch (e) {
            console.debug("KeePassFerry: OTP icon failed", e);
        }
    }

    // Von selbst eingetragener Code (nicht auf Klick)
    private autoFilled: { target: HTMLInputElement[]; code: string } = null;

    // QR-Code erst nach dem Eintragen erkannt (z. B. Bild lädt später): der Code gehört zu einem anderen Schlüssel und
    // kommt wieder raus, solange er unverändert im Feld steht
    public withdrawAutoFilled() {
        const filled = this.autoFilled;
        this.autoFilled = null;
        if (!filled || filled.target.map(el => el.value).join("") !== filled.code) return;
        pageDiag("otp zurückgenommen", { gruppe: filled.target.length });
        clearInterval(this.countdownTimer);
        this.countdownTimer = null;
        filled.target.forEach(el => setValue(el, "", "code"));
        if (this.iconField?.isConnected) {
            this.icons.setImage(this.iconField, FerryFieldIcon.FERRY_ICON_32, 16);
            this.icons.setLabel(this.iconField, $STR("ferry_otp_icon_label"));
        }
    }

    // KeePassFerry-Symbol am Codefeld (schwebend wie bei Benutzer-/Passwortfeldern), sobald ein Einmalcode vorliegt.
    // Bei Einzelziffernfeldern rechts neben dem letzten Feld. Klick auf das Symbol trägt den aktuellen Code (neu) ein.
    private forceNextFill = false;
    private iconField: HTMLInputElement = null;
    private iconTarget: HTMLInputElement[] = null;
    private icons = new FloatingFieldIcons();

    // Symbol vom Codefeld nehmen, z. B. wenn KeePass beendet wurde
    public removeIcon() {
        if (this.iconField) this.icons.remove(this.iconField);
        this.iconField = null;
        this.iconTarget = null;
        this.iconLocked = false;
        this.choices = 0;
    }

    private showIcon(target: HTMLInputElement[]) {
        if (configManager.current.ferryShowFieldIcons === false) return;
        // Neben das Feld: bei Einzelziffernfeldern und bei einem durchsichtigen Feld über gezeichneten Kästchen
        // (sonst läge das Symbol über der letzten Ziffer)
        const outside = target.length > 1 || Number(getComputedStyle(target[0]).opacity) === 0;
        const el = target[target.length - 1];
        this.iconTarget = target;
        if (this.iconField === el || (!outside && el.offsetWidth < 60)) return;
        if (this.iconField) this.icons.remove(this.iconField);
        this.iconField = el;
        this.icons.add(el, {
            image: FerryFieldIcon.FERRY_ICON_32,
            width: 16,
            label: $STR("ferry_otp_icon_label"),
            outside,
            onClick: () => {
                this.forceNextFill = true;
                this.iconClicked = true;
                Port.postMessage({ action: Action.RequestOtp, url: window.location.href, userInitiated: true } as AddonMessage);
                this.onCodeRequested();
            }
        });
    }

    // Gültigkeit des eingetragenen Codes als Kreis neben dem Symbol (grün, ab 10 s orange, ab 5 s rot).
    // Läuft der Code ab, während er noch unverändert im Feld steht, wird der neue Code eingetragen.
    private countdownTimer: number = null;
    private keyImage: HTMLImageElement = null;

    private startCountdown(target: HTMLInputElement[], code: string, remaining: number, period: number) {
        clearInterval(this.countdownTimer);
        if (!(remaining > 0) || !(period > 0)) return;
        const el = this.iconField;
        // Manche Seiten gliedern den Code ("123 456")
        const stillThere = () => target.map(f => f.value).join("").replace(/[\s-]/g, "") === code;
        const endsAt = Date.now() + remaining * 1000;
        const tick = () => {
            if (!el?.isConnected || this.iconField !== el) {
                clearInterval(this.countdownTimer);
                return;
            }
            // Feld geleert oder geändert: der Zeitkreis gehört zu keinem Code mehr, normales Symbol
            if (!stillThere()) {
                clearInterval(this.countdownTimer);
                this.icons.setImage(el, FerryFieldIcon.FERRY_ICON_32, 16);
                this.icons.setLabel(el, $STR("ferry_otp_icon_label"));
                return;
            }
            const left = Math.max(0, (endsAt - Date.now()) / 1000);
            if (left <= 0) {
                clearInterval(this.countdownTimer);
                this.renewOwnCode = true;
                Port.postMessage({ action: Action.RequestOtp, url: window.location.href } as AddonMessage);
                return;
            }
            this.drawCountdown(el, left / period, left);
            this.icons.setLabel(el, $STRF("ferry_otp_icon_remaining", [String(Math.ceil(left))]));
        };
        tick();
        this.countdownTimer = window.setInterval(tick, 1000);
    }

    private drawCountdown(el: HTMLInputElement, fraction: number, secondsLeft: number) {
        const draw = () => {
            const canvas = document.createElement("canvas");
            canvas.width = 66;
            canvas.height = 32;
            const ctx = canvas.getContext("2d");
            ctx.drawImage(this.keyImage, 0, 0, 32, 32);
            const cx = 50;
            const cy = 16;
            const r = 11;
            ctx.lineWidth = 5;
            ctx.strokeStyle = "rgba(148, 163, 184, 0.35)";
            ctx.beginPath();
            ctx.arc(cx, cy, r, 0, Math.PI * 2);
            ctx.stroke();
            ctx.strokeStyle = secondsLeft <= 5 ? "#dc2626" : secondsLeft <= 10 ? "#d97706" : "#16a34a";
            ctx.beginPath();
            ctx.arc(cx, cy, r, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * Math.max(0, Math.min(1, fraction)));
            ctx.stroke();
            this.icons.setImage(el, canvas.toDataURL(), 33);
        };
        if (this.keyImage?.complete) {
            draw();
            return;
        }
        this.keyImage = new Image();
        this.keyImage.onload = draw;
        this.keyImage.src = FerryFieldIcon.FERRY_ICON_32;
    }

    public reset() {
        clearTimeout(this.scanTimer);
        this.scanTimer = null;
        this.target = null;
        this.requestedFor = null;
        this.autoFilled = null;
        this.lastFilled = null;
        this.includeFilled = false;
        this.iconClicked = false;
        this.renewOwnCode = false;
        this.setupReported.clear();
        clearInterval(this.countdownTimer);
        this.icons.clear();
        this.iconLocked = false;
        this.choices = 0;
        this.iconField = null;
        this.iconTarget = null;
        this.observer?.disconnect();
        this.observer = null;
        document.removeEventListener("load", this.onImageLoad, true);
        document.removeEventListener("click", this.onInteraction, true);
        document.removeEventListener("change", this.onInteraction, true);
    }
}
