import { readFileSync, readdirSync } from "fs";
import { resolve } from "path";
import { afterEach, describe, expect, test, vi } from "vitest";
import { missingLanguage, translationUrl } from "../popup/tips";

const LOCALES = resolve(__dirname, "../../_locales");

function browser(ui: string, shown: string) {
    vi.stubGlobal("chrome", { i18n: { getUILanguage: () => ui, getMessage: (key: string) => (key === "ferry_locale" ? shown : "") } });
}

describe("Tipp: Mithilfe bei der Übersetzung", () => {
    afterEach(() => vi.unstubAllGlobals());

    test("jeder Sprachordner nennt seinen eigenen Namen", () => {
        for (const folder of readdirSync(LOCALES)) {
            const messages = JSON.parse(readFileSync(resolve(LOCALES, folder, "messages.json"), "utf8"));
            expect(messages.ferry_locale.message).toBe(folder);
        }
    });

    test("vorhandene Sprachen: kein Tipp", () => {
        for (const [ui, shown] of [["de", "de"], ["de-AT", "de"], ["en-US", "en"], ["en-GB", "en"], ["en", "en"], ["zh-CN", "zh_CN"], ["it-IT", "it"], ["it-CH", "it"]]) {
            browser(ui, shown);
            expect(missingLanguage()).toBe("");
        }
    });

    test("fehlende Sprachen: englischer Name", () => {
        for (const [ui, name] of [["fr", "French"], ["ru", "Russian"], ["pt-BR", "Brazilian Portuguese"]]) {
            browser(ui, "en");
            expect(missingLanguage()).toBe(name);
        }
    });

    test("Link öffnet das Formular mit der Sprache", () => {
        const url = new URL(translationUrl("Brazilian Portuguese"));
        expect(url.searchParams.get("template")).toBe("translation.yml");
        expect(url.searchParams.get("language")).toBe("Brazilian Portuguese");
    });
});
