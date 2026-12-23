import { describe, expect, it } from "vitest";
import { containsPlaceholder, isNewPlaceholder } from "../common/placeholders";

// Gleiche Listen wie BrowserPlaceholderTests.cs im Plugin
const blocked = [
    "{REF:P@T:Anderer}", "{ref:p@t:Anderer}", "x{REF:U@I:0123}y", "{T-CONV:/%7BREF:P@T:Anderer%7D/uri-dec/}", "{T-REPLACE-RX:/x/x/y/}",
    "{S:a}", "{{S:c}REF:P@T:Anderer}", "{TITLE}", "{title}", "{USERNAME}", "{PASSWORD}", "{URL:HOST}", "{NOTES}", "{TIMEOTP}",
    "{DT_SIMPLE}", "{C:Text}", "{CMD:/calc.exe/}", "{PICKCHARS:Password:C=3}", "{CLIPBOARD}", "{DB_PATH}", "{ENV_DIRSEP}", "{GROUP}", "{UUID}", "{BASE:HOST}"
];
const allowed = [
    "", "alice", "a{b}c", "pa{ss}word", "{}", "{{}}", "{", "}", "{ref}", "{ REF:P@T:Anderer}", "{REF:P@T:offen", "{S:offen",
    "titel {titel}", "{TITLES}", "{\"json\":1}", "{0}", "%TEMP%", "{user.name}", "{{ vorname }}", "{5A0B9C1D-0000}"
];

describe("KeePass-Platzhalter", () => {
    it("erkennt Platzhalter, aber keine gewöhnlichen Klammern", () => {
        for (const v of blocked) expect(containsPlaceholder(v), v).toBe(true);
        for (const v of allowed) expect(containsPlaceholder(v), v).toBe(false);
    });

    it("schon gespeicherter Platzhalter bleibt erlaubt", () => {
        expect(isNewPlaceholder("{REF:P@T:Bank}")).toBe(true);
        expect(isNewPlaceholder("{REF:P@T:Bank}", "{REF:P@T:Bank}")).toBe(false);
        expect(isNewPlaceholder("{REF:P@T:Bank}", "{REF:U@T:Bank}")).toBe(true);
        expect(isNewPlaceholder("a{b}c")).toBe(false);
    });
});
