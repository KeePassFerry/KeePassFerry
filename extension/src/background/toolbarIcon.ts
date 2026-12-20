import { drawLockGlyph, LOCK_COLOR } from "../common/lockGlyph";

/*
Symbol der Symbolleiste, immer mit höchstens einem Zusatz:
- ganzes Symbol orange: im Tab ist etwas zu speichern (dazu "+" als Textabzeichen)
- oranger Punkt oben rechts: Hinweis offen, z. B. Plugin-Update; nur wenn KeePass entsperrt und nichts zu speichern ist
- Plakette unten rechts: weißes Schloss für "gesperrt", weißer Strich für "keine Datenbank geladen"
*/
export interface ToolbarIcon {
    save: boolean;
    notice: boolean;
    glyph: "lock" | "dash" | null;
}

const NORMAL = "/assets/images/48.png";
const SAVE = "/assets/images/highlight-48.png";
const NOTICE_COLOR = "#f59e0b";
// Plakette auf dem orangen Symbol: orange wäre dort kaum zu sehen
const BADGE_ON_SAVE_COLOR = "#1e3a5f";

export const toolbarIconPath = (icon: ToolbarIcon) => (icon.save ? SAVE : NORMAL);

function circle(ctx: OffscreenCanvasRenderingContext2D, x: number, y: number, r: number, border: number, color: string) {
    for (const [radius, fill] of [[r + border, "#ffffff"], [r, color]] as [number, string][]) {
        ctx.fillStyle = fill;
        ctx.beginPath();
        ctx.arc(x, y, radius, 0, Math.PI * 2);
        ctx.fill();
    }
}

async function draw(icon: ToolbarIcon): Promise<Record<string, ImageData>> {
    const bitmap = await createImageBitmap(await (await fetch(chrome.runtime.getURL(toolbarIconPath(icon)))).blob());
    const result: Record<string, ImageData> = {};
    for (const size of [16, 32]) {
        const ctx = new OffscreenCanvas(size, size).getContext("2d");
        const border = Math.max(1, size * 0.05);
        ctx.drawImage(bitmap, 0, 0, size, size);
        if (icon.notice && !icon.save && !icon.glyph) {
            const r = size * 0.17;
            circle(ctx, size - r, r, r, border, NOTICE_COLOR);
        }
        if (icon.glyph) {
            const r = size * 0.3;
            const c = size - r;
            const color = icon.save ? BADGE_ON_SAVE_COLOR : LOCK_COLOR;
            circle(ctx, c, c, r, border, color);
            if (icon.glyph === "lock") {
                drawLockGlyph(ctx, c, c, r * 1.25, color);
            } else {
                ctx.fillStyle = "#ffffff";
                ctx.fillRect(c - r * 0.6, c - Math.max(1, r * 0.17), r * 1.2, Math.max(2, r * 0.34));
            }
        }
        result[String(size)] = ctx.getImageData(0, 0, size, size);
    }
    bitmap.close();
    return result;
}

const drawn = new Map<string, Promise<Record<string, ImageData>>>();
let latest = 0;
let applying: Promise<unknown> = Promise.resolve();

// Immer nur ein Wechsel gleichzeitig: ein Symbol per Pfad lädt der Browser erst und wäre sonst nach einem später
// gesetzten gezeichneten Symbol fertig. Überholte Zustände entfallen
function apply(request: number, details: { path: string } | { imageData: Record<string, ImageData> }) {
    applying = applying
        .then(() => (request === latest ? chrome.action.setIcon(details) : undefined))
        .catch(() => undefined);
}

export function setToolbarIcon(icon: ToolbarIcon) {
    // Nur der neueste Zustand zählt: ein noch laufendes Zeichnen überschreibt ihn nicht
    const request = ++latest;
    const path = toolbarIconPath(icon);
    if (!icon.glyph && (!icon.notice || icon.save)) {
        apply(request, { path });
        return;
    }
    const key = JSON.stringify([icon.save, icon.notice && !icon.glyph, icon.glyph]);
    let images = drawn.get(key);
    if (!images) {
        images = draw(icon);
        images.catch(() => drawn.delete(key));
        drawn.set(key, images);
    }
    images
        .then(imageData => apply(request, { imageData }))
        .catch(() => apply(request, { path }));
}
