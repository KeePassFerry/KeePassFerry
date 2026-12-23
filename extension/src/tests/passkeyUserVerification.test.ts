import { describe, expect, it } from "vitest";
import { userVerifiedFor } from "../common/passkeyUserVerification";

// Kennzeichen UV: gemeldet außer bei userVerification "discouraged" (wie KeePassXC gilt die entsperrte Datenbank als Prüfung)
describe("Passkey: Nutzer geprüft (UV)", () => {
    it.each([["required", true], ["preferred", true], [undefined, true], ["unbekannt", true], ["discouraged", false]])(
        "userVerification %s -> UV %s",
        (value, expected) => expect(userVerifiedFor(value)).toBe(expected)
    );
});
