<template>
    <!-- Wie im Bearbeiten-Fenster: Name oben, Inhalt darunter. Ein Klick auf den Text öffnet die Vorschau
         (Hinterlegung beim Darüberfahren statt Link-Optik); "Kopieren" nur bei Feldern -->
    <div v-if="notes || fields.length || attachments.length" class="ferry-extras">
        <div v-if="notes" class="ferry-row ferry-extra-row">
            <span class="ferry-row-icon"><tabler-note class="ferry-ico" /></span>
            <span class="ferry-extra-open" role="button" tabindex="0" @click="showNotes" @keyup.enter.stop="showNotes">
                <span class="ferry-extra-name">{{ $i18n("ferry_extras_notes") }}</span>
                <span class="ferry-extra-value">{{ notesPreview }}</span>
                <v-tooltip location="top" activator="parent">{{ $i18n("ferry_attachment_show") }}</v-tooltip>
            </span>
        </div>
        <div v-for="f of fields" :key="'f:' + f.name" class="ferry-row ferry-extra-row">
            <span class="ferry-row-icon">
                <tabler-lock v-if="f.isProtected" class="ferry-ico" />
                <tabler-text-caption v-else class="ferry-ico" />
            </span>
            <span class="ferry-extra-open" role="button" tabindex="0" @click="showField(f)" @keyup.enter.stop="showField(f)">
                <span class="ferry-extra-name">{{ f.computedValue != null ? f.name + " · " + $i18n("ferry_value_computed") : f.name }}</span>
                <span class="ferry-extra-value" :class="{ secret: f.isProtected }">{{ f.isProtected ? "••••••••" : f.computedValue ?? f.value }}</span>
                <v-tooltip location="top" activator="parent">
                    {{ f.computedValue != null ? $i18n("ferry_value_computed_hint", [f.value]) : $i18n("ferry_attachment_show") }}
                </v-tooltip>
            </span>
            <button v-if="onPage.includes(f.name)" type="button" class="ferry-ib" :class="{ ok: filled === f.name }" :aria-label="$i18n('ferry_fill_into_page')" @click="fillField(f)">
                <tabler-check v-if="filled === f.name" class="ferry-ico" />
                <tabler-arrow-bar-to-down v-else class="ferry-ico" />
                <v-tooltip location="start" activator="parent">{{ $i18n("ferry_fill_into_page") }}</v-tooltip>
            </button>
            <button type="button" class="ferry-ib" :class="{ ok: copied === f.name }" :aria-label="$i18n('copy_value_to_clipboard')" @click="copyField(f)">
                <tabler-check v-if="copied === f.name" class="ferry-ico" />
                <tabler-copy v-else class="ferry-ico" />
                <v-tooltip location="start" activator="parent">{{ $i18n("copy_value_to_clipboard") }}<template v-if="f.isProtected && clearNote()"><span class="ferry-tip-note">{{ clearNote() }}</span></template></v-tooltip>
            </button>
        </div>
        <div v-for="a of attachments" :key="'a:' + a.name" class="ferry-row ferry-extra-row">
            <span class="ferry-row-icon"><tabler-paperclip class="ferry-ico" /></span>
            <span class="ferry-extra-open" role="button" tabindex="0" @click="openAttachment(a)" @keyup.enter.stop="openAttachment(a)">
                <span class="ferry-extra-name">{{ a.name }}</span>
                <span class="ferry-extra-value">{{ size(a.size) }}</span>
                <v-tooltip location="top" activator="parent">{{ attachmentAction(a.name) }}</v-tooltip>
            </span>
        </div>
    </div>
    <div v-if="error" class="ferry-hint err ferry-extras-error">{{ error }}</div>
    <ExtraPreview
        :open="preview.open" :title="preview.title" :blob="preview.blob" :text="preview.text" :file-name="preview.title"
        :external="preview.external" :editable="!!preview.editKey" @close="closePreview" @edit="editFromPreview"
        @open-external="openExternal(preview.title)" />
</template>

<script lang="ts">
import ExtraPreview from "./ExtraPreview.vue";
import { mapState } from "pinia";
import useStore from "../../store";
import { clipboardClearNote } from "../../common/clipboardNote";
import { copySecretToClipboard, copyStringToClipboard } from "../../common/copyStringToClipboard";
import {
    canOpenExternally, formatSize, isImageName, loadAttachment, loadFieldValue, openAttachmentExternally, saveBlob
} from "../extras";
import { fillCustomField, pageHasTargets } from "../pageFields";

// Aufgeklappter Eintrag: Notiz, eigene Felder (z. B. Wiederherstellungscodes) und Anhänge des Eintrags.
// Geschützte Werte und Anhänge werden erst auf Klick aus KeePass geholt.
export default {
    components: { ExtraPreview },
    props: ["uuid", "dbFileName", "title"],
    emits: ["edit-extra"],
    data: () => ({
        notes: "",
        fields: [] as { name: string; isProtected: boolean; value: string; computedValue?: string; fieldId?: string; fieldName?: string }[],
        // Felder, deren zugeordnetes Feld die Seite gerade sichtbar hat: dort "In die Seite eintragen" (#64)
        onPage: [] as string[],
        filled: null as string,
        attachments: [] as { name: string; size: number }[],
        copied: null as string,
        error: null as string,
        // external: Knopf "Mit Standardprogramm öffnen" in der Vorschau (gespeicherte Bilder)
        // editKey: Zusatz, zu dem der Stift im Bearbeiten-Fenster springt ("notes", "f:<Feldname>", "a:<Anhang>")
        preview: { open: false, title: "", blob: null as Blob, text: null as string, external: false, editKey: null as string }
    }),
    computed: {
        ...mapState(useStore, ["KeePassDatabases"]),
        notesPreview: function (): string {
            const first = (this.notes ?? "").split(/\r?\n/).find(l => l.trim()) ?? "";
            return first.length > 80 ? first.slice(0, 80) + " …" : first;
        }
    },
    // Nach dem Speichern eines Eintrags lädt die Erweiterung die Datenbanken neu: dann auch diese Liste
    watch: {
        KeePassDatabases: function () {
            this.load();
        }
    },
    mounted: function () {
        this.load();
    },
    methods: {
        clearNote: function (): string {
            return clipboardClearNote();
        },
        load: async function () {
            try {
                const r = await chrome.runtime.sendMessage({ keepassferry: "getEntryExtras", uuid: this.uuid, dbFileName: this.dbFileName });
                this.notes = (r?.notes ?? "").trim();
                // Alle Felder unter "Erweitert", auch die einem Feld der Seite zugeordneten (oben stehen nur Benutzername/Passwort)
                this.fields = r?.fields ?? [];
                this.attachments = r?.attachments ?? [];
                const linked = this.fields.filter(f => f.fieldId || f.fieldName);
                const found = await pageHasTargets(linked.map(f => ({ id: f.fieldId, name: f.fieldName })));
                this.onPage = linked.filter((_, i) => found[i]).map(f => f.name);
            } catch (e) {
                // ohne Zusatzbereich
            }
        },
        isImage: isImageName,
        canOpenExternally,
        size: formatSize,
        copy: async function (key: string, value: string, secret = false) {
            await (secret ? copySecretToClipboard(value) : copyStringToClipboard(value));
            this.copied = key;
            setTimeout(() => (this.copied = null), 1500);
        },
        fillField: async function (f: { name: string; fieldId?: string; fieldName?: string }) {
            this.error = null;
            const outcome = await fillCustomField(this.uuid, this.dbFileName, f.name, { id: f.fieldId, name: f.fieldName });
            if (outcome === "canceled") return;
            if (outcome === "failed") {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            this.filled = f.name;
            setTimeout(() => (this.filled = null), 1500);
        },
        copyField: async function (f: { name: string; isProtected: boolean; value: string }) {
            // Kopieren: immer der aufgelöste Wert, auch bei Platzhaltern (#66)
            const value = await loadFieldValue(this.uuid, this.dbFileName, f.name, true);
            if (value === null || value === undefined) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            await this.copy(f.name, value, f.isProtected);
        },
        // Das Plugin öffnet eine temporäre Kopie und löscht sie selbst wieder
        openExternal: async function (name: string) {
            this.error = null;
            if (!(await openAttachmentExternally(this.uuid, this.dbFileName, name))) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            this.preview.open = false;
        },
        // Beim Schließen auch den (evtl. geschützten) Text vergessen
        closePreview: function () {
            this.preview = { open: false, title: "", blob: null, text: null, external: false, editKey: null };
        },
        editFromPreview: function () {
            const key = this.preview.editKey;
            this.closePreview();
            this.$emit("edit-extra", key);
        },
        showNotes: function () {
            this.preview = { open: true, title: this.$i18n("ferry_extras_notes"), blob: null, text: this.notes, external: false, editKey: "notes" };
        },
        // Geschützte Werte (z. B. Wiederherstellungscodes) erst jetzt aus KeePass holen
        showField: async function (f: { name: string; isProtected: boolean; value: string }) {
            this.error = null;
            const value = f.isProtected ? await loadFieldValue(this.uuid, this.dbFileName, f.name, false) : f.value ?? "";
            if (value === null || value === undefined) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            this.preview = { open: true, title: f.name, blob: null, text: value, external: false, editKey: "f:" + f.name };
        },
        // Bild: Vorschau; PDF/Text: Standardprogramm; alles andere: Speichern unter
        attachmentAction: function (name: string): string {
            return canOpenExternally(name) ? this.$i18n("ferry_attachment_show") : this.$i18n("ferry_attachment_save");
        },
        openAttachment: async function (a: { name: string }) {
            this.error = null;
            if (!isImageName(a.name) && canOpenExternally(a.name)) {
                await this.openExternal(a.name);
                return;
            }
            const blob = await loadAttachment(this.uuid, this.dbFileName, a.name);
            if (!blob) {
                this.error = this.$i18n("ferry_extras_load_failed");
                return;
            }
            if (isImageName(a.name)) this.preview = { open: true, title: a.name, blob, text: null, external: true, editKey: null };
            else saveBlob(blob, a.name);
        }
    }
};
</script>

<style>
/* Feine Linie zwischen Anmeldedaten (Benutzer, Passwort, Code) und Notizen/Feldern/Anhängen */
.ferry-extras {
    margin-top: 4px;
    padding-top: 4px;
    border-top: 1px solid var(--ferry-line);
}
.ferry-extra-row {
    min-height: 44px;
}
/* Klickfläche: dezente Hinterlegung wie bei den Einträgen der Trefferliste, keine Link-Optik */
.ferry-extra-open {
    display: flex;
    flex-direction: column;
    flex: 1;
    min-width: 0;
    margin-left: -8px;
    padding: 3px 8px;
    border-radius: 8px;
    cursor: pointer;
    outline: none;
}
.ferry-extra-open:hover,
.ferry-extra-open:focus-visible {
    background: rgba(var(--v-theme-on-surface), 0.06);
}
.ferry-extra-name {
    font-size: 13px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-extra-value {
    font-size: 12px;
    color: var(--ferry-muted);
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-extra-value.secret {
    letter-spacing: 0.08em;
}
.ferry-extras-error {
    padding-left: var(--ferry-row-indent, 44px);
}
</style>
