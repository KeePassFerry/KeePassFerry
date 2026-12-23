<template>
    <div v-if="useful" class="ferry-row">
        <span class="ferry-row-icon">
            <tabler-lock v-if="secret" class="ferry-ico" />
            <tabler-user v-else-if="kind === 'username'" class="ferry-ico" />
            <tabler-text-caption v-else class="ferry-ico" />
        </span>
        <!-- Eigene Felder (z. B. aus einem Stringfeld) mit Namen darüber, wie unter "Im Eintrag gespeichert" -->
        <span v-if="label" class="ferry-row-value ferry-row-labelled">
            <span class="ferry-row-label">{{ label }}</span>
            <span class="ferry-row-sub" :class="{ secret: secret && !revealed }">{{ displayValue }}</span>
            <v-tooltip location="bottom" activator="parent">{{ tooltip }}</v-tooltip>
        </span>
        <span v-else class="ferry-row-value" :class="{ secret: secret && !revealed }">
            {{ displayValue }}
            <v-tooltip location="bottom" activator="parent">{{ tooltip }}</v-tooltip>
        </span>
        <button
            v-if="secret" type="button" class="ferry-ib"
            :aria-label="revealed ? $i18n('ferry_generator_hide') : $i18n('ferry_generator_show')" @click="toggleReveal">
            <tabler-eye-off v-if="revealed" class="ferry-ico" />
            <tabler-eye v-else class="ferry-ico" />
            <v-tooltip location="top" activator="parent">{{ revealed ? $i18n("ferry_generator_hide") : $i18n("ferry_generator_show") }}</v-tooltip>
        </button>
        <button v-if="canFill" type="button" class="ferry-ib" :class="{ ok: filled }" :aria-label="$i18n('ferry_fill_into_page')" @click="fillIntoPage">
            <tabler-check v-if="filled" class="ferry-ico" />
            <tabler-arrow-bar-to-down v-else class="ferry-ico" />
            <v-tooltip location="top" activator="parent">{{ $i18n("ferry_fill_into_page") }}</v-tooltip>
        </button>
        <button type="button" class="ferry-ib" :class="{ ok: copied }" :aria-label="$i18n('copy_value_to_clipboard')" @click="copyValue">
            <tabler-check v-if="copied" class="ferry-ico" />
            <tabler-copy v-else class="ferry-ico" />
            <v-tooltip location="top" activator="parent">{{ $i18n("copy_value_to_clipboard") }}<template v-if="secret && clearNote()"><span class="ferry-tip-note">{{ clearNote() }}</span></template></v-tooltip>
        </button>
    </div>
</template>

<script lang="ts">
import { copySecretToClipboard, copyStringToClipboard } from "../../common/copyStringToClipboard";
import { clipboardClearNote } from "../../common/clipboardNote";
import { Field } from "../../common/model/Field";
import { tooltipDelay } from "../../common/Timings";
import { pageFieldKinds, fillPageField } from "../pageFields";

// kind: "username" bzw. "password", wenn die Zeile in ein Feld der Seite eingetragen werden kann
export default {
    // source: Titel des Eintrags, aus dem der Wert per Feldreferenz stammt (#62)
    props: ["field", "kind", "uuid", "dbFileName", "source"],
    data: () => ({
        revealed: false,
        copied: false,
        filled: false,
        pageHasField: false,
        tooltipDelay: tooltipDelay
    }),
    computed: {
        displayValue: function () {
            return Field.getDisplayValue(this.field, this.revealed);
        },
        // Passwortfeld der Seite oder in KeePass geschützter Wert (#50)
        secret: function (): boolean {
            return this.field.type === "password" || !!this.field.isProtected;
        },
        // Wert entsteht beim Ausfüllen aus Platzhaltern (#66)
        isComputed: function (): boolean {
            return this.field.storedValue !== undefined;
        },
        tooltip: function () {
            // Platzhalter nur bei offenen Feldern zeigen: bei Passwörtern stünde z. B. "geheim{TIMEOTP}" im Klartext da
            if (this.isComputed) {
                return this.secret
                    ? this.$i18n("ferry_value_computed_hint_secret")
                    : this.$i18n("ferry_value_computed_hint", [this.field.storedValue]);
            }
            return Field.getDisplayTooltip(this.field, this.revealed);
        },
        // Name eigener Felder; nicht bei Benutzername/Passwort und nicht bei internen Kennungen alter Felder
        label: function (): string {
            if (this.source) return this.$i18n("ferry_value_from", [this.source]);
            const name = this.fieldName;
            if (this.isComputed) return name ? name + " · " + this.$i18n("ferry_value_computed") : this.$i18n("ferry_value_computed");
            return name;
        },
        fieldName: function (): string {
            const name: string = this.field.name ?? "";
            if (!name || name === "KeePass username" || name === "KeePass password" || this.kind === "username") return "";
            if (/^[A-Za-z0-9+/]{22}==$/.test(name)) return "";
            return name;
        },
        useful: function () {
            // Häkchen-Felder ("boolean", z. B. "Angemeldet bleiben") sind nur fürs Ausfüllen da, nicht zum Anzeigen
            return this.field.type !== "boolean" && this.displayValue.length > 0;
        },
        fieldStyle: function () {
            return this.field.type === "password" ? "cursor: pointer" : "cursor: default";
        },
        canFill: function () {
            return !!this.kind && this.pageHasField;
        }
    },
    mounted: async function () {
        if (this.kind) this.pageHasField = !!(await pageFieldKinds())[this.kind];
    },
    methods: {
        clearNote: function (): string {
            return clipboardClearNote();
        },
        toggleReveal: function () {
            this.revealed = !this.revealed;
        },
        copyValue: async function () {
            const value = Field.getDisplayValue(this.field, true);
            await (this.field.type === "password" || this.field.isProtected ? copySecretToClipboard(value) : copyStringToClipboard(value));
            this.copied = true;
            setTimeout(() => (this.copied = false), 1500);
        },
        fillIntoPage: async function () {
            if (await fillPageField(this.kind, this.uuid, this.dbFileName, Field.getDisplayValue(this.field, true))) {
                this.filled = true;
                setTimeout(() => (this.filled = false), 1500);
            }
        }
    }
};
</script>

<style>
/* Wertezeile im aufgeklappten Eintrag, bündig unter dem Titel (Kachel 34 px + Abstand) */
.ferry-row {
    display: flex;
    align-items: center;
    gap: 6px;
    min-height: 36px;
    /* Aufgeklappter Eintrag setzt das kleiner (Symbole unter der Kachel) */
    padding-left: var(--ferry-row-indent, 44px);
}
.ferry-row-icon {
    display: inline-flex;
    width: 22px;
    flex: none;
    color: var(--ferry-faint);
}
.ferry-row-value {
    flex: 1;
    min-width: 0;
    font-size: 13px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-row-value.secret {
    letter-spacing: 0.08em;
}
.ferry-row-labelled {
    display: flex;
    flex-direction: column;
    padding: 4px 0;
}
.ferry-row-label {
    font-size: 13px;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-row-sub {
    font-size: 12px;
    color: var(--ferry-muted);
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-row-sub.secret {
    letter-spacing: 0.08em;
}
</style>
