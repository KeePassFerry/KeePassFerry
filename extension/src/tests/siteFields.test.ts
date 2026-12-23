// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { findSiteField, setEditableText, valueForSiteField } from "../page/siteFields";

vi.mock("../page/visibility", () => ({ isVisible: (el: HTMLElement) => !el.hidden, isOffPage: () => false }));

const page = (label: string, content = "<div class='lineDiv'><br></div>") =>
    `<div><div>${label}</div><div class="input"><style>.scroller { display: none; }</style><div class="scroller"><div class="divEditable x" contenteditable="true">${content}</div></div></div><div>Weiter</div></div>`;

describe("Anmeldefelder einzelner Websites", () => {
    beforeEach(() => (document.body.innerHTML = page("Bitte Anmelde-Code, E-Mail, Handynummer oder Nutzername eintragen:")));
    afterEach(() => (document.body.innerHTML = ""));

    it("erkennt das Feld nur auf der eingetragenen Website", () => {
        expect(findSiteField("anton.app")).toBe(document.querySelector(".divEditable"));
        expect(findSiteField("www.anton.app")).not.toBeNull();
        expect(findSiteField("example.com")).toBeNull();
        expect(findSiteField("falschanton.app")).toBeNull();
        expect(findSiteField("anton.app.example.com")).toBeNull();
    });

    it("erkennt das Feld auch, wenn schon etwas darin steht", () => {
        document.body.innerHTML = page("Bitte Anmelde-Code eintragen:", "<div>ABC</div>");
        expect(findSiteField("anton.app")).not.toBeNull();
    });

    it("lässt andere Textbereiche derselben Website aus", () => {
        document.body.innerHTML = page("Wie viel ist 3 + 4?");
        expect(findSiteField("anton.app")).toBeNull();
        document.body.innerHTML = page("Wie viel ist 3 + 4?", "<div>Nutzername</div>");
        expect(findSiteField("anton.app")).toBeNull();
    });

    it("nimmt den Benutzernamen, ohne Benutzernamen das Passwort", () => {
        expect(valueForSiteField("lisa", "AB-CD")).toBe("lisa");
        expect(valueForSiteField("", "AB-CD")).toBe("AB-CD");
        expect(valueForSiteField(undefined, undefined)).toBe("");
    });

    it("ersetzt den Inhalt und meldet die Änderung an die Seite", () => {
        const el = document.querySelector(".divEditable") as HTMLElement;
        const onInput = vi.fn();
        el.addEventListener("input", onInput);
        setEditableText(el, "<b>AB</b>", "liste");
        expect(el.textContent).toBe("<b>AB</b>");
        expect(el.querySelector("b")).toBeNull();
        expect(onInput).toHaveBeenCalled();
    });
});
