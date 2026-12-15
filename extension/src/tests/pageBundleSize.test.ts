import { describe, expect, it } from "vitest";
import { existsSync, readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";

/*
Das Seitenskript läuft in jedem Tab und jedem iframe (Issue #70). Domainliste (Public Suffix List, 366 KB) und
Website-Listen (siteData) gehören nur in den Hintergrund; die Seite bekommt ihre Domain beim Verbinden.
Prüft die relativen Importe ab page/page.ts.
*/

function reachable(entry: string): Set<string> {
    const seen = new Set<string>();
    const todo = [resolve(entry)];
    while (todo.length) {
        const file = todo.pop();
        if (seen.has(file)) continue;
        seen.add(file);
        if (!/\.(ts|js)$/.test(file)) continue;
        const text = readFileSync(file, "utf8");
        for (const m of text.matchAll(/(?:import|export)\s[^;]*?from\s+"(\.[^"]+)"|import\s+"(\.[^"]+)"/g)) {
            const spec = (m[1] ?? m[2]).replace(/\?raw$/, "");
            const base = resolve(dirname(file), spec);
            const hit = [base, base + ".ts", base + "/index.ts", base + ".js"].find(p => existsSync(p) && !p.endsWith("/"));
            if (hit) todo.push(hit);
        }
    }
    return seen;
}

describe("Seitenskript ohne Listen", () => {
    const files = [...reachable("src/page/page.ts")].map(f => f.replace(/\\/g, "/"));

    it("findet die Module des Seitenskripts", () => {
        expect(files.some(f => f.endsWith("page/formFilling.ts"))).toBe(true);
        expect(files.length).toBeGreaterThan(20);
    });

    it("lädt keine Public Suffix List", () => {
        expect(files.filter(f => /common\/psl\.ts$|public_suffix_list/.test(f))).toEqual([]);
    });

    it("lädt keine Website-Listen aus siteData", () => {
        expect(files.filter(f => /\/siteData\//.test(f))).toEqual([]);
    });
});
