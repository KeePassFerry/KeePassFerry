// Spielwiese für KeePassFerry: liefert den Ordner public/ unter http://127.0.0.1:8080/ aus.
// Ohne Abhängigkeiten (nur Node.js), nur auf diesem Rechner erreichbar. Anderer Port: PORT=8081 node server.mjs
import { createServer } from "node:http";
import { readFile } from "node:fs/promises";
import { extname, join, normalize, sep } from "node:path";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("./public", import.meta.url));
const port = Number(process.env.PORT) || 8080;
const types = {
    ".html": "text/html; charset=utf-8",
    ".js": "text/javascript; charset=utf-8",
    ".css": "text/css; charset=utf-8",
    ".svg": "image/svg+xml",
    ".png": "image/png"
};

createServer(async (req, res) => {
    let path;
    let headers;
    try {
        const url = new URL(req.url, "http://127.0.0.1");
        path = decodeURIComponent(url.pathname);
        // ?sandbox=1: ganze Seite per Content-Security-Policy in einer Sandbox
        headers = url.searchParams.has("sandbox") ? { "Content-Security-Policy": "sandbox allow-scripts allow-forms" } : {};
        // ?isoliert=1: Seite lädt fremde Rahmen nur mit deren Zustimmung (cross-origin isolated)
        if (url.searchParams.has("isoliert")) {
            headers["Cross-Origin-Embedder-Policy"] = "require-corp";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
        }
    } catch (e) {
        res.writeHead(400).end();
        return;
    }
    const file = normalize(join(root, path.endsWith("/") ? path + "index.html" : path));
    // Nichts außerhalb von public/ ausliefern
    if (file !== root && !file.startsWith(root + sep)) {
        res.writeHead(403).end();
        return;
    }
    try {
        const body = await readFile(file);
        res.writeHead(200, { "Content-Type": types[extname(file)] ?? "application/octet-stream", "Cache-Control": "no-store", ...headers });
        res.end(body);
    } catch (e) {
        res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" }).end("Nicht gefunden");
    }
}).listen(port, "127.0.0.1", () => {
    console.log(`Spielwiese läuft: http://127.0.0.1:${port}/  (beenden mit Strg+C)`);
});
