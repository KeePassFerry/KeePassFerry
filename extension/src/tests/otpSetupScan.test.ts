// @vitest-environment jsdom
import { beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

/*
Erkennung einer Zwei-Faktor-Einrichtung auf der Seite, ohne Seitentext (jede Sprache):
- quadratische Bilder gehen einmal als Adresse an den Hintergrund (der prüft vor dem Dekodieren auf Schwarz-Weiß)
- Bildschirmfoto-Ausschnitte und die Suche im ganzen Quelltext nur, wenn die Seite ein Codefeld hat
- ein otpauth-Link zählt immer
*/

const posted: any[] = [];
vi.mock("../common/port", () => ({ Port: { postMessage: (m: any) => posted.push(m) } }));
vi.mock("../common/ConfigManager", () => ({ configManager: { current: {} } }));
vi.mock("../page/ferryDiagPage", () => ({ pageDiag: () => undefined }));
vi.mock("../page/visibility", () => ({ isVisible: () => true, isOffPage: () => false }));

import { OtpFields } from "../page/OtpFields";
import { Action } from "../common/Action";

beforeAll(() => {
    // jsdom berechnet kein Layout: jedes Element ist ein sichtbares Quadrat von 200 px
    HTMLElement.prototype.getBoundingClientRect = () => ({ left: 10, top: 10, right: 210, bottom: 210, width: 200, height: 200, x: 10, y: 10, toJSON: () => ({}) });
    SVGElement.prototype.getBoundingClientRect = HTMLElement.prototype.getBoundingClientRect;
    Object.defineProperty(HTMLImageElement.prototype, "complete", { configurable: true, get: () => true });
});

let clock = Date.now() + 100000;
beforeEach(() => {
    posted.length = 0;
    clock += 10000;
    vi.spyOn(Date, "now").mockReturnValue(clock);
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
});

async function scanPage(html: string): Promise<any[]> {
    document.body.innerHTML = html;
    const fields = new OtpFields();
    fields.scanSoon();
    await vi.advanceTimersByTimeAsync(400);
    vi.useRealTimers();
    await new Promise(r => setTimeout(r, 0));
    return posted.filter(m => m.action === Action.OtpSetupCandidate).map(m => m.otpSetup);
}

const squareImg = "<img src=\"https://example.com/picture.png\" width=\"200\" height=\"200\">";
const codeField = "<input type=\"text\" name=\"code\" autocomplete=\"one-time-code\" maxlength=\"6\">";

describe("Einrichtungsseite erkennen", () => {
    it("Seite ohne Codefeld: Bild nur als Adresse, kein Bildschirmfoto", async () => {
        const found = await scanPage(`<h1>Рекомендуемые</h1>${squareImg}`);
        expect(found).toEqual([{ otpQrImages: ["https://example.com/picture.png"], otpQrRects: [], viewportWidth: window.innerWidth, thorough: false }]);
    });

    it("Seite mit Codefeld (jede Sprache): gründlich, mit Bildschirmfoto-Ausschnitt", async () => {
        const found = await scanPage(`<h1>Настройка приложения</h1>${squareImg}${codeField}`);
        expect(found.length).toBe(1);
        expect(found[0].thorough).toBe(true);
        expect(found[0].otpQrRects.length).toBe(1);
    });

    it("SVG als Bild (data:image/svg+xml, z. B. GitHub) wird im Tab kopiert, nicht als Adresse geschickt", async () => {
        const svgImg = "<img src=\"data:image/svg+xml;base64,PHN2Zy8+\" width=\"200\" height=\"200\">";
        const found = await scanPage(`<h1>Two-factor</h1>${svgImg}${codeField}`);
        expect(found[0]?.otpQrImages ?? []).not.toContain("data:image/svg+xml;base64,PHN2Zy8+");
    });

    it("otpauth-Link zählt auch ohne Codefeld", async () => {
        const found = await scanPage("<a href=\"otpauth://totp/Example:me?secret=JBSWY3DPEHPK3PXP&issuer=Example\">Open</a>");
        expect(found).toEqual([{ otpUri: "otpauth://totp/Example:me?secret=JBSWY3DPEHPK3PXP&issuer=Example" }]);
    });

    it("otpauth nur im Seitenquelltext: nur mit Codefeld", async () => {
        const hidden = "<div data-uri=\"otpauth://totp/Example:me?secret=JBSWY3DPEHPK3PXP\"></div>";
        expect(await scanPage(`<p>Bienvenue</p>${hidden}`)).toEqual([]);
        clock += 10000;
        vi.spyOn(Date, "now").mockReturnValue(clock);
        vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
        const found = await scanPage(`<p>Bienvenue</p>${hidden}${codeField}`);
        expect(found[0]?.otpUri).toMatch(/^otpauth:\/\/totp\/Example:me\?secret=JBSWY3DPEHPK3PXP/);
    });
});

// Cloudflare: Passwortabfrage, kurz danach Codefeld und QR-Code. Die gedrosselte Suche lief gerade erst; der Code eines
// anderen Kontos darf trotzdem nicht vor dem QR-Code angefragt werden
describe("Codefeld kurz nach der letzten Suche", () => {
    it("meldet die Einrichtung vor der Code-Anfrage", async () => {
        document.body.innerHTML = "<input type=\"password\">";
        const fields = new OtpFields();
        fields.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        posted.length = 0;
        document.body.innerHTML = squareImg + codeField;
        fields.scanSoon();
        await vi.advanceTimersByTimeAsync(400);
        const actions = posted.map(m => m.action).filter(a => a === Action.OtpSetupCandidate || a === Action.RequestOtp);
        expect(actions).toEqual([Action.OtpSetupCandidate, Action.RequestOtp]);
        vi.useRealTimers();
    });

    it("nimmt einen von selbst eingetragenen Code zurück, aber keinen geänderten", () => {
        vi.useRealTimers();
        document.body.innerHTML = codeField;
        const input = document.querySelector("input");
        const fields = new OtpFields();
        (fields as any).showIcon = () => undefined;
        fields.fill("123456");
        expect(input.value).toBe("123456");
        fields.withdrawAutoFilled();
        expect(input.value).toBe("");
        fields.fill("123456");
        input.value = "654321";
        fields.withdrawAutoFilled();
        expect(input.value).toBe("654321");
    });
});
