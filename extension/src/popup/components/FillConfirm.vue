<template>
    <!-- Feld nur in einer fremden eingebetteten Seite oder einer Sandbox: nachfragen, bevor ein Wert dorthin geht -->
    <v-dialog :model-value="!!question.answer" max-width="340" @update:model-value="answer(false)">
        <v-card class="ferry-fill-confirm" rounded="lg" role="alertdialog" aria-labelledby="ferry-fill-title" aria-describedby="ferry-fill-text">
            <p id="ferry-fill-title" class="ferry-fill-title">
                <tabler-alert-triangle class="ferry-ico" />
                <span>{{ $i18n(question.sandboxed ? "ferry_fill_sandbox_title" : "ferry_fill_embedded_title") }}</span>
            </p>
            <p id="ferry-fill-text" class="ferry-fill-text">{{ $i18n(question.sandboxed ? "ferry_fill_sandbox_text" : "ferry_fill_embedded_text", [site, top]) }}</p>
            <div class="ferry-fill-actions">
                <v-btn size="small" variant="text" autofocus @click="answer(false)">{{ $i18n("cancel") }}</v-btn>
                <v-btn size="small" variant="flat" color="primary" @click="answer(true)">{{ $i18n("ferry_fill_embedded_ok") }}</v-btn>
            </div>
        </v-card>
    </v-dialog>
</template>

<script lang="ts">
import { displayDomains } from "../../common/displayDomain";
import { fillQuestion } from "../pageFields";

export default {
    data: () => ({ question: fillQuestion }),
    computed: {
        site: function (): string {
            return displayDomains(this.question.site);
        },
        top: function (): string {
            return displayDomains(this.question.top);
        }
    },
    methods: {
        answer: function (yes: boolean) {
            this.question.answer?.(yes);
        }
    }
};
</script>

<style>
.ferry-fill-confirm {
    padding: 16px;
}
.ferry-fill-title {
    display: flex;
    align-items: flex-start;
    gap: 8px;
    margin: 0 0 8px;
    font-size: 15px;
    font-weight: 600;
    line-height: 1.35;
}
.ferry-fill-title .ferry-ico {
    flex: none;
    margin-top: 2px;
    color: rgb(var(--v-theme-warning));
}
.ferry-fill-text {
    margin: 0;
    font-size: 13px;
    line-height: 1.45;
    overflow-wrap: anywhere;
}
.ferry-fill-actions {
    display: flex;
    flex-wrap: wrap;
    justify-content: flex-end;
    gap: 8px;
    margin-top: 14px;
}
</style>
