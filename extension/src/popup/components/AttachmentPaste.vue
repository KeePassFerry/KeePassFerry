<template>
    <div
        ref="zone"
        class="paste-zone"
        :class="{ active: dragOver, failed: failed }"
        tabindex="0"
        role="group"
        :aria-label="$i18n('attachment_paste_hint')"
        @paste="onPaste"
        @pointerenter="checkClipboard"
        @dragover.prevent="dragOver = true"
        @dragleave="dragOver = false"
        @drop.prevent="onDrop"
    >
        <template v-if="saving">
            <v-progress-circular indeterminate :size="18" :width="2" color="primary" />
            <span>{{ $i18n("attachment_saving") }}</span>
        </template>
        <template v-else>
            <img v-if="readyUrl" :src="readyUrl" class="thumb" alt="" />
            <tabler-photo-plus v-else class="ferry-ico icon"/>
            <div class="choice-body">
                <span v-if="readyUrl && !failed && !notice" class="msg">
                    {{ $i18n("ferry_image_ready") }} · {{ readySize }}
                </span>
                <span v-else class="msg">{{ failed ? $i18n("attachment_failed") : notice || $i18n("attachment_paste_hint") }}</span>
                <div class="choice-actions">
                    <v-btn
                        size="small" variant="text" color="primary" :disabled="clipboardHasImage === false"
                        @click="pasteClipboard">
                        <tabler-clipboard-text class="ferry-ico mr-1" />
                        {{ $i18n("ferry_paste_clipboard") }}
                    </v-btn>
                    <v-btn size="small" variant="text" color="primary" @click="($refs.file as HTMLInputElement).click()">
                        <tabler-folder-open class="ferry-ico mr-1" />
                        {{ $i18n("ferry_choose_file") }}
                    </v-btn>
                </div>
            </div>
            <input ref="file" type="file" accept="image/*" hidden @change="onFileChosen" />
        </template>
    </div>
</template>

<script lang="ts">
import { readClipboard, watchClipboard } from "../clipboard";
import { formatSize } from "../extras";

// Einfügezone im Bearbeiten-Fenster (Art "Bild"): "Aus Zwischenablage einfügen", Datei auswählen, Ablegen oder Strg+V
// in der (beim Öffnen fokussierten) Zone selbst. Angenommen werden nur Bilder, verkleinert und als Anhang vorgemerkt
// (z. B. Screenshot der Sicherheitsfragen); QR-Codes und Schlüssel gehören zur Art "Zwei-Faktor-Schlüssel".
// Gespeichert wird erst mit "Speichern" (EntryAddition).
const MAX_BYTES = 20 * 1024 * 1024;
// Kleine Anhänge halten die Datenbank schlank (KeePassium-AutoFill auf dem iPhone hat wenig Speicher)
const MAX_DIMENSION = 1600;
const TARGET_BYTES = 120 * 1024;

// Bild verkleinern und als JPEG speichern (KeePass zeigt JPEG direkt an, WebP nicht).
// Qualität und notfalls Größe werden schrittweise reduziert, bis das Ziel erreicht ist.
async function compressImage(file: File): Promise<Blob> {
    const bitmap = await createImageBitmap(file);
    try {
        let scale = Math.min(1, MAX_DIMENSION / Math.max(bitmap.width, bitmap.height));
        let best: Blob = null;
        for (let attempt = 0; attempt < 6; attempt++) {
            const w = Math.max(1, Math.round(bitmap.width * scale));
            const h = Math.max(1, Math.round(bitmap.height * scale));
            const canvas = new OffscreenCanvas(w, h);
            const ctx = canvas.getContext("2d");
            // Transparente Bereiche weiß statt schwarz
            ctx.fillStyle = "#ffffff";
            ctx.fillRect(0, 0, w, h);
            ctx.drawImage(bitmap, 0, 0, w, h);
            for (const quality of [0.82, 0.7, 0.58]) {
                const blob = await canvas.convertToBlob({ type: "image/jpeg", quality });
                if (!best || blob.size < best.size) best = blob;
                if (blob.size <= TARGET_BYTES) return blob;
            }
            scale *= 0.8;
        }
        return best;
    } finally {
        bitmap.close();
    }
}

export default {
    // initialFile: schon eingefügtes Bild (Bearbeiten-Fenster wechselt beim Einfügen eines Bildes hierher)
    props: ["uuid", "dbFileName", "title", "initialFile"],
    // ready: verkleinertes Bild liegt bereit (vorgemerkt wird es erst mit "Hinzufügen" im Bearbeiten-Fenster)
    emits: ["ready"],
    data: () => ({
        dragOver: false,
        saving: false,
        readyUrl: null as string,
        readySize: "",
        failed: false,
        notice: null as string,
        clipboardHasImage: null as boolean,
        stopClipboardWatch: null as () => void
    }),
    mounted: function () {
        window.addEventListener("focus", this.checkClipboard);
        this.checkClipboard();
        // Ein Bild kann bei offenem Popup in die Zwischenablage kommen, ohne dass es den Fokus verliert
        this.stopClipboardWatch = watchClipboard(() => this.checkClipboard());
        if (this.initialFile) this.save(this.initialFile);
        else this.$nextTick(() => (this.$refs.zone as HTMLElement)?.focus());
    },
    beforeUnmount: function () {
        window.removeEventListener("focus", this.checkClipboard);
        this.stopClipboardWatch?.();
        if (this.readyUrl) URL.revokeObjectURL(this.readyUrl);
    },
    methods: {
        // Knopf nur aktiv, wenn ein Bild bereitliegt; ohne Erlaubnis unbekannt (aktiv, führt zur Einstellung).
        // Geprüft beim Öffnen, bei Rückkehr ins Popup, wenn die Maus in den Kasten kommt und bei jeder Änderung der
        // Zwischenablage (watchClipboard)
        checkClipboard: async function () {
            const content = await readClipboard(false);
            this.clipboardHasImage = content === "denied" || content === "unknown" ? null : content !== "empty" && !!content.image;
        },
        pasteClipboard: async function () {
            this.notice = null;
            this.failed = false;
            const content = await readClipboard();
            if (content === "denied") this.notice = this.$i18n("ferry_clipboard_denied");
            else if (content === "empty" || content === "unknown") this.notice = this.$i18n("ferry_clipboard_empty");
            else if (content.image) this.save(content.image);
            else this.notice = this.$i18n("ferry_clipboard_no_image");
        },
        onFileChosen: function (e: Event) {
            const input = e.target as HTMLInputElement;
            const file = input.files?.[0];
            input.value = "";
            if (file && file.type.startsWith("image/")) this.save(file);
        },
        onPaste: function (e: ClipboardEvent) {
            const file = Array.from(e.clipboardData?.items ?? [])
                .find(i => i.kind === "file" && i.type.startsWith("image/"))
                ?.getAsFile();
            e.preventDefault();
            this.notice = null;
            if (file) this.save(file);
            else this.notice = this.$i18n("ferry_clipboard_no_image");
        },
        onDrop: function (e: DragEvent) {
            this.dragOver = false;
            const file = Array.from(e.dataTransfer?.files ?? []).find(f => f.type.startsWith("image/"));
            if (file) this.save(file);
        },
        // Bild verkleinern und vormerken; gespeichert wird mit "Speichern" im Bearbeiten-Fenster
        save: async function (file: File) {
            this.failed = false;
            if (file.size > MAX_BYTES) {
                this.failed = true;
                return;
            }
            this.saving = true;
            try {
                const compressed = await compressImage(file);
                const buffer = new Uint8Array(await compressed.arrayBuffer());
                let binary = "";
                for (let i = 0; i < buffer.length; i += 0x8000) {
                    binary += String.fromCharCode(...buffer.subarray(i, i + 0x8000));
                }
                if (this.readyUrl) URL.revokeObjectURL(this.readyUrl);
                this.readyUrl = URL.createObjectURL(compressed);
                this.readySize = formatSize(compressed.size);
                this.$emit("ready", {
                    // Eingefügte Bilder heißen meist "image.png"; dann vergibt das Plugin Datum und Uhrzeit.
                    // Die Endung passt das Plugin an den tatsächlichen Typ (JPEG) an.
                    fileName: file.name && file.name !== "image.png" ? file.name : "",
                    data: btoa(binary),
                    size: compressed.size,
                    // für die Vorschau vor dem Speichern
                    blob: compressed
                });
            } catch (e) {
                this.failed = true;
            }
            this.saving = false;
        }
    }
};
</script>

<style scoped>
.paste-zone {
    display: flex;
    align-items: center;
    gap: 10px;
    margin: 8px 0 4px;
    padding: 10px 12px;
    border: 1.5px dashed rgba(var(--v-theme-on-surface), 0.28);
    border-radius: 10px;
    font-size: 12.5px;
    color: rgba(var(--v-theme-on-surface), 0.75);
    white-space: normal;
}
.paste-zone:focus-visible {
    outline: 2px solid rgb(var(--v-theme-primary));
    outline-offset: 2px;
}
.paste-zone.active {
    border-color: rgb(var(--v-theme-primary));
    background: rgba(var(--v-theme-primary), 0.06);
}
.paste-zone.done {
    border-style: solid;
    border-color: rgba(22, 163, 74, 0.6);
    background: rgba(22, 163, 74, 0.08);
    color: inherit;
}
.paste-zone.failed {
    border-style: solid;
    border-color: rgba(var(--v-theme-error), 0.6);
}
.icon {
    font-size: 20px;
    flex: none;
}
.icon.ok {
    color: rgb(var(--v-theme-success));
}
.choice-body {
    display: flex;
    flex-direction: column;
    gap: 4px;
    min-width: 0;
}
.choice-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0 4px;
    margin: 2px 0 0 -8px;
}
/* Knopfsymbole bündig mit dem Text darüber: Innenabstand 8 px, um genau so viel nach links gerückt */
.choice-actions :deep(.v-btn) {
    padding: 0 8px;
}
.strong {
    font-weight: 600;
}
.thumb {
    width: 44px;
    height: 32px;
    object-fit: cover;
    border-radius: 4px;
    flex: none;
}
.msg {
    min-width: 0;
}
</style>
