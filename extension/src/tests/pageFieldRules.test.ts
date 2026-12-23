// @vitest-environment jsdom
import { describe, expect, it } from "vitest";
import { readPageFieldRules } from "../common/passwordRules";

describe("readPageFieldRules", () => {
    const read = (html: string) => {
        document.body.innerHTML = html;
        return readPageFieldRules();
    };

    it("liest Längen, Feld für das neue Passwort geht vor", () => {
        expect(read("<input type=password maxlength=10><input type=password autocomplete=new-password minlength=8 maxlength=64>"))
            .toEqual({ text: "", minLength: 8, maxLength: 64 });
    });

    it("liest das Attribut passwordrules", () => {
        expect(read("<input type=password passwordrules='minlength: 12; required: special;'>").text).toBe("minlength: 12; required: special;");
    });

    it("ohne Angaben oder mit PIN-Länge: keine Vorgabe", () => {
        expect(read("<input type=password>")).toEqual({ text: "", minLength: 0, maxLength: 0 });
        expect(read("<input type=password maxlength=4>").maxLength).toBe(0);
    });
});
