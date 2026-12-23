// @vitest-environment jsdom
import "../common/psl";
import { afterEach, describe, expect, it, vi } from "vitest";
import { sandboxedEmbedding } from "../common/foreignEmbedding";
import { isForeignEmbedded, isSandboxed, setForeignEmbedded } from "../page/frameEmbedding";
import { availableFieldKinds, fillFieldKind } from "../page/fieldFill";

afterEach(() => {
    vi.unstubAllGlobals();
    setForeignEmbedded(false);
    document.body.innerHTML = "";
});

describe("Bereich in einer Sandbox", () => {
    it("undurchsichtiger Ursprung gilt als nicht vertrauenswürdig, auch unter der Adresse der Website", () => {
        expect(isSandboxed()).toBe(false);
        expect(isForeignEmbedded()).toBe(false);
        vi.stubGlobal("origin", "null");
        expect(isSandboxed()).toBe(true);
        expect(isForeignEmbedded()).toBe(true);
    });

    it("Website für den Hinweis", () => {
        expect(sandboxedEmbedding("https://www.shop.de/vorschau", "https://www.shop.de/")).toEqual({ site: "shop.de", top: "shop.de", sandboxed: true });
    });
});

describe("Eintragen aus dem Popup nur in sichtbare Felder", () => {
    const form = (style: string) => {
        document.body.innerHTML = "<form><input id=u autocomplete=username><input id=p type=password></form>";
        for (const el of Array.from(document.querySelectorAll("input"))) {
            Object.defineProperty(el, "offsetWidth", { value: 200 });
            Object.defineProperty(el, "offsetHeight", { value: 30 });
            el.getBoundingClientRect = () => new DOMRect(10, 10, 200, 30);
            // jsdom kennt checkVisibility nicht
            (el as any).checkVisibility = (o: any) => !(o?.checkOpacity && style === "opacity: 0");
        }
    };

    it("sichtbar: wird gefüllt", () => {
        form("");
        expect(availableFieldKinds(false)).toEqual({ username: true, password: true, otp: false });
        expect(fillFieldKind("password", "geheim")).toBe(true);
    });

    it("durchsichtig: kein Knopf und kein Wert", () => {
        form("opacity: 0");
        expect(availableFieldKinds(false)).toEqual({ username: false, password: false, otp: false });
        expect(fillFieldKind("password", "geheim")).toBe(false);
        expect((document.getElementById("p") as HTMLInputElement).value).toBe("");
    });
});
