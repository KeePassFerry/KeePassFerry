import { pageDiag } from "./ferryDiagPage";

/*
pageLoad.ts: Aufwand von KeePassFerry in diesem Frame für das Diagnoseprotokoll (Issue #70, „Browser wirkt schwer“).
Zählt Dauer und Anzahl der Arbeitsschritte (Felder suchen, Zwei-Faktor-Einrichtung, Seitenänderungen) und schreibt
je Frame eine Zeile „seiten-last“ nach 20 s, auch für kleine iframes (Summe je Tab im Protokoll nachrechenbar).
Die Ladezeit des Skripts selbst ist von hier aus nicht messbar. Nie Inhalte, nur Zeiten und Zähler.
*/

const started = performance.now();
const work: Record<string, { n: number; ms: number }> = {};
let initMs = 0;
let reportTimer: number = null;

export function timeWork<T>(name: string, fn: () => T): T {
    const t = performance.now();
    try {
        return fn();
    } finally {
        addWork(name, performance.now() - t);
    }
}

export function addWork(name: string, ms: number) {
    const entry = (work[name] ??= { n: 0, ms: 0 });
    entry.n++;
    entry.ms += ms;
}

// Ende des synchronen Starts des Seitenskripts
export function markInitDone() {
    initMs = performance.now() - started;
}

function report() {
    const main = window.top === window;
    const arbeit: Record<string, string> = {};
    for (const [k, w] of Object.entries(work)) arbeit[k] = w.n + "x " + Math.round(w.ms) + " ms";
    pageDiag("seiten-last", {
        frame: main ? "haupt" : "iframe",
        iframes: main ? document.querySelectorAll("iframe").length : undefined,
        startMs: Math.round(initMs),
        gesamtMs: Math.round(initMs + Object.values(work).reduce((s, w) => s + w.ms, 0)),
        arbeit
    });
}

export function scheduleLoadReport() {
    if (reportTimer !== null) clearTimeout(reportTimer);
    reportTimer = window.setTimeout(report, 20000);
}
