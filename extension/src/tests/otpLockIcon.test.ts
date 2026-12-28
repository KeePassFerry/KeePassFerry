// @vitest-environment jsdom
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

/*
Symbol am Codefeld beim Sperren und Entsperren: Das Schloss verschwindet auch dann, wenn KeePass für die Seite keinen Code
hat (Einrichtung einer Authenticator-App)
*/

const posted: any[] = [];
const LOCK = "data:image/png;base64,TE9DSw==";
vi.mock("../common/port", () => ({ Port: { postMessage: (m: any) => posted.push(m) } }));
vi.mock("../common/ConfigManager", () => ({ configManager: { current: {} } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));
vi.mock("../page/visibility", () => ({ isVisible: (el: HTMLElement) => !el.closest("[hidden]"), isOffPage: () => false }));

import { OtpFields } from "../page/OtpFields";
import { FerryFieldIcon } from "../page/ferryFieldIcon";
import { Action } from "../common/Action";

beforeAll(() => {
    (globalThis as any).$STR = (key: string) => key;
    (globalThis as any).ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
    (document as any).elementFromPoint = () => document.querySelector("input");
    (document as any).elementsFromPoint = () => [document.querySelector("input")];
    (globalThis as any).$STRF = (key: string) => key;
    Object.defineProperty(HTMLElement.prototype, "offsetWidth", { configurable: true, get: () => 200 });
    Object.defineProperty(HTMLElement.prototype, "offsetHeight", { configurable: true, get: () => 32 });
    HTMLElement.prototype.getBoundingClientRect = () => ({ left: 10, top: 10, right: 210, bottom: 42, width: 200, height: 32, x: 10, y: 10, toJSON: () => ({}) });
});

let otp: OtpFields;
let field: HTMLInputElement;
const icon = () => (otp as any).icons.icons.get(field) as { img: HTMLImageElement; button: HTMLElement };
const requests = () => posted.filter(m => m.action === Action.RequestOtp);

beforeEach(() => {
    posted.length = 0;
    vi.spyOn(FerryFieldIcon, "lockedIcon").mockResolvedValue(LOCK);
    vi.useFakeTimers();
    document.body.innerHTML = "<form><input name=\"code\" autocomplete=\"one-time-code\"></form>";
    field = document.querySelector("input");
    otp = new OtpFields();
});
afterEach(() => {
    otp.reset();
    vi.useRealTimers();
    vi.restoreAllMocks();
});

describe("Schloss am Codefeld", () => {
    it("verschwindet nach dem Entsperren, auch ohne Code in KeePass", async () => {
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        expect(icon().img.src).toBe(LOCK);
        otp.rescan();
        await vi.advanceTimersByTimeAsync(400);
        expect(icon()).toBeUndefined();
        expect(requests()).toHaveLength(1);
    });

    it("nach Klick auf das Schloss: Code wird geholt und eingetragen, normales Symbol", async () => {
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        icon().button.click();
        otp.rescan();
        expect(icon()).toBeUndefined();
        expect(requests().at(-1).userInitiated).toBe(true);
        otp.fill("123456");
        expect(field.value).toBe("123456");
        expect(icon().img.src).not.toBe(LOCK);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_label");
    });

    it("erscheint auch an einem Codefeld, das erst später auf die Seite kommt", async () => {
        document.body.innerHTML = "";
        let locked = true;
        const waiting = vi.fn();
        otp = new OtpFields(waiting, () => locked);
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        document.body.innerHTML = "<form><input name=\"code\" autocomplete=\"one-time-code\"></form>";
        field = document.querySelector("input");
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        expect(icon().img.src).toBe(LOCK);
        expect(waiting).toHaveBeenCalled();
        locked = false;
        otp.rescan();
        await vi.advanceTimersByTimeAsync(400);
        expect(icon()).toBeUndefined();
    });

    it("verschwindet, wenn KeePass beendet wird, und kommt beim nächsten Sperren wieder", async () => {
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        otp.removeIcon();
        expect(icon()).toBeUndefined();
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        expect(icon().img.src).toBe(LOCK);
    });

    it("mehrere Einträge: Symbol mit Anzahl; Auswahl überschreibt einen vorhandenen Code, danach normales Symbol", async () => {
        const COUNT = "data:image/png;base64,WldFSQ==";
        vi.spyOn(FerryFieldIcon, "labelledIcon").mockResolvedValue({ image: COUNT, width: 29 });
        expect(otp.showChoices(2)).toBe(field);
        await vi.advanceTimersByTimeAsync(0);
        expect(FerryFieldIcon.labelledIcon).toHaveBeenCalledWith("2");
        expect(icon().img.src).toBe(COUNT);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_choices");
        icon().button.click();
        expect(requests().at(-1).userInitiated).toBe(true);
        field.value = "111111";
        otp.fillPicked("222222");
        expect(field.value).toBe("222222");
        expect(icon().img.src).not.toBe(COUNT);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_label");
    });

    it("nach einem Klick auf das Schloss mehrere Einträge: Anzahl statt Schloss", async () => {
        const COUNT = "data:image/png;base64,WldFSQ==";
        vi.spyOn(FerryFieldIcon, "labelledIcon").mockResolvedValue({ image: COUNT, width: 29 });
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        icon().button.click();
        otp.rescan();
        otp.showChoices(2);
        await vi.advanceTimersByTimeAsync(0);
        expect(icon().img.src).toBe(COUNT);
    });

    // Eingetragener Code, danach gesperrt und an anderer Stelle (Erweiterungssymbol, Anmeldefeld, KeePass) entsperrt
    const unlockElsewhere = async () => {
        otp.onLocked();
        await vi.advanceTimersByTimeAsync(0);
        expect(icon().img.src).toBe(LOCK);
        otp.rescan();
        await vi.advanceTimersByTimeAsync(400);
    };

    it("anderswo entsperrt, eigener Code im Feld: neuer Code und normales Symbol", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        await unlockElsewhere();
        expect(requests()).toHaveLength(2);
        // Kein Klick: Schutz für unverschlüsselte und eingebettete Seiten bleibt
        expect(requests()[1].userInitiated).toBeUndefined();
        otp.fill("222222", 30, 30);
        expect(field.value).toBe("222222");
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_remaining");
    });

    it("anderswo entsperrt, derselbe Code gilt noch: nicht erneut eingetragen, Symbol mit Zeitkreis wieder da", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        const input = vi.fn();
        field.addEventListener("input", input);
        await unlockElsewhere();
        otp.showIconOnly();
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_remaining");
        await unlockElsewhere();
        otp.fill("111111", 18, 30);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_remaining");
        expect(input).not.toHaveBeenCalled();
    });

    it("anderswo entsperrt, selbst getippter Inhalt: bleibt stehen, Symbol wieder da", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        field.value = "98";
        await unlockElsewhere();
        otp.fill("222222", 30, 30);
        expect(field.value).toBe("98");
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_label");
    });

    it("nach der Anfrage weitergetippt: neuer Code überschreibt nichts", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        await unlockElsewhere();
        field.value = "3";
        otp.fill("222222", 30, 30);
        expect(field.value).toBe("3");
    });

    it("abgelaufener eigener Code wird weiterhin von selbst erneuert", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 5, 30);
        await vi.advanceTimersByTimeAsync(6000);
        expect(requests()).toHaveLength(2);
        otp.fill("222222", 30, 30);
        expect(field.value).toBe("222222");
    });

    it("Feld geleert: Zeitkreis verschwindet, normales Symbol, nichts von selbst", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        field.value = "111 111";
        await vi.advanceTimersByTimeAsync(1100);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_remaining");
        field.value = "";
        await vi.advanceTimersByTimeAsync(1100);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_label");
        await vi.advanceTimersByTimeAsync(30000);
        expect(requests()).toHaveLength(1);
        expect(field.value).toBe("");
    });

    it("abgebrochen und wieder aufgeklappt: gilt als neues Codefeld", async () => {
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        otp.fill("111111", 20, 30);
        const form = document.querySelector("form");
        form.hidden = true;
        field.value = "";
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        form.hidden = false;
        otp.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        expect(requests()).toHaveLength(2);
        // Derselbe Code gilt noch: Hintergrund schickt nur das Symbol
        otp.showIconOnly();
        await vi.advanceTimersByTimeAsync(1100);
        expect(icon().button.getAttribute("aria-label")).toBe("ferry_otp_icon_label");
        expect(field.value).toBe("");
    });

    it("Schloss-Bild kommt erst nach dem Entsperren an: Symbol bleibt normal", async () => {
        otp.onLocked();
        otp.rescan();
        otp.showIconOnly();
        await vi.advanceTimersByTimeAsync(400);
        expect(icon().img.src).not.toBe(LOCK);
    });
});
