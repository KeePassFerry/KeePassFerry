import { beforeEach, describe, expect, it, vi } from "vitest";
import { fillCustomField, fillPageField, fillQuestion } from "../popup/pageFields";

const ask = { frameId: 3, site: "anbieter.de", top: "shop.de" };
const send = vi.fn();
const asked = () => vi.waitFor(() => expect(fillQuestion.answer).toBeTruthy());

beforeEach(() => {
    send.mockReset();
    vi.stubGlobal("chrome", { runtime: { sendMessage: send } });
});

describe("Nachfrage vor dem Eintragen in eine eingebettete Seite", () => {
    it("Eintragen: zweite Anfrage mit dem bestätigten Frame", async () => {
        send.mockResolvedValueOnce({ filled: false, ask }).mockResolvedValueOnce({ filled: true });
        const done = fillPageField("password", "u", "db", "geheim");
        await asked();
        expect([fillQuestion.site, fillQuestion.top]).toEqual(["anbieter.de", "shop.de"]);
        fillQuestion.answer(true);
        expect(await done).toBe(true);
        expect(send.mock.calls[1][0].confirmed).toEqual({ frameId: 3, site: "anbieter.de" });
        expect(fillQuestion.answer).toBeNull();
    });

    it("Abbrechen: keine weitere Anfrage", async () => {
        send.mockResolvedValue({ filled: false, ask });
        const done = fillCustomField("u", "db", "Kundennummer", { id: "kdnr", name: "" });
        await asked();
        fillQuestion.answer(false);
        expect(await done).toBe("canceled");
        expect(send).toHaveBeenCalledTimes(1);
    });

    it("nach dem Speichern eines Schlüssels ohne Nachfrage: fremde Seite bekommt nichts", async () => {
        send.mockResolvedValue({ filled: false, ask });
        expect(await fillPageField("otp", "u", "db", undefined, false)).toBe(false);
        expect(fillQuestion.answer).toBeNull();
        expect(send).toHaveBeenCalledTimes(1);
    });
});
