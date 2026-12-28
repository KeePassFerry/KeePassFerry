/*
embeddedPanel.ts: Liste für eine Anmeldung in einem iframe. Gezeichnet wird sie von der obersten Seite (im iframe würde
sie abgeschnitten); der Frame schickt dafür Größe und Lage des Felds in seinem eigenen Fenster mit.
*/
export interface EmbeddedPanel {
    width: number;
    height: number;
    // Rahmen des Felds und Fenstergröße des Frames; fehlt in verschachtelten iframes (Liste dann mittig)
    field?: { left: number; top: number; width: number; height: number };
    // Liste am Codefeld (nur Einträge mit Einmalcode)
    otp?: boolean;
    frameWidth: number;
    frameHeight: number;
}

// Das iframe, in dem gerade bedient wird; sonst das einzige mit der Fenstergröße des Frames
export function findEmbeddingFrame(panel: EmbeddedPanel): HTMLIFrameElement {
    let active = document.activeElement;
    while (active?.shadowRoot?.activeElement) active = active.shadowRoot.activeElement;
    if (active instanceof HTMLIFrameElement) return active;
    const same = Array.from(document.querySelectorAll("iframe")).filter(
        f => Math.abs(innerSize(f).width - panel.frameWidth) <= 1 && Math.abs(innerSize(f).height - panel.frameHeight) <= 1
    );
    return same.length === 1 ? same[0] : null;
}

function innerSize(frame: HTMLIFrameElement) {
    const style = getComputedStyle(frame);
    const px = (v: string) => parseFloat(v) || 0;
    return {
        left: frame.clientLeft + px(style.paddingLeft),
        top: frame.clientTop + px(style.paddingTop),
        width: frame.clientWidth - px(style.paddingLeft) - px(style.paddingRight),
        height: frame.clientHeight - px(style.paddingTop) - px(style.paddingBottom)
    };
}

// Lage des Felds im Fenster der obersten Seite, begrenzt auf den sichtbaren Teil des iframes
export function fieldRectInPage(frame: HTMLIFrameElement, field: EmbeddedPanel["field"]): DOMRect {
    const outer = frame.getBoundingClientRect();
    const inner = innerSize(frame);
    // Vergrößert oder verkleinert dargestellte iframes (CSS transform)
    const scale = frame.offsetWidth > 0 && outer.width > 0 ? outer.width / frame.offsetWidth : 1;
    const clamp = (v: number, max: number) => Math.max(0, Math.min(v, max));
    const left = clamp(field.left, inner.width);
    const top = clamp(field.top, inner.height);
    const right = clamp(field.left + field.width, inner.width);
    const bottom = clamp(field.top + field.height, inner.height);
    return new DOMRect(
        outer.left + (inner.left + left) * scale,
        outer.top + (inner.top + top) * scale,
        (right - left) * scale,
        (bottom - top) * scale
    );
}
