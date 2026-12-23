import { isMasked } from "../common/submittedLogin";
import { isOtpField, markKpfFilled, setValue } from "./OtpFields";
import { Field } from "../common/model/Field";
import { findPasswordField, findUsernameField } from "./loginFields";
import { isVisible } from "./visibility";
import type { ContextFieldResult, PageFieldKind, PageFieldKinds, PageFieldTarget } from "../common/AddonMessage";

/*
fieldFill.ts: Einzelnes Feld aus dem Popup füllen (Knopf "In die Seite eintragen" neben Kopieren).
Benutzer- und Passwortfeld nach denselben Regeln wie die Feldsymbole (loginFields.ts), nur wirklich sichtbare Felder; Codefelder übernimmt OtpFields.
*/

export function availableFieldKinds(hasOtpTarget: boolean): PageFieldKinds {
    return { username: !!findUsernameField(document, isVisible), password: !!findPasswordField(document, isVisible), otp: hasOtpTarget };
}

// Kontextmenü "Einfügen": das Feld, in das zuletzt rechts geklickt wurde (auch nicht erkannte Felder, auch im Shadow DOM)
let contextTarget: HTMLInputElement | HTMLTextAreaElement = null;
const NO_TEXT_TYPES = ["button", "checkbox", "color", "file", "hidden", "image", "radio", "range", "reset", "submit"];

export function trackContextTarget() {
    document.addEventListener(
        "contextmenu",
        e => {
            const t = e.composedPath()[0];
            const isText =
                t instanceof HTMLTextAreaElement ||
                (t instanceof HTMLInputElement && !NO_TEXT_TYPES.includes(t.type.toLowerCase()));
            contextTarget = isText && !t.disabled && !t.readOnly ? t : null;
        },
        true
    );
}

// Wert in das zuletzt rechts angeklickte Feld eintragen; true, wenn es das Feld noch gibt
export function fillContextTarget(value: string): boolean {
    const el = contextTarget;
    if (!el?.isConnected || value == null) return false;
    el.focus();
    // Über den nativen Setter, damit React/Vue die Änderung mitbekommen
    const proto = el instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
    const setter = Object.getOwnPropertyDescriptor(proto, "value")?.set;
    if (setter) setter.call(el, value);
    else el.value = value;
    markKpfFilled(el, value, "kontextmenü");
    el.dispatchEvent(new Event("input", { bubbles: true }));
    el.dispatchEvent(new Event("change", { bubbles: true }));
    return true;
}

// Kontextmenü "Dieses Feld zum Eintrag hinzufügen": Feld und Wert für das Bearbeiten-Fenster. Ohne "id" und "name" ließe
// es sich später nicht wiederfinden; Codefelder füllt KeePassFerry über den Zwei-Faktor-Schlüssel des Eintrags
export function describeContextTarget(): ContextFieldResult {
    const el = contextTarget;
    if (!(el instanceof HTMLInputElement) || !el.isConnected) return { problem: "noTarget" };
    if (!el.id && !el.name) return { problem: "noIdentifier" };
    if (isOtpField(el)) return { problem: "otp" };
    // Die Seite zeigt nur Sternchen oder Punkte als Inhalt: Der echte Wert steht nicht im Feld
    if (isMasked(el.value)) return { problem: "masked" };
    const field = Field.fromDOM(el, el.type.toLowerCase(), el.value);
    return { field: new Field({ ...field, name: (field.name || el.placeholder || el.id).trim().slice(0, 60) }) };
}

// Eigenes Feld des Eintrags (#64): sichtbares, beschreibbares Eingabefeld mit dieser id bzw. diesem name.
// Die id gilt vor dem name, wie beim Ausfüllen eigener Felder
const TARGET_TAGS = "input, textarea, select";
export function findTargetField(target: PageFieldTarget): HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement {
    if (!target?.id && !target?.name) return null;
    const usable = (el: Element) =>
        (el instanceof HTMLInputElement || el instanceof HTMLTextAreaElement || el instanceof HTMLSelectElement) &&
        !NO_TEXT_TYPES.includes((el as HTMLInputElement).type?.toLowerCase()) &&
        !el.disabled &&
        !(el as HTMLInputElement).readOnly &&
        isVisible(el);
    const candidates: Element[] = [];
    if (target.id) candidates.push(document.getElementById(target.id));
    if (target.name) candidates.push(...Array.from(document.getElementsByName(target.name)));
    const el = candidates.find(c => c?.matches?.(TARGET_TAGS) && usable(c));
    return (el as HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement) ?? null;
}

export function fillTargetField(target: PageFieldTarget, value: string): boolean {
    const el = findTargetField(target);
    if (!el || value == null) return false;
    setValue(el, value);
    return true;
}

// Benutzername oder Passwort eintragen; true, wenn ein Feld gefüllt wurde
export function fillFieldKind(kind: PageFieldKind, value: string): boolean {
    const el = kind === "password" ? findPasswordField(document, isVisible) : kind === "username" ? findUsernameField(document, isVisible) : null;
    if (!el || value == null) return false;
    setValue(el, value);
    return true;
}
