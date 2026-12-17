import { resolve } from "path";
import { bgCyan, black } from "kolorist";
import * as url from "url";
const __dirname = url.fileURLToPath(new URL(".", import.meta.url));

export const port = parseInt(process.env.PORT || "") || 3303;
export const r = (...args: string[]) => resolve(__dirname, "..", ...args);
export const isDev = process.env.NODE_ENV !== "production";
// Vorabversion: eigener Store-Eintrag "KeePassFerry Prerelease"
export const isPrerelease = process.env.VITE_KEE_CHANNEL === "prerelease";
export const isChrome = process.env.BROWSER_TARGET === "chrome";

export function log(name: string, message: string) {
  console.log(black(bgCyan(` ${name} `)), message);
}
