<template>
    <!-- KeePass gesperrt, nicht verbunden oder ohne Datenbank: Logo, Zustand, Hinweis und Knopf (Slot) -->
    <div class="ferry-empty">
        <SeasonLogo :size="64" :class="connected ? '' : 'ferry-empty-off'" />
        <span v-if="isPrerelease" class="ferry-prerelease">Prerelease</span>
        <div class="ferry-empty-title">{{ title }}</div>
        <div class="ferry-empty-text">{{ text }}</div>
        <slot />
    </div>
</template>

<script lang="ts">
import { IS_PRERELEASE } from "../../common/edition";
import SeasonLogo from "./SeasonLogo.vue";

export default {
    components: { SeasonLogo },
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
.ferry-empty > .ferry-logo {
    margin-bottom: 20px;
}
.ferry-empty > .ferry-logo.ferry-empty-off {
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
