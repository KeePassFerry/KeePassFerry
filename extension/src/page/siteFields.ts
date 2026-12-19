import { markKpfFilled } from "./OtpFields";
import { isVisible } from "./visibility";

/*
siteFields.ts: Websites, deren Anmeldefeld kein <input> ist, sondern ein bearbeitbarer Textbereich
(<div contenteditable="true">). Nur für die hier eingetragenen Websites; überall sonst bleiben solche Bereiche
(Mail, Chat, Kommentare) unbeachtet. Ausgefüllt wird nur, wenn der Nutzer einen Eintrag auswählt.
*/

interface SiteField {
    // Host der Website, Subdomains eingeschlossen
    host: string;
    selector: string;
    // Beschriftung über dem Feld; dieselbe Website nutzt solche Bereiche auch außerhalb der Anmeldung
    label: RegExp;
}

const SITE_FIELDS: SiteField[] = [
    {
        host: "anton.app",
        selector: ".divEditable[contenteditable=true]",
        label: /anmelde-?code|login[- ]?code|nutzername|benutzername|user ?name|passwor[td]/i
    }
];

const MAX_LABEL_LENGTH = 300;

// Text eines Bereichs ohne den Inhalt des Felds und ohne Stilangaben und Skripte
function textAround(area: Element, field: HTMLElement): string {
    let text = "";
    const walker = document.createTreeWalker(area, NodeFilter.SHOW_TEXT);
    while (walker.nextNode() && text.length <= MAX_LABEL_LENGTH) {
        const node = walker.currentNode;
        if (field.contains(node) || node.parentElement?.closest("style, script")) continue;
        text += node.textContent;
    }
    return text.trim();
}

// Beschriftung: Text des nächsten umgebenden Bereichs, der neben dem Feld noch Text enthält
function labelOf(field: HTMLElement): string {
    for (let area = field.parentElement; area && area !== document.documentElement; area = area.parentElement) {
        const text = textAround(area, field);
        if (text) return text.length <= MAX_LABEL_LENGTH ? text : "";
    }
    return "";
}

export function findSiteField(host = window.location.hostname, doc: Document = document): HTMLElement {
    const site = SITE_FIELDS.find(s => host === s.host || host.endsWith("." + s.host));
    if (!site) return null;
    const fields = Array.from(doc.querySelectorAll<HTMLElement>(site.selector));
    return fields.find(el => isVisible(el) && site.label.test(labelOf(el))) ?? null;
}

// Ein einziges Feld für Code, E-Mail oder Benutzername: Benutzername des Eintrags, ohne Benutzernamen das Passwort
// (dort steht der Anmelde-Code)
export function valueForSiteField(username: string, password: string): string {
    return username || password || "";
}

// Ersetzt den Inhalt wie eine Eingabe des Nutzers, damit die Seite die Änderung mitbekommt
export function setEditableText(el: HTMLElement, value: string, how: string) {
    markKpfFilled(el, value, how);
    el.focus();
    const range = document.createRange();
    range.selectNodeContents(el);
    const selection = window.getSelection();
    selection.removeAllRanges();
    selection.addRange(range);
    const inserted = typeof document.execCommand === "function" && document.execCommand("insertText", false, value);
    if (inserted && (el.textContent ?? "").trim() === value.trim()) return;
    el.textContent = value;
    el.dispatchEvent(new InputEvent("input", { bubbles: true, inputType: "insertText", data: value }));
}
