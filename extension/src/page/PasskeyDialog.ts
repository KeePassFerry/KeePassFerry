/*
PasskeyDialog.ts: Dialog in der Seite (geschlossener Shadow DOM) für Passkeys.
- Erstellen: Eintrag wählen, in dem der Passkey gespeichert wird (vorausgewählt der passende), oder neuer Eintrag
- Anmelden: Passkey wählen
- Schon vorhanden: vorhandenen Passkey nur anzeigen (displayOnly)
Knöpfe: Hauptaktion, "Abbrechen", "Anderes Gerät verwenden" (gibt die Anfrage an den Browser/Windows weiter).
Nur echte Eingaben (isTrusted) wählen aus oder bestätigen; von Seitenskripten ausgelöste Ereignisse zählen nicht.
*/

export interface DialogItem {
    key: string;
    title: string;
    subtitle: string;
    badges?: { text: string; tone: "green" | "amber" }[];
    warning?: string;
    // Baumansicht (Gruppen): Ebene, übergeordneter Eintrag, hat Untereinträge
    depth?: number;
    parentKey?: string;
    hasChildren?: boolean;
}

export interface DialogOptions {
    heading: string;
    subheading: string;
    question: string;
    items: DialogItem[];
    selectedKey: string;
    primaryLabel: (item: DialogItem) => string;
    cancelLabel?: string;
    // false: kein "Anderes Gerät verwenden"
    showFallback?: boolean;
    // Lange Liste einzeiliger Einträge (Gruppen): niedrigere Zeilen, Liste mit begrenzter Höhe
    compact?: boolean;
    // Einträge als aufklappbarer Baum wie im Explorer (depth/parentKey/hasChildren); aufgeklappt ist anfangs die
    // oberste Ebene und der Weg zum vorausgewählten Eintrag
    tree?: boolean;
    danger?: boolean;
    // Einträge nur anzeigen, keine Auswahl
    displayOnly?: boolean;
    // Erklärender Satz unter der Liste
    hint?: string;
}

export type DialogResult = { action: "ok"; key: string } | { action: "cancel" } | { action: "fallback" };

const HOST_ID = "keepassferry-passkey-dialog";
const SVG_NS = "http://www.w3.org/2000/svg";

function logo(): SVGSVGElement {
    const el = (name: string, attrs: Record<string, string>) => {
        const n = document.createElementNS(SVG_NS, name);
        for (const [k, v] of Object.entries(attrs)) n.setAttribute(k, v);
        return n;
    };
    const svg = el("svg", { viewBox: "0 0 128 128", width: "36", height: "36", "aria-hidden": "true" }) as SVGSVGElement;
    svg.append(
        el("rect", { x: "4", y: "4", width: "120", height: "120", rx: "28", fill: "#15497f" }),
        el("circle", { cx: "42", cy: "47", r: "15", fill: "none", stroke: "#fff", "stroke-width": "9" }),
        el("path", { d: "M57 47 H100 M88 47 V60 M99 47 V57", fill: "none", stroke: "#fff", "stroke-width": "9", "stroke-linecap": "round", "stroke-linejoin": "round" }),
        el("path", { d: "M18 72 H110 L97 94 Q95 97 91 97 H37 Q33 97 31 94 Z", fill: "#22c55e" }),
        el("path", { d: "M20 108 q 8.8 -7 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0", fill: "none", stroke: "#7dd3fc", "stroke-width": "6", "stroke-linecap": "round" })
    );
    return svg;
}

const STYLE = `
    :host { all: initial; }
    .backdrop {
        position: fixed; inset: 0; z-index: 2147483647;
        background: rgba(15, 23, 42, 0.45);
        backdrop-filter: blur(2px);
        display: flex; align-items: center; justify-content: center;
        font: 14px/1.45 "Segoe UI", system-ui, -apple-system, sans-serif;
        animation: fade 0.18s ease-out;
    }
    .dialog {
        width: 448px; max-width: calc(100vw - 32px); max-height: min(560px, calc(100vh - 48px));
        display: flex; flex-direction: column;
        background: #ffffff; color: #0f172a;
        border-radius: 16px;
        box-shadow: 0 24px 64px rgba(15, 23, 42, 0.35), 0 2px 6px rgba(15, 23, 42, 0.12);
        animation: pop 0.22s cubic-bezier(0.2, 0.9, 0.3, 1.2);
        overflow: hidden;
    }
    .head { display: flex; align-items: center; gap: 14px; padding: 20px 22px 8px; }
    .head svg { flex: none; }
    .heading { font-size: 17px; font-weight: 650; letter-spacing: -0.01em; }
    .sub { font-size: 13px; color: #475569; margin-top: 2px; word-break: break-word; }
    .question { padding: 10px 22px 8px; font-size: 13.5px; font-weight: 600; color: #334155; }
    .list { padding: 2px 22px 4px; display: flex; flex-direction: column; gap: 8px; overflow-y: auto; flex: 0 1 auto; min-height: 0; max-height: min(300px, 45vh); }
    .item {
        display: flex; align-items: center; gap: 12px; width: 100%; box-sizing: border-box;
        padding: 11px 14px; border-radius: 12px; cursor: pointer; text-align: left;
        border: 1.5px solid #e2e8f0; background: #ffffff; color: inherit; font: inherit;
        transition: border-color 0.12s, background-color 0.12s, box-shadow 0.12s;
    }
    .item:hover { border-color: #93c5fd; }
    .item.selected { border-color: #1d4ed8; background: #eff6ff; box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.12); }
    .item:focus-visible { outline: 2px solid #1d4ed8; outline-offset: 2px; }
    .radio { width: 18px; height: 18px; flex: none; border-radius: 50%; border: 2px solid #94a3b8; box-sizing: border-box; }
    .item.selected .radio { border-color: #1d4ed8; background: radial-gradient(circle, #1d4ed8 42%, transparent 46%); }
    .list.compact { gap: 4px; }
    .list.compact .item { padding: 6px 12px; border-radius: 9px; }
    .list.compact .subtitle:empty { display: none; }
    .list.tree .item { gap: 8px; }
    .twisty {
        width: 18px; height: 18px; flex: none; display: flex; align-items: center; justify-content: center;
        border-radius: 5px; color: #64748b; cursor: pointer;
    }
    .twisty:hover { background: #e2e8f0; color: #0f172a; }
    .twisty svg { transition: transform 0.12s; }
    .twisty.open svg { transform: rotate(90deg); }
    .twisty.leaf { visibility: hidden; }
    .folder { flex: none; color: #d97706; }
    .single .radio { display: none; }
    .single .item { cursor: default; }
    .display-only .item { pointer-events: none; }
    .text { display: flex; flex-direction: column; min-width: 0; flex: 1; }
    /* Titel bis zwei Zeilen, Benutzername vollständig; Badges darunter, damit beides lesbar bleibt */
    .title {
        font-weight: 600; overflow-wrap: anywhere;
        display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; overflow: hidden;
    }
    .subtitle { font-size: 12.5px; color: #64748b; overflow-wrap: anywhere; }
    .badges { display: flex; gap: 4px; flex-wrap: wrap; margin-top: 5px; }
    .badge { font-size: 11px; font-weight: 600; padding: 2px 8px; border-radius: 999px; white-space: nowrap; }
    .badge.green { background: #dcfce7; color: #166534; }
    .badge.amber { background: #fef3c7; color: #92400e; }
    .warning {
        margin: 8px 22px 0; padding: 9px 12px; border-radius: 10px;
        background: #fffbeb; color: #78350f; border: 1px solid #fde68a; font-size: 12.5px;
    }
    .hint { padding: 8px 22px 0; font-size: 12.5px; color: #475569; }
    .actions { display: flex; flex-wrap: wrap; align-items: center; justify-content: flex-end; gap: 8px; padding: 16px 22px 18px; }
    /* Link links; bei Platzmangel rutschen Abbrechen + Hauptaktion rechtsbündig in die nächste Zeile */
    .actions .secondary { margin-left: auto; }
    .spacer { display: none; }
    button.btn {
        font: inherit; font-weight: 600; border-radius: 10px; padding: 9px 16px; cursor: pointer;
        border: 1px solid transparent; transition: background-color 0.12s, box-shadow 0.12s;
    }
    button.primary { background: #1d4ed8; color: #fff; box-shadow: 0 1px 2px rgba(29, 78, 216, 0.4); }
    button.primary:hover { background: #1e40af; }
    button.primary.danger { background: #dc2626; box-shadow: 0 1px 2px rgba(220, 38, 38, 0.4); }
    button.primary.danger:hover { background: #b91c1c; }
    button.secondary { background: #f1f5f9; color: #0f172a; }
    button.secondary:hover { background: #e2e8f0; }
    button.link { background: none; color: #1d4ed8; padding: 9px 4px; font-weight: 500; white-space: nowrap; }
    button.link:hover { text-decoration: underline; }
    button:focus-visible { outline: 2px solid #1d4ed8; outline-offset: 2px; }
    @keyframes fade { from { opacity: 0; } to { opacity: 1; } }
    @keyframes pop { from { transform: translateY(8px) scale(0.98); opacity: 0; } to { transform: none; opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { .backdrop, .dialog { animation: none; } }
    @media (prefers-color-scheme: dark) {
        .dialog { background: #111827; color: #f1f5f9; }
        .sub, .subtitle, .hint { color: #94a3b8; }
        .question { color: #cbd5e1; }
        .item { background: #111827; border-color: #334155; }
        .item.selected { background: #172554; border-color: #60a5fa; }
        .item.selected .radio { border-color: #60a5fa; background: radial-gradient(circle, #60a5fa 42%, transparent 46%); }
        button.secondary { background: #1f2937; color: #f1f5f9; }
        button.link { color: #93c5fd; }
        .warning { background: #422006; color: #fde68a; border-color: #78350f; }
        .twisty { color: #94a3b8; }
        .twisty:hover { background: #1f2937; color: #f1f5f9; }
        .folder { color: #fbbf24; }
    }
`;

function svgIcon(d: string, size: number): SVGSVGElement {
    const svg = document.createElementNS(SVG_NS, "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("width", String(size));
    svg.setAttribute("height", String(size));
    svg.setAttribute("aria-hidden", "true");
    const path = document.createElementNS(SVG_NS, "path");
    path.setAttribute("d", d);
    path.setAttribute("fill", "none");
    path.setAttribute("stroke", "currentColor");
    path.setAttribute("stroke-width", "2");
    path.setAttribute("stroke-linecap", "round");
    path.setAttribute("stroke-linejoin", "round");
    svg.append(path);
    return svg as SVGSVGElement;
}

export function showPasskeyDialog(opts: DialogOptions): Promise<DialogResult> {
    document.getElementById(HOST_ID)?.remove();
    return new Promise(resolve => {
        // Eigener modaler <dialog> im Top Layer: Seiten, die ihre Passkey-Abfrage selbst als modalen Dialog zeigen
        // (z. B. Sony), legen sonst alles andere darunter und machen es unklickbar – egal welcher z-index
        const layer = document.createElement("dialog");
        layer.id = HOST_ID;
        const host = document.createElement("div");
        const shadow = host.attachShadow({ mode: "closed" });
        const style = document.createElement("style");
        style.textContent = STYLE;

        const backdrop = document.createElement("div");
        backdrop.className = "backdrop";
        const dialog = document.createElement("div");
        dialog.className = "dialog";
        dialog.setAttribute("role", "dialog");
        dialog.setAttribute("aria-modal", "true");
        dialog.setAttribute("aria-label", opts.heading);

        const head = document.createElement("div");
        head.className = "head";
        const titles = document.createElement("div");
        const h = document.createElement("div");
        h.className = "heading";
        h.textContent = opts.heading;
        const sub = document.createElement("div");
        sub.className = "sub";
        sub.textContent = opts.subheading;
        titles.append(h, sub);
        head.append(logo(), titles);

        const question = document.createElement("div");
        question.className = "question";
        question.textContent = opts.question;

        const list = document.createElement("div");
        list.className = "list";
        const warning = document.createElement("div");
        warning.className = "warning";

        const actions = document.createElement("div");
        actions.className = "actions";
        const fallback = document.createElement("button");
        fallback.className = "btn link";
        fallback.type = "button";
        fallback.textContent = $STR("passkey_other_device");
        const spacer = document.createElement("div");
        spacer.className = "spacer";
        const cancel = document.createElement("button");
        cancel.className = "btn secondary";
        cancel.type = "button";
        cancel.textContent = opts.cancelLabel ?? $STR("passkey_cancel");
        const primary = document.createElement("button");
        primary.className = "btn primary" + (opts.danger ? " danger" : "");
        primary.type = "button";
        if (opts.showFallback === false) actions.append(spacer, cancel, primary);
        else actions.append(fallback, spacer, cancel, primary);

        let selected = opts.items.find(i => i.key === opts.selectedKey) ?? opts.items[0];
        const buttons = new Map<string, HTMLButtonElement>();

        const refresh = () => {
            buttons.forEach((b, key) => {
                if (opts.displayOnly) return;
                b.classList.toggle("selected", key === selected?.key);
                b.setAttribute("aria-checked", key === selected?.key ? "true" : "false");
            });
            primary.textContent = selected ? opts.primaryLabel(selected) : "";
            if (selected?.warning) {
                warning.textContent = selected.warning;
                warning.style.display = "";
            } else {
                warning.style.display = "none";
            }
        };

        list.setAttribute("role", opts.displayOnly ? "list" : "radiogroup");
        if (opts.items.length === 1 || opts.displayOnly) list.classList.add("single");
        if (opts.displayOnly) list.classList.add("display-only");
        if (opts.compact) list.classList.add("compact");
        if (opts.tree) list.classList.add("tree");

        // Baum: aufgeklappte Einträge; sichtbar ist ein Eintrag, wenn alle übergeordneten aufgeklappt sind
        const byKey = new Map(opts.items.map(i => [i.key, i]));
        const expanded = new Set<string>(opts.items.filter(i => !i.depth).map(i => i.key));
        for (let p = byKey.get(selected?.parentKey ?? ""); p; p = byKey.get(p.parentKey ?? "")) expanded.add(p.key);
        const twisties = new Map<string, HTMLSpanElement>();
        const isVisible = (item: DialogItem) => {
            for (let p = byKey.get(item.parentKey ?? ""); p; p = byKey.get(p.parentKey ?? "")) {
                if (!expanded.has(p.key)) return false;
            }
            return true;
        };
        const applyTree = () => {
            if (!opts.tree) return;
            for (const item of opts.items) {
                buttons.get(item.key).style.display = isVisible(item) ? "" : "none";
                twisties.get(item.key)?.classList.toggle("open", expanded.has(item.key));
            }
        };

        for (const item of opts.items) {
            const b = document.createElement("button");
            b.type = "button";
            b.className = "item";
            b.setAttribute("role", opts.displayOnly ? "listitem" : "radio");
            if (opts.displayOnly) b.tabIndex = -1;
            const radio = document.createElement("span");
            radio.className = "radio";
            const text = document.createElement("span");
            text.className = "text";
            const t = document.createElement("span");
            t.className = "title";
            t.textContent = item.title;
            const s = document.createElement("span");
            s.className = "subtitle";
            s.textContent = item.subtitle;
            text.append(t, s);
            if (opts.tree) {
                b.style.paddingLeft = 8 + (item.depth ?? 0) * 18 + "px";
                const twisty = document.createElement("span");
                twisty.className = "twisty" + (item.hasChildren ? "" : " leaf");
                twisty.append(svgIcon("M9 6l6 6-6 6", 14));
                twisty.addEventListener("click", e => {
                    e.stopPropagation();
                    if (!e.isTrusted || !item.hasChildren) return;
                    if (expanded.has(item.key)) expanded.delete(item.key);
                    else expanded.add(item.key);
                    // Zugeklappt mit der Auswahl darin: der zugeklappte Eintrag wird ausgewählt
                    if (selected && !isVisible(selected)) selected = item;
                    applyTree();
                    refresh();
                });
                twisty.addEventListener("dblclick", e => e.stopPropagation());
                twisties.set(item.key, twisty);
                const folder = svgIcon("M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z", 16);
                folder.classList.add("folder");
                b.append(twisty, radio, folder, text);
            } else {
                b.append(radio, text);
            }
            b.title = item.subtitle ? item.title + "\n" + item.subtitle : item.title;
            if (item.badges?.length) {
                const badges = document.createElement("span");
                badges.className = "badges";
                for (const bd of item.badges) {
                    const x = document.createElement("span");
                    x.className = "badge " + bd.tone;
                    x.textContent = bd.text;
                    badges.append(x);
                }
                text.append(badges);
            }
            b.addEventListener("click", e => {
                if (!e.isTrusted || opts.displayOnly) return;
                selected = item;
                refresh();
            });
            if (!opts.danger && !opts.displayOnly) {
                // Mit Warnung (z. B. vorhandener Passkey wird ersetzt): nur über den Knopf
                b.addEventListener("dblclick", e => e.isTrusted && !item.warning && finish({ action: "ok", key: item.key }));
            }
            buttons.set(item.key, b);
            list.append(b);
        }

        const finish = (result: DialogResult) => {
            document.removeEventListener("keydown", onKey, true);
            try {
                if (layer.open) layer.close();
            } catch (e) {
                // schon geschlossen
            }
            layer.remove();
            resolve(result);
        };
        const onKey = (e: KeyboardEvent) => {
            if (!e.isTrusted) return;
            if (e.key === "Escape") {
                e.preventDefault();
                e.stopPropagation();
                finish({ action: "cancel" });
            } else if (e.key === "Enter" && selected?.warning && !opts.danger) {
                // Enter bestätigt hier nicht; auf den übrigen Knöpfen wirkt es wie gewohnt
                if (shadow.activeElement !== primary) return;
                e.preventDefault();
                e.stopPropagation();
            } else if (e.key === "Enter" && selected && !opts.danger) {
                e.preventDefault();
                e.stopPropagation();
                finish({ action: "ok", key: selected.key });
            }
        };
        primary.addEventListener("click", e => e.isTrusted && selected && finish({ action: "ok", key: selected.key }));
        cancel.addEventListener("click", e => e.isTrusted && finish({ action: "cancel" }));
        fallback.addEventListener("click", e => e.isTrusted && finish({ action: "fallback" }));
        backdrop.addEventListener("click", e => {
            if (e.isTrusted && e.target === backdrop) finish({ action: "cancel" });
        });
        document.addEventListener("keydown", onKey, true);

        // Esc schließt einen modalen Dialog von selbst; wie Abbrechen behandeln (onKey greift meist vorher)
        layer.addEventListener("cancel", e => {
            e.preventDefault();
            finish({ action: "cancel" });
        });

        dialog.append(head, question, list, warning, actions);
        if (opts.hint) {
            const hint = document.createElement("div");
            hint.className = "hint";
            hint.textContent = opts.hint;
            actions.before(hint);
        }
        backdrop.append(dialog);
        shadow.append(style, backdrop);
        layer.append(host);
        (document.body ?? document.documentElement).appendChild(layer);
        // Seiten-CSS für <dialog> neutralisieren; unser Hintergrund und Rahmen kommen aus dem Shadow DOM
        layer.setAttribute(
            "style",
            "all: initial !important; display: block !important; position: fixed !important; inset: 0 !important;" +
                " width: 100vw !important; height: 100vh !important; max-width: none !important; max-height: none !important;" +
                " margin: 0 !important; padding: 0 !important; border: 0 !important; background: transparent !important;" +
                " overflow: visible !important; z-index: 2147483647 !important;"
        );
        try {
            layer.showModal();
        } catch (e) {
            // Ohne Top Layer (sehr alte Browser): wie bisher als feste Ebene mit höchstem z-index
        }
        applyTree();
        refresh();
        // Vorauswahl in einer langen Liste sichtbar machen
        if (selected) buttons.get(selected.key)?.scrollIntoView?.({ block: "nearest" });
        // Bei Entfernen-Rückfragen steht der Fokus auf "Behalten"
        (opts.danger ? cancel : primary).focus();
    });
}
