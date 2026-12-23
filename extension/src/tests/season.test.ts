import { readFileSync, readdirSync } from "fs";
import { resolve } from "path";
import { describe, expect, test } from "vitest";
import { orthodoxEaster, seasonFor, westernEaster } from "../common/season";

const at = (date: string, zone: string) => {
    const [y, m, d] = date.split("-").map(Number);
    return seasonFor(new Date(y, m - 1, d, 12), zone);
};
const iso = (day: number) => new Date(day * 86400000).toISOString().slice(0, 10);

describe("Anlässe für das Symbol im Popup", () => {
    test("Osterdatum der Westkirchen und der orthodoxen Kirchen", () => {
        expect([2024, 2025, 2026, 2027, 2028, 2038].map(y => iso(westernEaster(y))))
            .toEqual(["2024-03-31", "2025-04-20", "2026-04-05", "2027-03-28", "2028-04-16", "2038-04-25"]);
        expect([2024, 2025, 2026, 2027, 2028].map(y => iso(orthodoxEaster(y))))
            .toEqual(["2024-05-05", "2025-04-20", "2026-04-12", "2027-05-02", "2028-04-16"]);
    });

    test.each([
        ["2026-11-30", null], ["2026-12-01", "winter"], ["2026-12-23", "winter"], ["2026-12-24", "christmas"], ["2026-12-26", "christmas"],
        ["2026-12-27", "winter"], ["2026-12-31", "newyear"], ["2027-01-01", "newyear"], ["2027-01-02", "winter"], ["2027-02-28", "winter"],
        ["2028-02-29", "winter"], ["2027-03-01", null], ["2027-03-25", null], ["2027-03-26", "easter"], ["2027-03-29", "easter"],
        ["2027-03-30", null], ["2027-07-15", null], ["2027-10-31", "halloween"], ["2027-09-15", null]
    ])("Deutschland am %s: %s", (date, season) => expect(at(date, "Europe/Berlin")).toBe(season));

    test.each([
        ["2026-12-25", "winter"], ["2027-02-05", "winter"], ["2027-02-06", "lunar"], ["2027-02-20", "lunar"], ["2027-02-21", "winter"],
        ["2027-03-28", null], ["2027-09-15", "moon"], ["2027-09-16", null], ["2027-10-31", null]
    ])("China am %s: %s", (date, season) => expect(at(date, "Asia/Shanghai")).toBe(season));

    test("Orthodoxe Länder", () => {
        expect(at("2027-03-28", "Europe/Athens")).toBe(null);
        expect(at("2027-05-02", "Europe/Athens")).toBe("easter");
        expect(at("2026-12-25", "Europe/Athens")).toBe("christmas");
        expect(at("2026-12-25", "Europe/Belgrade")).toBe("winter");
        expect(at("2027-01-07", "Europe/Belgrade")).toBe("christmas");
    });

    test("Kein Winter im Dezember auf der Südhalbkugel und in den Tropen", () => {
        expect(at("2026-12-10", "Australia/Sydney")).toBe(null);
        expect(at("2026-12-25", "Australia/Sydney")).toBe("christmas");
        expect(at("2026-12-10", "America/Sao_Paulo")).toBe(null);
        expect(at("2026-12-10", "America/New_York")).toBe("winter");
        expect(at("2026-12-10", "Asia/Singapore")).toBe(null);
    });

    test("Unbekannte Zeitzone und Länder ohne diese Feste: nur Neujahr", () => {
        for (const zone of ["", "UTC", "Etc/GMT-1", "Asia/Riyadh", "Europe/Istanbul"]) {
            const found = new Set<string | null>();
            for (let i = 0; i < 365; i++) found.add(seasonFor(new Date(2027, 0, 1 + i, 12), zone));
            expect([...found].sort()).toEqual(["newyear", null].sort());
        }
    });

    test("Gruß für jeden Anlass in jeder Sprache", () => {
        const locales = resolve(__dirname, "../../_locales");
        for (const folder of readdirSync(locales)) {
            const messages = JSON.parse(readFileSync(resolve(locales, folder, "messages.json"), "utf8"));
            for (const s of ["winter", "christmas", "newyear", "lunar", "easter", "halloween", "moon"]) expect(messages["ferry_season_" + s]?.message).toBeTruthy();
        }
    });
});
