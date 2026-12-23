import { displayDomains } from "../common/displayDomain";
import type { Embedding } from "../common/Embedding";

const ICON_WARNING = "M12 4 2.8 20h18.4L12 4zm0 6v4.5m0 2.5v.01";

// Hinweis über der Liste: wessen Anmeldung es ist und in welcher Website sie steckt
export function embeddingNotice(embedding: Embedding): HTMLElement {
    const notice = document.createElement("div");
    notice.className = "ferry-embedding";
    notice.setAttribute("role", "note");
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("aria-hidden", "true");
    const path = document.createElementNS("http://www.w3.org/2000/svg", "path");
    path.setAttribute("d", ICON_WARNING);
    svg.appendChild(path);
    const text = document.createElement("div");
    const title = document.createElement("strong");
    title.textContent = $STRF(embedding.sandboxed ? "ferry_sandbox_title" : "ferry_embedding_title", [displayDomains(embedding.site)]);
    text.append(title, $STRF(embedding.sandboxed ? "ferry_sandbox_text" : "ferry_embedding_text", [displayDomains(embedding.top)]));
    notice.append(svg, text);
    return notice;
}
