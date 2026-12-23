// @vitest-environment jsdom
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { FloatingFieldIcons } from "../page/FloatingFieldIcons";

let icons: FloatingFieldIcons;
let input: HTMLInputElement;

const hover = () => (icons as any).icons.get(input).button.dispatchEvent(new MouseEvent("mouseenter"));
const tipShown = () => (icons as any).tip?.style.display === "block";

beforeEach(() => {
    vi.stubGlobal("ResizeObserver", class { observe() {} unobserve() {} disconnect() {} });
    document.elementFromPoint ??= () => null;
    document.elementsFromPoint ??= () => [];
    input = document.createElement("input");
    document.body.append(input);
    icons = new FloatingFieldIcons();
    icons.add(input, { image: "data:,", width: 16, label: "Hinweis", onClick: () => undefined });
});

afterEach(() => {
    icons.clear();
    input.remove();
    vi.unstubAllGlobals();
});

it("shows no tooltip while the list is open and shows it again afterwards", () => {
    let open = false;
    icons.tipsBlocked = () => open;
    hover();
    expect(tipShown()).toBe(true);

    open = true;
    icons.hideTip();
    hover();
    icons.setLabel(input, "Neuer Hinweis");
    expect(tipShown()).toBe(false);

    open = false;
    hover();
    expect(tipShown()).toBe(true);
});
