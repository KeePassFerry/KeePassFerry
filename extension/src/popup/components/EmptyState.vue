<template>
    <!-- KeePass gesperrt, nicht verbunden oder ohne Datenbank: Logo, Zustand, Hinweis und Knopf (Slot) -->
    <div class="ferry-empty">
        <svg :class="connected ? '' : 'ferry-empty-off'" viewBox="0 0 128 128" width="64" height="64" aria-hidden="true">
            <rect x="4" y="4" width="120" height="120" rx="28" fill="#15497f" />
            <circle cx="42" cy="47" r="15" fill="none" stroke="#fff" stroke-width="9" />
            <path d="M57 47 H100 M88 47 V60 M99 47 V57" fill="none" stroke="#fff" stroke-width="9" stroke-linecap="round" stroke-linejoin="round" />
            <path d="M18 72 H110 L97 94 Q95 97 91 97 H37 Q33 97 31 94 Z" fill="#22c55e" />
            <path d="M20 108 q 8.8 -7 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0" fill="none" stroke="#7dd3fc" stroke-width="6" stroke-linecap="round" />
        </svg>
        <span v-if="isPrerelease" class="ferry-prerelease">Prerelease</span>
        <div class="ferry-empty-title">{{ title }}</div>
        <div class="ferry-empty-text">{{ text }}</div>
        <slot />
    </div>
</template>

<script lang="ts">
import { IS_PRERELEASE } from "../../common/edition";

export default {
    props: {
        connected: { type: Boolean, default: false },
        title: { type: String, default: "" },
        text: { type: String, default: "" }
    },
    data: () => ({ isPrerelease: IS_PRERELEASE })
};
</script>

<style>
.ferry-empty {
    display: flex;
    flex-direction: column;
    align-items: center;
    text-align: center;
    padding: 96px 28px 0;
}
.ferry-empty > svg {
    border-radius: 16px;
    margin-bottom: 20px;
}
.ferry-empty > svg.ferry-empty-off {
    filter: grayscale(1);
    opacity: 0.5;
}
.ferry-empty > .ferry-prerelease {
    margin: -8px 0 12px;
}
.ferry-empty-title {
    font-size: 16px;
    font-weight: 600;
    margin-bottom: 6px;
}
.ferry-empty-text {
    font-size: 13px;
    color: var(--ferry-muted);
    max-width: 290px;
    white-space: pre-line;
}
</style>
