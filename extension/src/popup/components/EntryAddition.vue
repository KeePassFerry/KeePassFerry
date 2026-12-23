<template>
    <div ref="group" class="ferry-group">
        <div class="ferry-group-title">{{ $i18n("ferry_extras_heading") }}</div>
        <div
            v-for="r of listedRows" :key="r.key" class="ferry-extra" :class="{ removed: r.removed }">
            <span class="ferry-extra-icon">
                <tabler-paperclip v-if="r.type === 'attachment'" class="ferry-ico" />
                <tabler-shield-lock v-else-if="r.type === 'totp' || r.type === 'otp'" class="ferry-ico" />
                <tabler-fingerprint v-else-if="r.type === 'passkey'" class="ferry-ico" />
                <tabler-note v-else-if="r.type === 'notes'" class="ferry-ico" />
                <tabler-lock v-else-if="shownProtected(r)" class="ferry-ico" />
                <tabler-text-caption v-else class="ferry-ico" />
            </span>
            <span v-if="renaming === r.key" class="ferry-extra-text">
                <v-text-field
                    ref="rename" v-model="renameValue" density="compact" hide-details autofocus
                    :label="$i18n('ferry_add_image_name')" @keyup.enter.stop="finishRename(r)" @keyup.esc.stop="renaming = null"
                    @blur="finishRename(r)" />
            </span>
            <span
                v-else class="ferry-extra-text" :class="{ clickable: canOpen(r) }" :role="canOpen(r) ? 'button' : undefined"
                :tabindex="canOpen(r) ? 0 : undefined" @click="openRow(r)" @keyup.enter.stop="openRow(r)">
                <span class="ferry-extra-name">
                    {{ shownName(r) }}
                    <span
                        v-if="r.stringName || (r.linked && !r.unlink)" class="ferry-badge" @mouseenter="badgeHover = r.key"
                        @mouseleave="badgeHover = null">
                        <!-- Feld von der Seite: Verknüpfung erst mit "Speichern" -->
                        {{ r.pageFieldUuid ? $i18n("ferry_extras_linking") : $i18n("ferry_extras_linked") }}
                        <v-tooltip v-if="linkLabel(r)" location="top" activator="parent">
                            {{ $i18n(r.pageFieldUuid ? "ferry_extras_linking_tooltip" : "ferry_extras_linked_tooltip", [linkLabel(r)]) }}
                        </v-tooltip>
                    </span>
                    <span v-else-if="r.isNew" class="ferry-badge">{{ $i18n("ferry_extras_new") }}</span>
                    <span v-if="(r.newValue !== undefined || r.newName !== undefined || r.unlink || r.replacedBy) && !r.removed" class="ferry-badge">{{ $i18n("ferry_extras_changed") }}</span>
                    <span v-if="r.removed" class="ferry-badge warn">{{ $i18n("ferry_extras_removed") }}</span>
                </span>
                <span v-if="r.sub" class="ferry-extra-sub">
                    {{ r.sub }}
                </span>
                <span v-if="r.converts" class="ferry-extra-sub wrap">{{ $i18n(keePassCanUse(r.uri) ? "ferry_otp_converting" : "ferry_otp_converting_otp_only") }}</span>
                <v-tooltip v-if="canOpen(r)" :disabled="badgeHover === r.key" location="top" activator="parent">{{ openLabel(r) }}</v-tooltip>
            </span>
            <button
                v-if="r.isNew && r.type === 'attachment' && renaming !== r.key" type="button" class="ferry-ib"
                :aria-label="$i18n('ferry_extras_rename')" @click="startRename(r)">
                <tabler-pencil class="ferry-ico" />
                <v-tooltip location="start" activator="parent">{{ $i18n("ferry_extras_rename") }}</v-tooltip>
            </button>
            <!-- Schlüssel von KeeOtp oder KeeTrayTOTP: Umwandlung vormerken, "Rückgängig" nimmt sie zurück -->
            <button
                v-if="r.otpLegacy && !r.removed && !r.replacedBy" type="button" class="ferry-ib" :class="{ blocked: !historyKept }"
                :aria-disabled="!historyKept ? 'true' : undefined" :aria-label="convertTooltip()" @click="convertOtp()">
                <tabler-refresh class="ferry-ico" />
                <v-tooltip location="start" activator="parent" max-width="260">{{ convertTooltip() }}</v-tooltip>
            </button>
            <button
                v-if="r.type === 'otp' && !r.removed" type="button" class="ferry-ib"
                :class="{ active: replacingOtp, blocked: !r.replacedBy && !historyKept }"
                :aria-disabled="!r.replacedBy && !historyKept ? 'true' : undefined" :aria-label="replaceTooltip(r)"
                @click="startReplaceOtp(r)">
                <tabler-pencil class="ferry-ico" />
                <v-tooltip location="start" activator="parent" max-width="260">{{ replaceTooltip(r) }}</v-tooltip>
            </button>
            <button
                v-if="(r.type === 'notes' || r.type === 'field') && !r.removed" type="button" class="ferry-ib"
                :class="{ active: editing?.key === r.key }" :aria-label="$i18n('ferry_extras_edit')" @click="startEdit(r)">
                <tabler-pencil class="ferry-ico" />
                <v-tooltip location="start" activator="parent">{{ $i18n("ferry_extras_edit") }}</v-tooltip>
            </button>
            <button
                type="button" class="ferry-ib" :class="{ danger: !r.removed && !r.replacedBy && !blocked(r), blocked: blocked(r) }"
                :aria-disabled="blocked(r) ? 'true' : undefined"
                :aria-label="removeTooltip(r)" @click="toggleRow(r)">
                <tabler-arrow-back-up v-if="r.removed || r.replacedBy" class="ferry-ico" />
                <tabler-trash v-else class="ferry-ico" />
                <v-tooltip location="start" activator="parent" max-width="260">
                    {{ removeTooltip(r) }}
                </v-tooltip>
            </button>
        </div>
        <div v-if="unsupported" class="ferry-extra-empty">{{ $i18n("ferry_extras_unsupported") }}</div>
        <div v-else-if="!rows.length && !adding" class="ferry-extra-empty">{{ $i18n("ferry_extras_empty") }}</div>

        <div v-if="editing" ref="editForm" class="ferry-add-form">
            <div class="ferry-add-head">
                <span class="ferry-add-title">{{ editFromAdd
                    ? $i18n("ferry_extras_add_page_heading", [editing.pageName])
                    : $i18n("ferry_extras_edit_heading", [shownName(editingNow)]) }}</span>
                <button type="button" class="ferry-ib" :aria-label="$i18n('cancel')" @click="cancelEdit">
                    <tabler-x class="ferry-ico" />
                    <v-tooltip location="bottom" activator="parent">{{ $i18n("cancel") }}</v-tooltip>
                </button>
            </div>
            <!-- Neues Feld von der Seite: in ein neues Stringfeld oder in ein vorhandenes ("Wert aus", wie im Plugin) -->
            <v-select
                v-if="editing.pageLinkable && linkTargets(editing).length > 1" :model-value="editLink" :items="linkTargets(editing)"
                :item-props="linkItemProps" :label="$i18n('ferry_extras_value_from')" hide-details class="mb-2" @update:model-value="editLinkChanged" />
            <!-- Gespeichertes Stringfeld mit Formularfeld der Seite: Zuordnung lösen (Wert bleibt) oder zurücknehmen -->
            <div v-if="editing.linked && !editing.pageFieldUuid" class="ferry-link-state" :class="{ unlinking: editUnlink }">
                <tabler-link-off v-if="editUnlink" class="ferry-ico" />
                <tabler-link v-else class="ferry-ico" />
                <span class="ferry-link-text">
                    {{ editUnlink ? $i18n("ferry_extras_unlinking", [linkLabel(editing)]) : $i18n("ferry_extras_linked_tooltip", [linkLabel(editing)]) }}
                </span>
                <v-btn variant="tonal" color="primary" @click="editUnlink = !editUnlink">
                    {{ editUnlink ? $i18n("ferry_extras_unlink_undo") : $i18n("ferry_extras_unlink") }}
                </v-btn>
            </div>
            <v-text-field
                v-if="renameTarget || newStringEdit" v-model="editName" :label="$i18n('ferry_extras_field_name')" hide-details="auto"
                :error-messages="editNameError" class="mb-2" />
            <v-textarea
                ref="editValue" v-model="editValue" :label="$i18n('ferry_add_value')" rows="3" auto-grow max-rows="14"
                hide-details="auto" :error-messages="editPlaceholder ? [$i18n('ferry_placeholder_field')] : []" autofocus
                class="ferry-compact-text" />
            <div v-if="editing.type === 'notes' && !editValue.trim() && !editing.isNew" class="ferry-hint">
                {{ $i18n("ferry_extras_notes_cleared") }}
            </div>
            <div class="ferry-add-row">
                <v-checkbox
                    v-if="editing.type === 'field' && !editing.pageFieldUuid && (editing.isNew || protectionSupported)" v-model="editProtect"
                    :label="$i18n('ferry_add_protect')" hide-details />
                <v-spacer />
                <v-btn variant="tonal" color="primary" :disabled="!canApplyEdit" @click="applyEdit">
                    {{ $i18n("ferry_extras_apply") }}
                </v-btn>
            </div>
        </div>

        <button v-if="!editing && !adding && !unsupported" type="button" class="ferry-add-open" @click="openAdd">
            <tabler-plus class="ferry-ico" />
            {{ $i18n("ferry_add_open") }}
        </button>

        <div v-else-if="adding && !editing" class="ferry-add-form" @pointerenter="checkClipboard">
            <div class="ferry-add-head">
                <span class="ferry-add-title">{{ $i18n(replacingOtp ? "ferry_add_totp_replace_heading" : "ferry_add_heading") }}</span>
                <button type="button" class="ferry-ib" :aria-label="$i18n('cancel')" @click="closeAdd">
                    <tabler-x class="ferry-ico" />
                    <v-tooltip location="bottom" activator="parent">{{ $i18n("cancel") }}</v-tooltip>
                </button>
            </div>
            <v-select
                v-if="!replacingOtp" v-model="kind" :items="kindItems" :label="$i18n('ferry_add_kind')" hide-details class="mb-2"
                @update:model-value="kindChanged" />
            <v-text-field
                v-if="kind === 'image'" v-model="imageName" :label="$i18n('ferry_add_image_name')"
                :placeholder="$i18n('ferry_add_image_name_hint')" persistent-placeholder hide-details class="mb-1" />
            <AttachmentPaste
                v-if="kind === 'image'"
                :uuid="uuid" :db-file-name="dbFileName" :title="title" :initial-file="pendingImage"
                @ready="readyImage = $event" />
            <div v-if="kind === 'image'" class="ferry-add-row">
                <v-spacer />
                <v-btn variant="tonal" color="primary" :disabled="!readyImage" @click="stageImage(readyImage)">
                    {{ $i18n("ferry_add_button") }}
                </v-btn>
            </div>
            <template v-else>
                <v-text-field
                    v-if="kind === 'custom'" v-model="name"
                    :label="$i18n('ferry_add_name')" hide-details class="mb-2" />
                <div @paste="onValuePaste">
                    <v-textarea
                        ref="value" v-model="value" :label="$i18n('ferry_add_value')"
                        :placeholder="$i18n(kind === 'totp' ? 'ferry_add_totp_paste_hint' : 'ferry_add_paste_hint')"
                        rows="2" auto-grow hide-details="auto" :error-messages="addPlaceholder ? [$i18n('ferry_placeholder_field')] : []"
                        class="ferry-compact-text" @update:model-value="onValueChanged" />
                </div>
                <!-- Nur beim Zwei-Faktor-Schlüssel (wie bei "Bild"): Zwischenablage, Datei oder Hineinziehen, Bilder werden
                     auf einen QR-Code geprüft. Text fügen Strg+V und das Kontextmenü ein. "Aus Zwischenablage" gesperrt,
                     wenn dort nachweislich kein Schlüssel/QR-Code liegt (ohne Erlaubnis unbekannt: aktiv) -->
                <div
                    v-if="kind === 'totp'" class="ferry-qr-zone" :class="{ active: dropActive }" tabindex="0" role="group"
                    :aria-label="$i18n('ferry_add_totp_zone_hint')" @paste="onValuePaste" @pointerenter="checkClipboard"
                    @dragover.prevent="dropActive = true" @dragleave="dropActive = false" @drop.prevent="onValueDrop">
                    <tabler-qrcode class="ferry-ico ferry-qr-zone-icon" />
                    <div class="ferry-qr-zone-body">
                        <span>{{ $i18n("ferry_add_totp_zone_hint") }}</span>
                        <div class="ferry-paste-actions">
                            <v-btn size="small" variant="text" color="primary" :disabled="clipboardHasKey === false" @click="pasteText">
                                <tabler-clipboard-text class="ferry-ico mr-1" />
                                {{ $i18n("ferry_paste_clipboard") }}
                            </v-btn>
                            <v-btn size="small" variant="text" color="primary" @click="($refs.qrFile as HTMLInputElement).click()">
                                <tabler-folder-open class="ferry-ico mr-1" />
                                {{ $i18n("ferry_choose_file") }}
                            </v-btn>
                        </div>
                    </div>
                    <input ref="qrFile" type="file" accept="image/*" hidden @change="onQrFileChosen" />
                </div>
                <div v-if="clipboardNotice" class="ferry-hint">{{ clipboardNotice }}</div>
                <div v-if="kind === 'totp' && value && !totpUri" class="ferry-hint err">{{ $i18n("ferry_add_totp_invalid") }}</div>
                <div v-else-if="looksLikeTotp" class="ferry-hint">
                    <tabler-shield-lock class="ferry-ico ferry-hint-icon" />
                    <span>{{ $i18n("ferry_add_maybe_totp") }}</span>
                    <v-btn size="x-small" variant="text" color="primary" @click="switchToTotp">
                        {{ $i18n("ferry_add_kind_totp") }}
                    </v-btn>
                </div>
                <div class="ferry-add-row">
                    <v-checkbox
                        v-if="kind === 'custom'" v-model="protect"
                        :label="$i18n('ferry_add_protect')" hide-details />
                    <v-spacer />
                    <v-btn variant="tonal" color="primary" :disabled="!canAdd" @click="addText">
                        {{ $i18n(replacingOtp ? "ferry_extras_apply" : "ferry_add_button") }}
                    </v-btn>
                </div>
            </template>
        </div>
        <div v-if="!unsupported" class="ferry-add-note">{{ $i18n("ferry_add_saved_directly") }}</div>
    </div>
    <div v-if="error" class="ferry-hint err">{{ error }}</div>
    <ExtraPreview
        :open="preview.open" :title="preview.title" :blob="preview.blob" :text="preview.text" :external="preview.external" :editable="!!preview.editKey" @edit="editFromPreview"
        @close="closePreview" @open-external="openExternal(preview.title)" />
</template>

<script lang="ts">
import AttachmentPaste from "./AttachmentPaste.vue";
import ExtraPreview from "./ExtraPreview.vue";
import { fillPageField, pageFieldKinds } from "../pageFields";
import { decodeOtpQr } from "../otpQr";
import { readClipboard, watchClipboard } from "../clipboard";
import {
    canOpenExternally, formatSize, takeAddition, takeExtraEdit, isImageName, loadAttachment, loadFieldValue, openAttachmentExternally, saveBlob
} from "../extras";
import { mapActions, mapState } from "pinia";
import useStore from "../../store";
import type { AdditionDraft, SaveState } from "../../common/SaveState";
import type { Field } from "../../common/model/Field";
import { sameFieldTarget } from "../../common/fieldLocators";
import { isNewPlaceholder } from "../../common/placeholders";

// "Hinzufügen" im Bearbeiten-Fenster: Wiederherstellungscode, Zwei-Faktor-Schlüssel, Notiz, eigenes Feld oder Bild.
// Hinzugefügtes und Entferntes wird nur vorgemerkt (Liste "Im Eintrag" mit Neu/Wird entfernt) und erst mit
// "Speichern" im Bearbeiten-Fenster über commit() ins Plugin geschrieben; "Abbrechen" verwirft alles.
const OTPAUTH_RE = /^otpauth:\/\/totp\/\S+$/i;
const SECRET_RE = /^[A-Z2-7]{16,128}=*$/;

// otp/passkey: vorhandener Zwei-Faktor-Schlüssel bzw. Passkey (nur entfernbar), totp: neu hinzugefügter Schlüssel
type RowType = "field" | "attachment" | "notes" | "totp" | "otp" | "passkey";

interface Row {
    key: string;
    type: RowType;
    name: string;
    sub: string;
    isProtected?: boolean;
    isNew?: boolean;
    removed?: boolean;
    // Vorgemerkte Daten (nur bei isNew)
    value?: string;
    uri?: string;
    fileName?: string;
    data?: string;
    blob?: Blob;
    // Geänderter Wert eines vorhandenen Felds bzw. der Notizen (wird mit "Speichern" geschrieben)
    newValue?: string;
    // Neuer Name eines vorhandenen Stringfelds (wird mit "Speichern" geschrieben)
    newName?: string;
    // Geänderter Schutz eines vorhandenen Felds (wird mit "Speichern" geschrieben)
    newProtect?: boolean;
    // Von der Seite übernommenes Feld (Field.fromPage): Wert und Entfernen gehören dem Bearbeiten-Fenster
    pageFieldUuid?: string;
    // Neues Feld von der Seite (Text oder Passwort), das sich mit einem vorhandenen Stringfeld verknüpfen lässt
    pageLinkable?: boolean;
    // Name der Seite für "Neues Stringfeld" und das gewählte vorhandene Stringfeld
    pageName?: string;
    stringName?: string;
    // Vorhandenes Stringfeld, dem schon ein Feld der Seite zugeordnet ist, und dessen id bzw. name
    linked?: boolean;
    linkedId?: string;
    linkedName?: string;
    // Zuordnung zum Formularfeld der Seite wird mit "Speichern" gelöst (Wert bleibt)
    unlink?: boolean;
    // Wert, den die Seite geliefert hat
    pageOffered?: string;
    // id und name des Eingabefelds der Seite
    pageId?: string;
    pageLocName?: string;
    // Vorhandener Zwei-Faktor-Schlüssel, den ein neu hinzugefügter (key der vorgemerkten Zeile) ersetzt: eine Zeile
    // "Geändert" statt zwei
    replacedBy?: string;
    // Zwei-Faktor-Schlüssel im Format von KeeOtp oder KeeTrayTOTP; vorgemerkte Umwandlung in otp und TimeOtp
    otpLegacy?: boolean;
    converts?: boolean;
}

let nextKey = 1;
// Felder von der Seite, denen "Wert aus" schon ein gleichnamiges Stringfeld vorgeschlagen hat (nur beim ersten Öffnen)
const suggested = new Set<string>();

export default {
    components: { AttachmentPaste, ExtraPreview },
    // notCreatedYet: neuer Eintrag, den erst "Speichern" anlegt; commit() bekommt dann den angelegten Eintrag
    // pageFields: von der Seite übernommene, noch nicht gespeicherte Felder (Field.fromPage), removedPageFields deren
    // zum Entfernen vorgemerkte uuids; beides verwaltet das Bearbeiten-Fenster (Save1stParty)
    props: ["uuid", "dbFileName", "title", "notCreatedYet", "pageFields", "removedPageFields"],
    emits: ["changed", "page-field-changed", "page-field-toggled", "stored-field-toggled", "page-field-linked", "stored-field-renamed", "editing", "page-field-discarded"],
    data: () => ({
        // Meist wird ein eigenes Feld hinzugefügt (Kundennummer, Sicherheitsfrage …)
        kind: "custom",
        name: "",
        value: "",
        // Geschützt sind standardmäßig nur Wiederherstellungscodes (siehe kindChanged)
        protect: false,
        // Plugin kann den Schutz vorhandener Felder umschalten
        protectionSupported: false,
        editProtect: false,
        editUnlink: false,
        // Formular ging direkt nach "Dieses Feld zum Eintrag hinzufügen" auf: X nimmt das Hinzufügen zurück
        editFromAdd: false,
        pendingImage: null as File,
        // Bild aus der Einfügezone, bereit für "Hinzufügen"
        readyImage: null as { fileName: string; data: string; size: number; blob: Blob },
        adding: false,
        keepValueOnKindChange: false,
        // Älteres Plugin ohne GetEntryExtras/AddEntryText: Bereich nur mit Hinweis
        unsupported: false,
        // Datenbank führt eine Chronik: nur dann lassen sich Zwei-Faktor-Schlüssel und Passkey entfernen
        historyKept: false,
        existing: [] as Row[],
        staged: [] as Row[],
        error: null as string,
        clipboardNotice: null as string,
        // Zwischenablage enthält einen Zwei-Faktor-Schlüssel (QR-Code, Link, Base32); null = unbekannt (ohne Erlaubnis)
        clipboardHasKey: null as boolean,
        clipboardImageSig: "",
        stopClipboardWatch: null as () => void,
        // "Hinzufügen" dient gerade dem Ersetzen des vorhandenen Zwei-Faktor-Schlüssels (Stift an seiner Zeile)
        replacingOtp: false,
        // Link des vorhandenen Schlüssels beim Öffnen: unverändert = nichts zu übernehmen
        otpOriginal: "",
        dropActive: false,
        imageName: "",
        renaming: null as string,
        renameValue: "",
        editing: null as Row,
        editValue: "",
        // Wert beim Öffnen des Formulars bzw. des gewählten Felds unter "Wert aus": ein schon so gespeicherter Platzhalter bleibt erlaubt
        editStoredValue: null as string,
        // "Wert aus" im Bearbeiten-Formular eines neuen Felds von der Seite: Name des Stringfelds, leer = neues
        editLink: "",
        editPageValue: "",
        editName: "",
        // Maus über dem Abzeichen "Verknüpft": nur dessen Tooltip, nicht zusätzlich "Anzeigen" der Zeile
        badgeHover: null as string,
        // Entwurf (#54): Änderungen vorhandener Zeilen, angewendet sobald diese geladen sind; Zeitgeber fürs Merken
        pendingEdit: null as AdditionDraft["edit"],
        pendingChanges: [] as AdditionDraft["changes"],
        draftTimer: null as ReturnType<typeof setTimeout>,
        preview: { open: false, title: "", blob: null as Blob, text: null as string, external: false, editKey: null as string }
    }),
    computed: {
        // Alphabetisch in der jeweiligen Sprache
        // Höchstens ein Zwei-Faktor-Schlüssel: ist einer da (oder vorgemerkt), wird er über den Stift ersetzt
        totpTaken: function (): boolean {
            return (this.existing as Row[]).some(r => r.type === "otp" && !r.removed) || (this.staged as Row[]).some(r => r.type === "totp");
        },
        // Ein Eintrag hat ein Notizfeld: sind Notizen da (oder vorgemerkt), werden sie über den Stift bearbeitet
        notesTaken: function (): boolean {
            return (this.existing as Row[]).some(r => r.type === "notes" && !r.removed) || (this.staged as Row[]).some(r => r.type === "notes");
        },
        kindItems: function () {
            return [
                { title: this.$i18n("ferry_add_kind_recovery"), value: "recovery" },
                ...(this.totpTaken ? [] : [{ title: this.$i18n("ferry_add_kind_totp"), value: "totp" }]),
                ...(this.notesTaken ? [] : [{ title: this.$i18n("ferry_add_kind_note"), value: "note" }]),
                { title: this.$i18n("ferry_add_kind_custom"), value: "custom" },
                { title: this.$i18n("ferry_add_kind_image"), value: "image" }
            ].sort((a, b) => a.title.localeCompare(b.title));
        },
        // Von der Seite übernommene Felder als "Neu" bzw. "Geändert"; ein gespeichertes Feld gleichen Namens steht
        // dann nicht noch einmal mit dem alten Wert da
        pageRows: function (): Row[] {
            const removed: string[] = this.removedPageFields ?? [];
            return ((this.pageFields ?? []) as Field[]).map(f => {
                const changedExisting = !!f.resetValue && f.resetValue !== f.value;
                // Verknüpft: angezeigt wird das Stringfeld mit dem Wert der Seite (wird gespeichert); ist der leer, mit seinem Wert aus KeePass
                // Entfernt: das Feld der Seite allein, ein verknüpftes Stringfeld steht unverändert daneben
                const isRemoved = removed.includes(f.uuid);
                const linkName = isRemoved ? undefined : f.stringName;
                const target = linkName ? (this.existing as Row[]).find(r => r.type === "field" && r.name === linkName) : undefined;
                // Entfernt, aber verknüpft gewesen: Wert der Seite
                const ownValue = isRemoved && f.stringName ? (f.offeredValue ?? f.value) : f.value;
                const keeps = !!target && !ownValue;
                const secret = target ? !!target.isProtected : f.type === "password" || !!f.isProtected;
                const shown = keeps ? (target.value ?? "") : (ownValue ?? "");
                const value = secret ? "••••••••" : shown.slice(0, 60);
                return {
                    key: "page:" + f.uuid,
                    type: "field" as RowType,
                    name: target ? (target.newName ?? target.name) : f.name,
                    // Neues Stringfeld: Name, unter dem das Plugin es anlegt (vorhandener Name → "Name (2)" wie UniqueStringName)
                    ...(!target && !changedExisting ? { name: isRemoved ? f.name : this.freeStringName(f.name) } : {}),
                    sub: value,
                    isProtected: secret,
                    isNew: !changedExisting,
                    value: changedExisting ? f.resetValue : f.value,
                    newValue: changedExisting ? f.value : undefined,
                    removed: isRemoved,
                    pageFieldUuid: f.uuid,
                    pageLinkable: !changedExisting && (f.type === "text" || f.type === "password"),
                    pageName: f.name,
                    pageOffered: f.offeredValue ?? f.value ?? "",
                    pageId: f.locators?.[0]?.id || undefined,
                    pageLocName: f.locators?.[0]?.name || undefined,
                    linkedId: target ? f.locators?.[0]?.id || undefined : undefined,
                    linkedName: target ? f.locators?.[0]?.name || undefined : undefined,
                    stringName: target ? target.name : undefined
                };
            });
        },
        rows: function (): Row[] {
            const pageNames = new Set((this.pageRows as Row[]).map(r => r.stringName ?? (r.isNew ? "" : r.name)).filter(n => n));
            const newKey = (this.staged as Row[]).find(r => r.type === "totp");
            const merge = !!newKey && (this.existing as Row[]).some(r => r.type === "otp" && !r.removed);
            const existing = (this.existing as Row[])
                .filter(r => !(r.type === "field" && pageNames.has(r.name)))
                .map(r => (merge && r.type === "otp" && !r.removed ? { ...r, replacedBy: newKey.key, converts: newKey.converts, uri: newKey.uri } : r));
            const staged = merge ? (this.staged as Row[]).filter(r => r !== newKey) : this.staged;
            return [...existing, ...this.pageRows, ...staged];
        },
        totpUri: function (): string {
            return this.uriFor(this.value);
        },
        looksLikeTotp: function (): boolean {
            const t = (this.value ?? "").trim();
            return !this.totpTaken && (this.kind === "recovery" || this.kind === "note" || this.kind === "custom") && !!this.uriFor(t) && /[2-7]/.test(t);
        },
        // Neue KeePass-Platzhalter ({REF:…} usw.) lehnt das Plugin ab: am Feld melden, Übernehmen sperren
        addPlaceholder: function (): boolean {
            return isNewPlaceholder((this.value ?? "").trim());
        },
        editPlaceholder: function (): boolean {
            return !!this.editing && isNewPlaceholder((this.editValue ?? "").trim(), (this.editStoredValue ?? "").trim());
        },
        canAdd: function (): boolean {
            if (!(this.value ?? "").trim() || this.addPlaceholder) return false;
            if (this.replacingOtp && this.value.trim() === this.otpOriginal) return false;
            if (this.kind === "totp") return !!this.totpUri;
            if (this.kind === "custom") return !!(this.name ?? "").trim();
            return true;
        },
        ...mapState(useStore, ["saveState"]),
        draft: function (): AdditionDraft {
            return {
                uuid: this.uuid,
                adding: this.adding,
                kind: this.kind,
                name: this.name,
                value: this.value,
                protect: this.protect,
                imageName: this.imageName,
                // eslint-disable-next-line @typescript-eslint/no-unused-vars
                staged: (this.staged as Row[]).map(({ blob, ...rest }) => ({ ...rest })),
                changes: (this.existing as Row[])
                    .filter(r => r.removed || r.newValue !== undefined || r.newProtect !== undefined || r.newName !== undefined || r.unlink)
                    .map(r => ({
                        key: r.key, removed: r.removed, newValue: r.newValue, newProtect: r.newProtect, newName: r.newName, unlink: r.unlink
                    })),
                edit: this.editing
                    ? {
                        key: this.editing.key,
                        value: this.editValue,
                        link: this.editLink,
                        name: this.editName,
                        protect: this.editProtect,
                        unlink: this.editUnlink,
                        fromAdd: this.editFromAdd
                    }
                    : null
            };
        },
        hasChanges: function (): boolean {
            return this.staged.length > 0
                || this.existing.some(r => r.removed || r.newValue !== undefined || r.newProtect !== undefined || r.newName !== undefined);
        },
        // Leere Notizen sind erlaubt (= Notizen leeren), ein Feld braucht einen Wert
        // Vorhandenes Stringfeld, das im Formular umbenannt werden kann: das bearbeitete selbst oder das unter "Wert aus" gewählte
        renameTarget: function (): Row | null {
            const r: Row = this.editing;
            if (!r || r.type !== "field") return null;
            if (r.pageFieldUuid) {
                if (!r.pageLinkable || !this.editLink) return null;
                return (this.existing as Row[]).find(e => e.type === "field" && e.name === this.editLink) ?? null;
            }
            return r.isNew ? null : r;
        },
        // Bearbeitete Zeile in ihrem aktuellen Stand (Zeilen von der Seite werden bei jeder Änderung neu aufgebaut)
        // Gerade von der Seite hinzugefügtes Feld erscheint erst mit "Übernehmen" in der Liste
        listedRows: function (): Row[] {
            const r: Row = this.editing;
            return this.editFromAdd && r ? (this.rows as Row[]).filter(x => x.key !== r.key) : this.rows;
        },
        editingNow: function (): Row {
            const r: Row = this.editing;
            return r ? ((this.rows as Row[]).find(x => x.key === r.key) ?? r) : null;
        },
        // Neues Feld von der Seite, das als neues Stringfeld angelegt wird: Name frei wählbar
        newStringEdit: function (): boolean {
            const r: Row = this.editing;
            return !!r?.pageLinkable && !this.editLink;
        },
        editNameError: function (): string {
            const target: Row = this.renameTarget ?? (this.newStringEdit ? this.editing : null);
            if (!target) return "";
            const name = (this.editName ?? "").trim();
            if (!name) return this.$i18n("ferry_extras_field_name_empty");
            const lower = name.toLowerCase();
            if (["title", "username", "password", "url", "notes"].includes(lower) || lower === "otp" || /^(totp seed$|totp settings$|timeotp-|hmacotp-|kprpc|kpex_|kp2a_url)/.test(lower)) {
                return this.$i18n("ferry_extras_field_name_reserved");
            }
            const taken = [
                ...(this.existing as Row[]).filter(e => e !== target && e.type === "field" && !e.removed).map(e => this.shownName(e)),
                ...(this.staged as Row[]).filter(e => e.type === "field").map(e => e.name),
                ...(this.pageRows as Row[]).filter(p => !p.stringName && !p.removed && p.pageFieldUuid !== this.editing.pageFieldUuid).map(p => p.name)
            ];
            return taken.some(t => (t ?? "").toLowerCase() === lower) ? this.$i18n("ferry_extras_field_name_taken") : "";
        },
        canApplyEdit: function (): boolean {
            if (!this.editing || this.editPlaceholder) return false;
            const empty = !(this.editValue ?? "").trim();
            if (this.editing.type === "notes") return !(empty && this.editing.isNew);
            return !empty && !this.editNameError;
        }
    },
    watch: {
        hasChanges: function (v: boolean) {
            this.$emit("changed", v);
        },
        editing: function (r: Row) {
            this.$emit("editing", !!r);
        },
        // Entwurf in den Bearbeiten-Zustand: übersteht ein Schließen des Popups (Tab-/Fensterwechsel, #54)
        draft: {
            deep: true,
            handler: function () {
                clearTimeout(this.draftTimer);
                this.draftTimer = setTimeout(() => this.saveDraft(), 250);
            }
        }
    },
    beforeUnmount: function () {
        window.removeEventListener("focus", this.checkClipboard);
        this.stopClipboardWatch?.();
    },
    mounted: function () {
        window.addEventListener("focus", this.checkClipboard);
        // Ein QR-Code kann bei offenem Popup in die Zwischenablage kommen, ohne dass es den Fokus verliert
        this.stopClipboardWatch = watchClipboard(() => this.checkClipboard());
        // Entwurf von vorher (Popup war zu): wiederherstellen statt neu zu beginnen
        const d = (this.saveState as SaveState)?.additionDraft;
        if (d && d.uuid === this.uuid) {
            this.restoreDraft(d);
            if (!this.notCreatedYet) this.loadExisting();
            else this.restoreEdit();
            chrome.runtime
                .sendMessage({ keepassferry: "connectionStatus" })
                .then(s => (this.protectionSupported = !!s?.fieldProtection))
                .catch(() => undefined);
            return;
        }
        // Aus dem Kontextmenü mit markiertem Text gekommen: "Hinzufügen" gleich offen, Text als Inhalt, Art frei wählbar
        const text = takeAddition(this.uuid);
        if (text) {
            this.keepValueOnKindChange = true;
            this.value = text;
            this.onValueChanged();
            this.openAdd();
        }
        if (!this.notCreatedYet) this.loadExisting();
        chrome.runtime
            .sendMessage({ keepassferry: "connectionStatus" })
            .then(s => (this.protectionSupported = !!s?.fieldProtection))
            .catch(() => undefined);
    },
    methods: {
        ...mapActions(useStore, ["updateSaveState"]),
        // Nur während einer Bearbeitung (lastActiveAt gesetzt) und nur bei Änderung
        saveDraft: function () {
            const ss = this.saveState as SaveState;
            if (!ss?.lastActiveAt) return;
            const draft = this.draft as AdditionDraft;
            if (JSON.stringify(ss.additionDraft ?? null) === JSON.stringify(draft)) return;
            const updated = Object.assign({}, JSON.parse(JSON.stringify(ss))) as SaveState;
            updated.additionDraft = draft;
            this.updateSaveState(updated);
        },
        restoreDraft: function (d: AdditionDraft) {
            this.kind = d.kind || "custom";
            this.name = d.name ?? "";
            this.value = d.value ?? "";
            this.protect = !!d.protect;
            this.imageName = d.imageName ?? "";
            this.keepValueOnKindChange = !!this.value;
            this.staged = (d.staged ?? []).map(r => {
                const row = { ...r } as unknown as Row;
                // Bild: Vorschau aus den gemerkten Daten neu erzeugen
                if (row.type === "attachment" && row.data) {
                    try {
                        const bytes = Uint8Array.from(atob(row.data), c => c.charCodeAt(0));
                        row.blob = new Blob([bytes], { type: "image/jpeg" });
                    } catch (e) {
                        // ohne Vorschau
                    }
                }
                return row;
            });
            this.pendingChanges = d.changes ?? [];
            this.pendingEdit = d.edit ?? null;
            if (d.adding) this.openAdd();
        },
        // "loc:[id, name]": gespeichertes Stringfeld, dem dieses Eingabefeld der Seite zugeordnet ist
        rowOfPageField: function (list: Row[], key: string): Row | null {
            if (!key.startsWith("loc:")) return null;
            let target: string[];
            try {
                target = JSON.parse(key.slice(4));
            } catch (e) {
                return null;
            }
            const [id, name] = target;
            return list.find(e => e.type === "field" && e.linked && sameFieldTarget({ id: e.linkedId ?? "", name: e.linkedName ?? "" }, { id, name })) ?? null;
        },
        // Stift-Formular aus dem Entwurf wieder öffnen, mit den Eingaben von vorher
        restoreEdit: async function () {
            const e = this.pendingEdit as AdditionDraft["edit"];
            this.pendingEdit = null;
            if (!e) return;
            const row = (this.rows as Row[]).find(x => x.key === e.key);
            if (!row || row.removed) return;
            await this.startEdit(row);
            // Zeilen von der Seite sind neu aufgebaute Objekte: über den Schlüssel vergleichen
            if (this.editing?.key !== row.key) return;
            if ((e.link ?? "") !== this.editLink) await this.editLinkChanged(e.link ?? "");
            this.editName = e.name ?? this.editName;
            this.editValue = e.value ?? this.editValue;
            this.editProtect = !!e.protect;
            this.editUnlink = !!e.unlink;
            this.editFromAdd = !!e.fromAdd;
        },
        uriFor: function (v: string): string {
            const t = (v ?? "").trim();
            if (OTPAUTH_RE.test(t)) return t;
            // Base32 ist einheitlich groß oder klein geschrieben; gemischte Schreibung ist z. B. ein Wiederherstellungscode
            if (/[a-z]/.test(t) && /[A-Z]/.test(t)) return null;
            const secret = t.replace(/[\s-]/g, "").toUpperCase();
            if (!SECRET_RE.test(secret)) return null;
            const label = encodeURIComponent(this.title || "KeePass");
            return `otpauth://totp/${label}?secret=${secret.replace(/=+$/, "")}&issuer=${label}`;
        },
        // Beim Öffnen von "Hinzufügen", Wechsel der Art und Rückkehr ins Popup nachsehen, ob ein Schlüssel bereitliegt
        checkClipboard: async function () {
            if (!this.adding || this.kind !== "totp") return;
            const content = await readClipboard(false);
            if (content === "denied" || content === "unknown") this.clipboardHasKey = null;
            else if (content === "empty") this.clipboardHasKey = false;
            else if (content.text !== undefined) this.clipboardHasKey = !!this.uriFor(content.text);
            else {
                // QR-Code nur neu auslesen, wenn sich das Bild geändert hat
                const sig = content.image.type + ":" + content.image.size;
                if (sig === this.clipboardImageSig) return;
                this.clipboardImageSig = sig;
                try {
                    this.clipboardHasKey = !!(await decodeOtpQr(content.image));
                } catch (e) {
                    this.clipboardHasKey = false;
                }
            }
        },

        kindChanged: function () {
            this.readyImage = null;
            this.checkClipboard();
            // Markierter Text aus dem Kontextmenü bleibt beim Wechsel der Art erhalten
            if (!this.keepValueOnKindChange) this.value = "";
            this.error = null;
            this.clipboardNotice = null;
            if (this.kind === "recovery") this.name = this.$i18n("ferry_add_kind_recovery");
            if (this.kind === "custom") this.name = "";
            this.protect = this.kind === "recovery";
            this.focusValue();
        },
        openAdd: function () {
            // Notiz bzw. Zwei-Faktor-Schlüssel schon vorhanden: nicht als Art vorbelegen (Bearbeiten über den Stift)
            if ((this.kind === "note" && this.notesTaken) || (this.kind === "totp" && this.totpTaken && !this.replacingOtp)) this.kind = "custom";
            this.adding = true;
            this.checkClipboard();
            this.focusValue();
        },
        closeAdd: function () {
            this.adding = false;
            this.keepValueOnKindChange = false;
            this.value = "";
            this.pendingImage = null;
            this.readyImage = null;
            this.replacingOtp = false;
            this.imageName = "";
            // Bild, Zwei-Faktor-Schlüssel und Notiz (danach vorhanden, also nicht mehr wählbar): wieder die übliche Art
            if (this.kind === "image" || this.kind === "totp" || this.kind === "note") this.kind = "custom";
        },
        switchToTotp: function () {
            this.kind = "totp";
            this.focusValue();
        },
        focusValue: function () {
            this.$nextTick(() => (this.$refs.value as any)?.focus?.());
        },
        // Ein otpauth-Link ist eindeutig ein Zwei-Faktor-Schlüssel; ein reiner Base32-Text kann auch ein
        // Wiederherstellungscode sein, dafür nur ein Vorschlag (looksLikeTotp)
        onValueChanged: function () {
            this.error = null;
            if (this.kind !== "totp" && !this.totpTaken && OTPAUTH_RE.test((this.value ?? "").trim())) this.kind = "totp";
        },
        // Screenshot eines QR-Codes: nur der Schlüssel daraus wird vorgemerkt, das Bild nie gespeichert
        stageTotpFromImage: async function (image: File) {
            let uri: string = null;
            try {
                uri = await decodeOtpQr(image);
            } catch (e) {
                uri = null;
            }
            if (uri) this.showKey(uri);
            else this.clipboardNotice = this.$i18n("ferry_add_totp_no_qr");
        },
        // Strg+V im Feld: Text fügt das Feld selbst ein; ein Bild wird beim Zwei-Faktor-Schlüssel auf einen QR-Code
        // geprüft, bei den anderen Arten wechselt die Art zu "Bild". Beim Zwei-Faktor-Schlüssel kommt nur ein gültiger
        // Schlüssel (otpauth-Link oder Base32) ins Feld, sonst bleibt es wie es ist und ein Hinweis erscheint.
        onValuePaste: function (e: ClipboardEvent) {
            this.clipboardNotice = null;
            const image = Array.from(e.clipboardData?.items ?? [])
                .find(i => i.kind === "file" && i.type.startsWith("image/"))
                ?.getAsFile();
            if (!image && this.kind !== "totp") return;
            e.preventDefault();
            this.acceptPasted(image ? { image } : { text: e.clipboardData?.getData("text/plain") ?? "" });
        },
        onQrFileChosen: function (e: Event) {
            const input = e.target as HTMLInputElement;
            const file = input.files?.[0];
            input.value = "";
            if (file) this.acceptPasted({ image: file });
        },
        // Bild (QR-Code) oder Text auf das Feld gezogen: nur beim Zwei-Faktor-Schlüssel
        onValueDrop: function (e: DragEvent) {
            this.dropActive = false;
            if (this.kind !== "totp") return;
            const file = Array.from(e.dataTransfer?.files ?? []).find(f => f.type.startsWith("image/"));
            this.acceptPasted(file ? { image: file } : { text: e.dataTransfer?.getData("text/plain") ?? "" });
        },
        // Wie bei den anderen Arten: erst ins Feld, vorgemerkt wird mit "Hinzufügen"
        showKey: function (text: string) {
            this.value = text;
            this.onValueChanged();
            this.focusValue();
        },
        // "Aus Zwischenablage einfügen": nur, was zur gewählten Art passt
        pasteText: async function () {
            this.clipboardNotice = null;
            const content = await readClipboard();
            if (content === "denied") this.clipboardNotice = this.$i18n("ferry_clipboard_denied");
            else if (content === "empty" || content === "unknown") this.clipboardNotice = this.$i18n("ferry_clipboard_empty");
            else this.acceptPasted(content);
        },
        // Zwei-Faktor-Schlüssel: QR-Code im Bild oder otpauth-Link/Base32 als Text, sonst Hinweis.
        // Andere Textarten: nur Text; ein Bild gehört zur Art "Bild".
        acceptPasted: async function (content: { image?: File; text?: string }) {
            this.clipboardNotice = null;
            if (this.kind === "totp") {
                if (content.image) {
                    await this.stageTotpFromImage(content.image);
                    return;
                }
                const uri = this.uriFor(content.text);
                if (uri) this.showKey(content.text.trim());
                else this.clipboardNotice = this.$i18n("ferry_add_totp_not_a_key");
                return;
            }
            if (content.image || !(content.text ?? "").trim()) {
                this.clipboardNotice = this.$i18n("ferry_clipboard_no_text");
                return;
            }
            this.value = content.text.trim();
            this.onValueChanged();
            this.focusValue();
        },
        // Auswahl "Wert aus" für ein neues Feld von der Seite: neues Stringfeld oder ein vorhandenes, das nicht schon von
        // einem anderen neuen Feld gewählt wurde. Ist es schon einem Feld der Seite zugeordnet (z. B. alte id), wird die
        // Zuordnung umgehängt
        linkTargets: function (r: Row) {
            const taken = new Set(
                (this.pageRows as Row[]).filter(p => p.key !== r.key && p.stringName).map(p => p.stringName)
            );
            const free = (this.existing as Row[]).filter(e => e.type === "field" && !e.removed && !taken.has(e.name));
            const samePage = (e: Row) => (e.linkedId ? e.linkedId === r.pageId : !!e.linkedName && e.linkedName === r.pageLocName);
            const title = (e: Row) => this.shownName(e);
            return [
                { title: this.$i18n("ferry_extras_value_from_new"), value: "", subtitle: "" },
                ...free.map(e => ({
                    title: title(e),
                    value: e.name,
                    subtitle: e.linked && this.linkLabel(e) && !samePage(e) ? this.$i18n("ferry_extras_value_from_relink", [this.linkLabel(e)]) : ""
                }))
            ];
        },
        linkItemProps: function (item: { subtitle?: string }) {
            return item.subtitle ? { subtitle: item.subtitle } : {};
        },
        // Feld der Seite, dem ein Stringfeld zugeordnet ist: id, sonst name
        linkLabel: function (r: Row): string {
            return r.linkedId || r.linkedName || "";
        },
        // Gleichnamiges Stringfeld im Eintrag, das noch keiner Seite zugeordnet ist
        sameNameTarget: function (r: Row): string {
            const same = (this.existing as Row[]).find(
                e => e.type === "field" && !e.linked && !e.removed && e.name.toLowerCase() === (r.pageName ?? "").toLowerCase()
            );
            return same?.name ?? "";
        },
        linkChosen: function (r: Row, stringName: string) {
            const target = (this.existing as Row[]).find(e => e.type === "field" && e.name === stringName);
            this.$emit("page-field-linked", {
                uuid: r.pageFieldUuid,
                stringName,
                oldId: target?.linkedId,
                oldName: target?.linkedName
            });
        },
        loadExisting: async function () {
            try {
                const r = await chrome.runtime.sendMessage({ keepassferry: "getEntryExtras", uuid: this.uuid, dbFileName: this.dbFileName });
                this.unsupported = !r;
                const list: Row[] = [];
                const notes = (r?.notes ?? "").trim();
                if (notes) {
                    list.push({ key: "notes", type: "notes", name: this.$i18n("ferry_extras_notes"), sub: notes.slice(0, 60), value: notes });
                }
                for (const f of r?.fields ?? []) {
                    list.push({
                        key: "f:" + f.name,
                        type: "field",
                        name: f.name,
                        isProtected: f.isProtected,
                        sub: f.isProtected ? "••••••••" : (f.value ?? "").slice(0, 60),
                        value: f.isProtected ? undefined : f.value,
                        linked: !!f.linked,
                        linkedId: f.fieldId || undefined,
                        linkedName: f.fieldName || undefined
                    });
                }
                for (const a of r?.attachments ?? []) {
                    list.push({ key: "a:" + a.name, type: "attachment", name: a.name, sub: formatSize(a.size) });
                }
                if (r?.hasOtp) list.push({ key: "otp", type: "otp", name: this.$i18n("ferry_add_kind_totp"), sub: "", otpLegacy: !!r.otpLegacy });
                if (r?.passkey !== undefined && r?.passkey !== null) {
                    list.push({ key: "passkey", type: "passkey", name: this.$i18n("ferry_extras_passkey"), sub: r.passkey });
                }
                this.historyKept = !!r?.historyKept;
                // Vorgemerkte Änderungen aus dem Entwurf (Popup war zu) wieder anwenden
                for (const c of this.pendingChanges as AdditionDraft["changes"]) {
                    const row = list.find(x => x.key === c.key);
                    if (!row) continue;
                    if (c.removed) row.removed = true;
                    if (c.newValue !== undefined) row.newValue = c.newValue;
                    if (c.newProtect !== undefined) row.newProtect = c.newProtect;
                    if (c.newName !== undefined) row.newName = c.newName;
                    if (c.unlink) row.unlink = true;
                    // Zugeordnete Formularfelder im Bearbeiten-Fenster wieder zum Entfernen vormerken
                    if (row.type === "field" && (row.removed || row.unlink)) this.emitStoredField(row);
                }
                this.pendingChanges = [];
                this.existing = list;
                if (this.pendingEdit) {
                    await this.restoreEdit();
                    return;
                }
                // Aus der Vorschau des aufgeklappten Eintrags mit dem Stift gekommen: gleich bearbeiten
                const pendingKey = takeExtraEdit(this.uuid);
                const pendingRow = pendingKey
                    ? list.find(x => x.key === pendingKey) ?? (this.pageRows as Row[]).find(x => x.key === pendingKey) ?? this.rowOfPageField(list, pendingKey)
                    : null;
                if (pendingRow && pendingRow.type !== "attachment") await this.startEdit(pendingRow, pendingKey.startsWith("page:"));
            } catch (e) {
                this.existing = [];
            }
        },
        addText: function () {
            const value = this.value.trim();
            if (this.kind === "totp") {
                this.stageTotp(this.totpUri);
            } else if (this.kind === "note") {
                this.staged.push({ key: "n" + nextKey++, type: "notes", name: this.$i18n("ferry_add_kind_note"), sub: value.slice(0, 60), isNew: true, value });
            } else {
                // Wiederherstellungscode: fester Name (das Plugin hängt bei Gleichnamigen eine Nummer an), immer geschützt
                if (this.kind === "recovery") {
                    this.name = this.$i18n("ferry_add_kind_recovery");
                    this.protect = true;
                }
                this.staged.push({
                    key: "s" + nextKey++,
                    type: "field",
                    name: this.name.trim(),
                    sub: this.protect ? "••••••••" : value.slice(0, 60),
                    isProtected: this.protect,
                    isNew: true,
                    value
                });
            }
            this.value = "";
            this.adding = false;
            this.keepValueOnKindChange = false;
        },
        stageTotp: function (uri: string) {
            if (!uri) return;
            this.staged = this.staged.filter(r => r.type !== "totp");
            const row: Row = { key: "t" + nextKey++, type: "totp", name: this.$i18n("ferry_add_kind_totp"), sub: "", isNew: true, uri };
            this.staged.push(row);
            this.closeAdd();
        },
        stageImage: function (img: { fileName: string; data: string; size: number; blob: Blob }) {
            this.pendingImage = null;
            const fileName = this.imageName.trim() || img.fileName;
            this.staged.push({
                key: "i" + nextKey++,
                type: "attachment",
                name: this.imageDisplayName(fileName),
                sub: formatSize(img.size),
                isNew: true,
                fileName,
                data: img.data,
                blob: img.blob
            });
            this.closeAdd();
        },
        // Das Plugin hängt die Endung des tatsächlichen Typs an (verkleinerte Bilder sind JPEG);
        // ohne Namen vergibt es Datum und Uhrzeit
        imageDisplayName: function (fileName: string): string {
            if (!fileName) return this.$i18n("ferry_add_kind_image");
            return /\.(jpe?g)$/i.test(fileName) ? fileName : fileName.replace(/\.[a-z0-9]{1,5}$/i, "") + ".jpg";
        },
        startRename: function (r: Row) {
            this.renaming = r.key;
            this.renameValue = r.fileName ? r.name : "";
        },
        finishRename: function (r: Row) {
            if (this.renaming !== r.key) return;
            this.renaming = null;
            const fileName = this.renameValue.trim();
            r.fileName = fileName;
            r.name = this.imageDisplayName(fileName);
        },
        isImage: function (r: Row): boolean {
            return !!r.blob || isImageName(r.name);
        },
        openLabel: function (r: Row): string {
            if (r.type === "attachment" && !this.isImage(r) && !canOpenExternally(r.name)) return this.$i18n("ferry_attachment_save");
            return this.$i18n("ferry_attachment_show");
        },
        canOpen: function (r: Row): boolean {
            if (r.removed) return false;
            return r.type === "attachment" || r.type === "notes" || r.type === "field";
        },
        // Zeile anklicken: Bild/Notiz in der Vorschau, andere Anhänge speichern
        openRow: async function (r: Row) {
            if (!this.canOpen(r)) return;
            this.error = null;
            if (r.type === "field" && r.isProtected) {
                await this.showProtected(r);
                return;
            }
            if (r.type === "notes" || r.type === "field") {
                this.preview = { open: true, title: r.name, blob: null, text: this.currentValue(r), external: false, editKey: r.key };
                return;
            }
            // Gespeicherte PDF/Text-Anhänge wie im aufgeklappten Eintrag direkt im Standardprogramm
            if (!r.isNew && !this.isImage(r) && canOpenExternally(r.name)) {
                await this.openExternal(r.name);
                return;
            }
            const blob = r.blob ?? (await loadAttachment(this.uuid, this.dbFileName, r.name));
            if (!blob) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            if (this.isImage(r)) this.preview = { open: true, title: r.name, blob, text: null, external: !r.isNew, editKey: null };
            else saveBlob(blob, r.name);
        },
        openExternal: async function (name: string) {
            this.error = null;
            if (!(await openAttachmentExternally(this.uuid, this.dbFileName, name))) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            this.preview.open = false;
        },
        // Geschützter Wert (z. B. Wiederherstellungscodes) in der Vorschau
        showProtected: async function (r: Row) {
            this.error = null;
            const value = this.currentValue(r) ?? (await loadFieldValue(this.uuid, this.dbFileName, r.name, false));
            if (value === null || value === undefined) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            this.preview = { open: true, title: r.name, blob: null, text: value, external: false, editKey: r.key };
        },
        editFromPreview: function () {
            const row = this.rows.find((x: Row) => x.key === this.preview.editKey);
            this.closePreview();
            if (row && !row.removed) this.startEdit(row);
        },
        closePreview: function () {
            this.preview = { open: false, title: "", blob: null, text: null, external: false, editKey: null };
        },
        // Name für ein neues Stringfeld, der im Eintrag noch frei ist: "Name", sonst "Name (2)", "Name (3)" …
        freeStringName: function (name: string): string {
            const taken = new Set(
                (this.existing as Row[]).filter(e => e.type === "field" && !e.removed).map(e => this.shownName(e).toLowerCase())
            );
            for (let i = 1; i < 100; i++) {
                const candidate = i === 1 ? name : name + " (" + i + ")";
                if (!taken.has(candidate.toLowerCase())) return candidate;
            }
            return name;
        },
        shownName: function (r: Row): string {
            return r.newName ?? r.name;
        },
        currentValue: function (r: Row): string {
            return r.newValue !== undefined ? r.newValue : r.value;
        },
        shownProtected: function (r: Row): boolean {
            return r.newProtect !== undefined ? r.newProtect : !!r.isProtected;
        },
        // Notiz oder Feld bearbeiten; geschützte vorhandene Werte werden erst jetzt aus KeePass geholt
        startEdit: async function (r: Row, fromAdd = false) {
            this.error = null;
            this.adding = false;
            this.renaming = null;
            let value = this.currentValue(r);
            let targetValue: string = null;
            if (r.pageLinkable && r.stringName) {
                targetValue = await this.stringValue(r.stringName);
                if (targetValue === null) return;
                if (!(value ?? "").trim()) value = targetValue;
            }
            if (value === undefined) {
                value = await loadFieldValue(this.uuid, this.dbFileName, r.name, false);
                if (value === null || value === undefined) {
                    this.error = this.$i18n("ferry_extras_load_failed");
                    return;
                }
                // Vergleichswert für "unverändert"
                r.value = value;
            }
            this.editValue = value;
            this.editStoredValue = targetValue ?? value;
            this.editLink = r.stringName ?? "";
            this.editPageValue = r.pageLinkable ? (r.pageOffered ?? "") : "";
            this.editing = r;
            this.editFromAdd = fromAdd;
            this.editName = this.renameTarget ? this.shownName(this.renameTarget) : this.newStringEdit ? r.name : "";
            // Gleichnamiges Stringfeld beim ersten Öffnen unter "Wert aus" vorschlagen; verknüpft wird mit "Übernehmen"
            const same = r.pageLinkable && !r.stringName && !suggested.has(r.pageFieldUuid) ? this.sameNameTarget(r) : "";
            if (r.pageFieldUuid) suggested.add(r.pageFieldUuid);
            if (same) await this.editLinkChanged(same);
            this.editProtect = this.shownProtected(r);
            this.editUnlink = !!r.unlink;
            this.$nextTick(() => (this.$refs.editForm as HTMLElement)?.scrollIntoView({ block: "nearest" }));
        },
        // Wert eines vorhandenen Stringfelds; geschützte werden aus KeePass geholt, null = nicht ladbar
        stringValue: async function (name: string): Promise<string | null> {
            const target = (this.existing as Row[]).find(e => e.type === "field" && e.name === name);
            if (!target) return "";
            const current = this.currentValue(target);
            if (current !== undefined) return current;
            const loaded = await loadFieldValue(this.uuid, this.dbFileName, name, false);
            if (loaded === null || loaded === undefined) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return null;
            }
            target.value = loaded;
            return loaded;
        },
        // "Wert aus" gewechselt: Inhalt zeigt, was gespeichert wird – Wert der Seite, ist der leer, der des gewählten Felds
        // "Wert aus" im Formular gewechselt: Name und Inhalt passend vorbelegen; die Liste ändert sich erst mit "Übernehmen"
        editLinkChanged: async function (name: string) {
            this.editLink = name ?? "";
            this.editName = this.renameTarget
                ? this.shownName(this.renameTarget)
                : this.freeStringName(this.editing?.pageName ?? "");
            if (!this.editLink) {
                this.editValue = this.editPageValue;
                return;
            }
            const value = await this.stringValue(this.editLink);
            if (value === null || !this.editing || this.editLink !== name) return;
            this.editValue = value;
            this.editStoredValue = value;
        },
        // X: alles im Formular verwerfen. Direkt nach "Dieses Feld zum Eintrag hinzufügen" auch das Hinzufügen selbst
        cancelEdit: function () {
            const r: Row = this.editing;
            this.editing = null;
            if (!r?.pageFieldUuid) return;
            if (this.editFromAdd) this.$emit("page-field-discarded", r.pageFieldUuid);
        },
        applyEdit: function () {
            const r: Row = this.editing;
            if (!r || !this.canApplyEdit) return;
            const value = this.editValue.trim();
            const target: Row = this.renameTarget;
            if (target) {
                const name = this.editName.trim();
                target.newName = name !== target.name ? name : undefined;
            }
            if (r.pageFieldUuid) {
                const linkedNow = ((this.pageFields ?? []) as Field[]).find(f => f.uuid === r.pageFieldUuid)?.stringName ?? "";
                if (r.pageLinkable && this.editLink !== linkedNow) this.linkChosen(r, this.editLink);
                this.$emit("page-field-changed", {
                    uuid: r.pageFieldUuid,
                    value,
                    name: this.newStringEdit ? this.editName.trim() : undefined
                });
                this.editing = null;
                return;
            }
            if (r.isNew) r.value = value;
            else if (value === (r.value ?? "").trim()) r.newValue = undefined;
            else r.newValue = value;
            if (r.linked && !!r.unlink !== this.editUnlink) {
                r.unlink = this.editUnlink || undefined;
                this.emitStoredField(r);
            }
            if (r.type === "field") {
                if (r.isNew) r.isProtected = this.editProtect;
                else if (this.protectionSupported) r.newProtect = this.editProtect !== !!r.isProtected ? this.editProtect : undefined;
            }
            r.sub = this.shownProtected(r) ? "••••••••" : value.slice(0, 60);
            // Leere Notizen = Notizen entfernen
            if (!r.isNew && r.type === "notes" && !value) {
                r.newValue = undefined;
                r.removed = true;
            }
            this.editing = null;
        },
        // Zwei-Faktor-Schlüssel und Passkey lassen sich nicht neu erzeugen: entfernen nur, wenn die Chronik den alten
        // Stand behält
        blocked: function (r: Row): boolean {
            return (r.type === "otp" || r.type === "passkey") && !r.removed && !r.replacedBy && !this.historyKept;
        },
        // Ersetzen überschreibt den alten Schlüssel: wie Entfernen nur mit Chronik
        replaceTooltip: function (r: Row): string {
            return !r.replacedBy && !this.historyKept ? this.$i18n("ferry_add_totp_replace_needs_history") : this.$i18n("ferry_add_totp_replace");
        },
        convertTooltip: function (): string {
            return this.$i18n(this.historyKept ? "ferry_otp_convert" : "ferry_otp_convert_needs_history");
        },
        // KeePass rechnet keine Steam-Codes und höchstens 8 Stellen: solche Schlüssel stehen nur in "otp"
        keePassCanUse: function (uri: string): boolean {
            return !/[?&](encoder=steam|digits=(9|10))(&|$)/i.test(uri ?? "");
        },
        convertOtp: async function () {
            if (!this.historyKept) return;
            this.error = null;
            const uri: string = await chrome.runtime
                .sendMessage({ keepassferry: "getEntryOtpUri", uuid: this.uuid, dbFileName: this.dbFileName })
                .catch(() => null);
            if (!uri) {
                this.error = this.$i18n("ferry_add_failed");
                return;
            }
            if (this.replacingOtp) this.closeAdd();
            const row: Row = { key: "t" + nextKey++, type: "totp", name: this.$i18n("ferry_add_kind_totp"), sub: "", isNew: true, uri, converts: true };
            this.staged = [...(this.staged as Row[]).filter(r => r.type !== "totp"), row];
        },
        // Vorhandenen Schlüssel (bzw. den schon vorgemerkten neuen) als Link ins Feld: ändern, neu einfügen oder QR-Code
        startReplaceOtp: async function (r: Row) {
            if (!r.replacedBy && !this.historyKept) return;
            this.editing = null;
            this.error = null;
            this.clipboardNotice = null;
            this.keepValueOnKindChange = false;
            let current: string = (this.staged as Row[]).find(x => x.key === r.replacedBy)?.uri ?? null;
            if (!current) {
                current = await chrome.runtime
                    .sendMessage({ keepassferry: "getEntryOtpUri", uuid: this.uuid, dbFileName: this.dbFileName })
                    .catch(() => null);
            }
            this.otpOriginal = current ?? "";
            this.value = current ?? "";
            this.kind = "totp";
            this.replacingOtp = true;
            this.openAdd();
        },
        removeTooltip: function (r: Row): string {
            if (r.removed || r.replacedBy) return this.$i18n("ferry_extras_undo");
            if (this.blocked(r)) return this.$i18n("ferry_extras_remove_needs_history");
            if (r.type === "otp" || r.type === "passkey") return this.$i18n("ferry_extras_remove_kept_in_history");
            return this.$i18n("ferry_extras_remove");
        },
        toggleRow: function (r: Row) {
            if (this.blocked(r)) return;
            if (r.replacedBy) {
                this.staged = this.staged.filter(x => x.key !== r.replacedBy);
                return;
            }
            if (this.editing?.key === r.key) this.editing = null;
            if (r.pageFieldUuid) {
                this.$emit("page-field-toggled", r.pageFieldUuid);
                return;
            }
            if (r.isNew) this.staged = this.staged.filter(x => x !== r);
            else {
                r.removed = !r.removed;
                // Ein gespeichertes Feld kann einem Feld der Seite zugeordnet sein: die Zuordnung mit entfernen, sonst
                // legt das nächste Speichern des Eintrags es wieder an
                if (r.type === "field") this.emitStoredField(r);
            }
        },
        // Formularfelder der Seite, die ihren Wert aus diesem Stringfeld holen: entfernen (Feld gelöscht oder Zuordnung gelöst)
        // oder behalten
        emitStoredField: function (r: Row) {
            this.$emit("stored-field-toggled", {
                name: r.name, removed: !!r.removed || !!r.unlink, linkedId: r.linkedId, linkedName: r.linkedName
            });
        },
        // Vorgemerktes ins Plugin schreiben; liefert true, wenn alles geklappt hat
        commit: async function (target?: { uuid: string; dbFileName: string }): Promise<boolean> {
            const uuid = target?.uuid ?? this.uuid;
            const dbFileName = target?.dbFileName ?? this.dbFileName;
            const send = (msg: Record<string, unknown>) =>
                chrome.runtime.sendMessage({ uuid, dbFileName, ...msg });
            let ok = true;
            let totpSaved = false;
            for (const r of this.existing.filter(x => x.removed)) {
                const kind = r.type === "attachment" || r.type === "notes" || r.type === "otp" || r.type === "passkey" ? r.type : "field";
                const name = r.type === "notes" ? "Notes" : r.type === "otp" || r.type === "passkey" ? r.type : r.name;
                if (!(await send({ keepassferry: "removeEntryExtra", kind, name }).catch(() => false))) ok = false;
            }
            const nameNow: Record<string, string> = {};
            for (const r of this.existing.filter(x => !x.removed && x.newName !== undefined)) {
                const result = await send({ keepassferry: "renameEntryField", name: r.name, newName: r.newName }).catch(() => false);
                if (!result) {
                    ok = false;
                    continue;
                }
                nameNow[r.name] = r.newName;
                this.$emit("stored-field-renamed", { from: r.name, to: r.newName });
            }
            for (const r of this.existing.filter(x => !x.removed && x.newValue !== undefined)) {
                const toNotes = r.type === "notes";
                const result = await send({ keepassferry: "updateEntryText", name: toNotes ? "" : nameNow[r.name] ?? r.name, value: r.newValue, toNotes })
                    .catch(() => false);
                if (!result) ok = false;
            }
            for (const r of this.existing.filter(x => !x.removed && x.newProtect !== undefined)) {
                const result = await send({ keepassferry: "setEntryFieldProtection", name: nameNow[r.name] ?? r.name, protect: r.newProtect })
                    .catch(() => false);
                if (!result) ok = false;
            }
            for (const r of this.staged) {
                let result: any = null;
                try {
                    if (r.type === "totp") {
                        result = await send({ keepassferry: "setTotp", uri: r.uri, overwrite: true });
                        totpSaved = result?.status === "ok";
                        result = totpSaved;
                    } else if (r.type === "attachment") {
                        result = await send({ keepassferry: "addImageAttachment", fileName: r.fileName ?? "", data: r.data });
                    } else {
                        const toNotes = r.type === "notes";
                        result = await send({
                            keepassferry: "addEntryText",
                            fieldName: toNotes ? "" : r.name,
                            value: r.value,
                            protect: !toNotes && !!r.isProtected,
                            toNotes
                        });
                    }
                } catch (e) {
                    result = null;
                }
                if (!result) ok = false;
            }
            if (totpSaved && (await pageFieldKinds()).otp) await fillPageField("otp", uuid, dbFileName, undefined, false);
            if (!ok) {
                this.error = this.$i18n("ferry_add_failed");
                this.staged = [];
                if (!target) await this.loadExisting();
            }
            return ok;
        }
    }
};
</script>

<style scoped>
.ferry-extra {
    display: flex;
    align-items: center;
    gap: 10px;
    min-height: 42px;
}
.ferry-extra.removed .ferry-extra-text {
    opacity: 0.5;
    text-decoration: line-through;
}
.ferry-ib.blocked {
    opacity: 0.4;
    cursor: default;
}
.ferry-extra-icon {
    display: inline-flex;
    width: 22px;
    flex: none;
    color: var(--ferry-faint);
}
.ferry-extra-text {
    display: flex;
    flex-direction: column;
    min-width: 0;
    flex: 1;
}
/* Mehrzeilige Inhalte (Notizen, Codes) kleiner, damit im Popup mehr auf einmal sichtbar ist */
.ferry-compact-text :deep(textarea) {
    font-size: 13px;
    line-height: 1.45;
}
/* Klickfläche wie im aufgeklappten Eintrag: dezente Hinterlegung, keine Link-Optik */
.ferry-extra-text.clickable {
    margin-left: -8px;
    padding: 3px 8px;
    border-radius: 8px;
    cursor: pointer;
    outline: none;
}
.ferry-extra-text.clickable:hover,
.ferry-extra-text.clickable:focus-visible {
    background: rgba(var(--v-theme-on-surface), 0.06);
}
.ferry-extra-name {
    font-size: 13px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-extra-sub {
    font-size: 12px;
    color: var(--ferry-muted);
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-extra-sub.wrap {
    white-space: normal;
}
.ferry-extra-empty {
    font-size: 12.5px;
    color: var(--ferry-muted);
    padding: 2px 0 8px;
}
.ferry-badge {
    display: inline-block;
    margin-left: 6px;
    padding: 0 6px;
    border-radius: 4px;
    font-size: 11px;
    line-height: 18px;
    background: rgba(var(--v-theme-primary), 0.12);
    color: rgb(var(--v-theme-primary));
}
.ferry-badge.warn {
    background: rgba(var(--v-theme-error), 0.12);
    color: rgb(var(--v-theme-error));
}
.ferry-add-open {
    width: 100%;
    height: 40px;
    margin-top: 6px;
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    border: 1.5px dashed rgba(var(--v-theme-on-surface), 0.2);
    border-radius: 10px;
    background: transparent;
    color: var(--ferry-muted);
    font: inherit;
    font-size: 13px;
    cursor: pointer;
}
.ferry-add-open:hover {
    border-color: rgb(var(--v-theme-primary));
    color: rgb(var(--v-theme-primary));
}
.ferry-add-form {
    margin-top: 8px;
    padding: 10px 10px 12px;
    border-radius: 10px;
    border: 1px solid var(--ferry-line);
}
.ferry-add-head {
    display: flex;
    align-items: center;
    margin: -4px -4px 8px 0;
}
.ferry-add-title {
    flex: 1;
    font-size: 13px;
    font-weight: 600;
}
.ferry-add-row {
    display: flex;
    align-items: center;
    gap: 8px;
    margin-top: 8px;
}
.ferry-paste-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0 4px;
    margin: 2px 0 0 -8px;
}
/* Knopfsymbole bündig mit dem Text darüber: Innenabstand 8 px, um genau so viel nach links gerückt */
.ferry-paste-actions :deep(.v-btn) {
    padding: 0 8px;
}
/* QR-Code-Kasten beim Zwei-Faktor-Schlüssel: wie die Einfügezone bei "Bild" (AttachmentPaste) */
.ferry-qr-zone {
    display: flex;
    align-items: center;
    gap: 10px;
    margin: 8px 0 4px;
    padding: 10px 12px;
    border: 1.5px dashed rgba(var(--v-theme-on-surface), 0.28);
    border-radius: 10px;
    font-size: 12.5px;
    color: rgba(var(--v-theme-on-surface), 0.75);
}
.ferry-qr-zone:focus-visible {
    outline: 2px solid rgb(var(--v-theme-primary));
    outline-offset: 2px;
}
.ferry-qr-zone.active {
    border-color: rgb(var(--v-theme-primary));
    background: rgba(var(--v-theme-primary), 0.06);
}
.ferry-qr-zone-icon {
    width: 20px;
    height: 20px;
}
.ferry-qr-zone-body {
    display: flex;
    flex-direction: column;
    gap: 4px;
    min-width: 0;
}
.ferry-add-note {
    font-size: 12px;
    color: var(--ferry-muted);
    margin-top: 8px;
}
.ferry-link-state {
    display: flex;
    align-items: center;
    gap: 8px;
    font-size: 14px;
    margin-bottom: 8px;
}
.ferry-link-state > .ferry-ico {
    color: rgb(var(--v-theme-primary));
    flex: none;
}
.ferry-link-state.unlinking > .ferry-ico {
    color: rgb(var(--v-theme-error));
}
.ferry-link-text {
    flex: 1;
    min-width: 0;
}
.ferry-link-state.unlinking .ferry-link-text {
    opacity: 0.75;
}
.ferry-hint {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 12.5px;
    margin-top: 6px;
}
.ferry-hint.err {
    color: rgb(var(--v-theme-error));
}
.ferry-hint-icon {
    color: rgb(var(--v-theme-primary));
}
</style>
