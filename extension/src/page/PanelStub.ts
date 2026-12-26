import { configManager } from "../common/ConfigManager";
import { fieldFrameRect } from "./fieldFrame";
import { setValue } from "./OtpFields";
import { setEditableText } from "./siteFields";
import { shieldFromPage } from "./pageShield";

export class PanelStubOptions {
    id: string;
    height: number;
    width: number;
    name: string;
    autoCloseTime: number;
    legacy: boolean;

    public static MatchedLogins: PanelStubOptions = {
        id: "FerryPanelMatchedLogins",
        height: 300,
        width: 400,
        name: "matchedLoginsLegacy",
        autoCloseTime: 0,
        legacy: true
    };

    public static GeneratePasswordLegacy: PanelStubOptions = {
        id: "FerryPanelGeneratePassword",
        height: 300,
        width: 400,
        name: "generatePasswordLegacy",
        autoCloseTime: 0,
        legacy: true
    };

    public static GeneratePassword: PanelStubOptions = {
        id: "FerryPanelGeneratePassword",
        height: 500,
        width: 450,
        name: "generatePassword",
        autoCloseTime: 0,
        legacy: false
    };
}

export class PanelStub {
    private target: HTMLElement;
    private container: HTMLElement;
    private targetRelativeRect: ClientRect;
    private options: PanelStubOptions;
    private parentFrameId: number;
    private elementToRefocus: Element;
    // Zusätzliche Parameter für die Panel-Seite (z. B. "&insert=1")
    public extraQuery = "";
    // Klick auf die Seite außerhalb des Panels (nur echte Klicks, wie KeePassXC-Browser); Klicks im Panel selbst
    // landen im iframe und erreichen die Seite nicht
    public onOutsideClick: () => void = null;
    private outsideListener = (e: PointerEvent) => {
        if (!e.isTrusted || !this.container) return;
        const path = e.composedPath();
        if (path.includes(this.container) || (this.target && path.includes(this.target))) return;
        this.onOutsideClick?.();
    };

    // relatedCount: Einträge mit der Zusatzzeile "Zugehörige Domain" (je eine Zeile höher)
    constructor(options: PanelStubOptions, target: HTMLElement, parentFrameId: number, itemCount?: number, itemTexts?: string[], relatedCount = 0) {
        this.target = target;
        // Liste an einem Feld: "In dieses Feld eintragen" möglich (mittig ohne Feld nur Kopieren)
        if (target) this.extraQuery += "&target=1";
        this.options = options;
        this.parentFrameId = parentFrameId;
        // Auswahlliste nur so hoch wie nötig (Kopf + Einträge, Rest scrollt) und so breit wie der längste Eintrag
        if (options.name === "matchedLoginsLegacy" && itemCount > 0) {
            this.options = { ...options, ...PanelStub.matchedLoginsSize(itemCount, itemTexts ?? [], relatedCount) };
        }
    }

    public static matchedLoginsSize(itemCount: number, itemTexts: string[], relatedCount: number) {
        return {
            width: PanelStub.matchedLoginsWidth(itemTexts),
            height: Math.min(PanelStubOptions.MatchedLogins.height, 54 + itemCount * 53 + relatedCount * 18)
        };
    }

    // Bezugsrahmen statt eines Felds in dieser Seite (Feld in einem iframe, embeddedPanel.ts)
    public anchor: () => DOMRect = null;

    private anchorRect(): DOMRect {
        return this.anchor ? this.anchor() : this.target ? fieldFrameRect(this.target) : null;
    }

    public hasFocus(): boolean {
        return !!this.container && document.activeElement === this.container;
    }

    // Breite der Auswahlliste: längster Benutzername/Titel plus Zeilenrahmen (Symbol, Schnellknöpfe, Abstände),
    // mindestens 340 px, höchstens 560 px und nie breiter als das Fenster
    private static matchedLoginsWidth(texts: string[]): number {
        // Symbol, Abstände und der Aktionsknopf ⋯
        const ROW_CHROME = 130;
        let longest = 0;
        const context = document.createElement("canvas").getContext("2d");
        if (context) {
            context.font = '600 14px "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif';
            for (const text of texts) if (text) longest = Math.max(longest, context.measureText(text).width);
        }
        const max = Math.max(340, Math.min(560, window.innerWidth - 24));
        return Math.round(Math.min(max, Math.max(340, longest + ROW_CHROME)));
    }

    public createPanel() {
        if (this.options.name == "generatePassword") {
            this.elementToRefocus = document.activeElement;
        }
        this.container = document.createElement("div");
        const shadow = this.container.attachShadow({ mode: "closed" });
        this.container.id = this.options.id;
        const style = document.createElement("style");
        style.textContent = `:host(div) {
            display: block !important;
            position: absolute !important;
            z-index: 2147483647 !important;
            border-radius: 14px !important;
            box-shadow: 0 12px 32px rgba(15, 23, 42, 0.22), 0 2px 6px rgba(15, 23, 42, 0.12) !important;
        }`;
        shadow.appendChild(style);

        this.targetRelativeRect = this.anchorRect();
        this.positionPanel();

        const iframe = document.createElement("iframe");
        iframe.setAttribute("sandbox", "allow-scripts allow-same-origin");
        // Seiten mit Cross-Origin-Embedder-Policy laden den Rahmen sonst nicht (#87, wie Bitwarden #17649). Er bekommt
        // dadurch einen eigenen, leeren Speicher ohne Cookies; das Panel benutzt beides nicht
        iframe.setAttribute("credentialless", "");
        // Chromium ab 158: ein Sandbox-iframe darf focus() ohne eigenen Klick nur mit dieser Freigabe aufrufen; das Panel
        // markiert so den ersten Eintrag für die Pfeiltasten (wie Bitwarden, #25297). Firefox kennt die Freigabe nicht
        const chromium = chrome.runtime.getURL("").startsWith("chrome-extension:");
        iframe.setAttribute("allow", chromium ? "focus-without-user-activation" : "");
        iframe.style.setProperty("width", "100%", "important");
        iframe.style.setProperty("height", "100%", "important");
        iframe.style.setProperty("visibility", "visible", "important");
        iframe.style.setProperty("display", "block", "important");
        iframe.style.setProperty("position", "relative", "important");
        iframe.style.setProperty(
            "background-color",
            configManager.activeTheme === "dark" ? "#111827" : "#ffffff",
            "important"
        );
        iframe.setAttribute("scrolling", "no");
        if (this.options.legacy) {
            iframe.style.setProperty("border", "none", "important");
            iframe.style.setProperty("border-radius", "14px", "important");
        } else {
            iframe.style.setProperty("border", "1px solid rgba(15, 23, 42, 0.14)", "important");
            iframe.style.setProperty("border-radius", "8px", "important");
        }

        shadow.appendChild(iframe);
        const template = chrome.runtime.getURL(
            `dist/panels/panels${this.options.legacy ? "Legacy" : ""}.html`
        );
        const query = `?parentFrameId=${this.parentFrameId}&autoCloseTime=${this.options.autoCloseTime}&panel=${this.options.name}&theme=${configManager.activeTheme}${this.extraQuery}`;
        // Schlüssel für dieses Panel (background/panelTokens.ts); ohne ihn bekäme das Panel keine Daten
        chrome.runtime
            .sendMessage({ ferryPanelToken: true })
            .then((token: string) => {
                if (token && this.container) iframe.src = `${template}${query}&token=${token}`;
            })
            .catch(() => undefined);

        // Fokus im Panel (iframe) schließt keine Dialoge der Seite (#53); Klicks im iframe erreicht die Seite ohnehin
        // nicht. Fokus nicht festhalten: im Panel wird getippt
        shieldFromPage(this.container, false);
        const bodyElements = document.getElementsByTagName("body");
        if (bodyElements && bodyElements.length > 0) {
            bodyElements[0].appendChild(this.container);
        } else {
            const framesetElements = document.getElementsByTagName("frameset");
            if (framesetElements && framesetElements.length > 0) {
                framesetElements[0].insertAdjacentElement("afterend", this.container);
            }
        }
        // Erst nach dem Klick, der das Panel geöffnet hat
        if (this.onOutsideClick) setTimeout(() => document.addEventListener("pointerdown", this.outsideListener, true), 0);
    }

    public updateBoundingClientRect() {
        const oldRect = this.targetRelativeRect;
        this.targetRelativeRect = this.anchorRect();

        if (
            oldRect.top != this.targetRelativeRect.top ||
            oldRect.bottom != this.targetRelativeRect.bottom ||
            oldRect.left != this.targetRelativeRect.left ||
            oldRect.right != this.targetRelativeRect.right
        ) {
            this.positionPanel();
        }
    }

    private centerPanel() {
        const set = (name: string, value: number) => this.container.style.setProperty(name, value + "px", "important");
        set("width", this.options.width);
        set("height", this.options.height);
        set("top", (window.innerHeight - this.options.height) / 2 + window.scrollY);
        set("left", (window.innerWidth - this.options.width) / 2 + window.scrollX);
    }

    private positionPanel() {
        if (!this.targetRelativeRect) {
            this.centerPanel();
            return;
        }
        const preferredContainerHeight = this.options.height;
        let containerHeight = preferredContainerHeight;
        const containerWidth = this.options.width;
        let positionAbove = false;

        const targetTop = this.targetRelativeRect.top + window.scrollY;
        const targetBottom = this.targetRelativeRect.bottom + window.scrollY;
        const preferredArrowXCoord = this.targetRelativeRect.right - 12;

        const preferredBottom = this.targetRelativeRect.bottom + preferredContainerHeight;
        if (preferredBottom > window.innerHeight) {
            const preferredTop = this.targetRelativeRect.top - preferredContainerHeight;
            if (preferredTop >= 0) {
                positionAbove = true;
            } else {
                const overflowBottom = preferredBottom - window.innerHeight;
                const overflowTop = -preferredTop;
                if (overflowBottom > overflowTop) {
                    positionAbove = true;
                    containerHeight = preferredContainerHeight - overflowTop;
                } else {
                    containerHeight = preferredContainerHeight - overflowBottom;
                }
            }
        }

        // Move as far left as possible while keeping the KeePassFerry icon above the container and not
        // going beyond the left edge of the target. We assume the KeePassFerry icon is always visible because
        // the user has had to interact with the button initially. That assumption won't always hold
        // - e.g. in very narrow screens with keyboard activation or some later window or DOM adjustments but this should
        // be an edge case that users can work around until we have more time to extend support to those scenarios.
        const targetWidth = preferredArrowXCoord - this.targetRelativeRect.left;
        let relativeLeft: number;
        if (targetWidth < containerWidth) {
            relativeLeft = Math.min(
                this.targetRelativeRect.left,
                window.innerWidth - containerWidth
            );
        } else {
            relativeLeft = preferredArrowXCoord - containerWidth;
        }

        const top = positionAbove ? targetTop - containerHeight - 6 : targetBottom + 6;
        const left = relativeLeft + window.scrollX;
        this.container.style.setProperty("width", containerWidth + "px", "important");
        this.container.style.setProperty("height", containerHeight + "px", "important");
        this.container.style.setProperty("top", top + "px", "important");
        this.container.style.setProperty("left", left + "px", "important");
    }

    // Aktionsansicht der Liste: andere Höhe (0 = ursprüngliche)
    private baseHeight: number = null;
    public resize(height: number, asListHeight = false) {
        if (!this.container) return;
        if (asListHeight) this.baseHeight = height;
        if (this.baseHeight === null) this.baseHeight = this.options.height;
        this.options = { ...this.options, height: height > 0 ? height : this.baseHeight };
        this.positionPanel();
    }

    // Wert in das Feld eintragen, an dem die Liste hängt (wie "Einmalcode" im Rechtsklick-Menü)
    public fillTarget(value: string, how: string): boolean {
        const target = this.target as HTMLInputElement;
        if (target?.isContentEditable && target.isConnected) {
            setEditableText(target, value, how);
            return true;
        }
        if (!(target instanceof HTMLInputElement) || !target.isConnected) return false;
        setValue(target, value, how);
        return true;
    }

    public closePanel() {
        document.removeEventListener("pointerdown", this.outsideListener, true);
        const panel = document.getElementById(this.options.id);
        if (panel) panel.parentNode.removeChild(panel);
        if (this.elementToRefocus) {
            try {
                (this.elementToRefocus as HTMLElement).focus();
            } catch {
                // Expected if activeElement was not actually an HTMLElement
            }
        }
    }
}
