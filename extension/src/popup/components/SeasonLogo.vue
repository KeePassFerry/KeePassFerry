<template>
    <!-- KeePassFerry-Symbol im Popup; zu Anlässen geschmückt (season.ts), dann mit kurzem Gruß beim Überfahren -->
    <span class="ferry-logo">
        <svg
            viewBox="0 0 128 128" :width="size" :height="size" :role="season ? 'img' : undefined"
            :aria-label="greeting || undefined" :aria-hidden="season ? undefined : 'true'">
            <rect x="4" y="4" width="120" height="120" rx="28" fill="#15497f" />
            <g v-if="season === 'newyear'">
                <path d="M94 20L94 10" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M97.5 21.1L103.4 13.1" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M99.7 24.1L109.2 21.1" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M99.7 27.9L109.2 30.9" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M97.5 30.9L103.4 38.9" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M94 32L94 42" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M90.5 30.9L84.6 38.9" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M88.3 27.9L78.8 30.9" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M88.3 24.1L78.8 21.1" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M90.5 21.1L84.6 13.1" stroke="#fde047" stroke-width="4" stroke-linecap="round" />
                <path d="M66 15.5L66 9.5" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M68.5 16.5L72.7 12.3" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M69.5 19L75.5 19" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M68.5 21.5L72.7 25.7" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M66 22.5L66 28.5" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M63.5 21.5L59.3 25.7" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M62.5 19L56.5 19" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M63.5 16.5L59.3 12.3" stroke="#5eead4" stroke-width="3" stroke-linecap="round" />
                <path d="M18 21L18 16" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M20.1 21.9L23.7 18.3" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M21 24L26 24" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M20.1 26.1L23.7 29.7" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M18 27L18 32" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M15.9 26.1L12.3 29.7" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M15 24L10 24" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <path d="M15.9 21.9L12.3 18.3" stroke="#fff" stroke-width="2.6" stroke-linecap="round" />
                <circle cx="94" cy="26" r="2.6" fill="#fff" />
            </g>
            <g v-else-if="season === 'easter'">
                <ellipse cx="67" cy="64" rx="9" ry="12" fill="#fde047" />
                <path d="M60 65l3.5-3 3.5 3 3.5-3 3.5 3" fill="none" stroke="#f97316" stroke-width="2.6" />
                <ellipse cx="27" cy="68" rx="9" ry="12" fill="#fb7185" />
                <path d="M20 69l3.5-3 3.5 3 3.5-3 3.5 3" fill="none" stroke="#fff" stroke-width="2.6" />
                <ellipse cx="110" cy="64" rx="9" ry="12" fill="#5eead4" />
                <path d="M103 65l3.5-3 3.5 3 3.5-3 3.5 3" fill="none" stroke="#0f766e" stroke-width="2.6" />
            </g>
            <g v-else-if="season === 'moon'">
                <circle cx="86" cy="30" r="24" fill="#fde68a" />
                <circle cx="78" cy="22" r="4" fill="#f5cf62" />
                <circle cx="94" cy="32" r="5.5" fill="#f5cf62" />
                <circle cx="92" cy="17" r="3" fill="#f5cf62" />
            </g>
            <circle cx="42" cy="47" r="15" fill="none" stroke="#fff" stroke-width="9" />
            <path d="M57 47 H100 M88 47 V60 M99 47 V57" fill="none" stroke="#fff" stroke-width="9" stroke-linecap="round" stroke-linejoin="round" />
            <path d="M18 72 H110 L97 94 Q95 97 91 97 H37 Q33 97 31 94 Z" fill="#22c55e" />
            <path d="M20 108 q 8.8 -7 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0 t 17.6 0" fill="none" stroke="#7dd3fc" stroke-width="6" stroke-linecap="round" />
            <g v-if="season === 'winter'">
                <path d="M4 32A28 28 0 0 1 32 4H96A28 28 0 0 1 124 32Q120 36 116 29Q110 17 101 17Q94 17 91 22Q86 27 81 20Q75 13 68 16Q61 21 54 16Q44 12 34 15Q22 18 13 30Q8 36 4 32Z" fill="#f4faff" stroke="#c3d7ea" stroke-width="1.5" />
                <path d="M15 76Q16 70 24 70H104Q112 70 113 76Q110 82 104 78Q97 85 90 78Q80 84 70 78Q58 85 48 78Q38 84 31 78Q20 83 15 76Z" fill="#fff" />
                <g fill="#fff">
                    <circle cx="80" cy="35" r="3.6" />
                    <circle cx="111" cy="55" r="3.6" />
                    <circle cx="15" cy="58" r="3.4" />
                </g>
            </g>
            <g v-else-if="season === 'christmas'">
                <g transform="rotate(-14 42 28)">
                    <path d="M23 27Q28 0 52-4Q76-4 78 16Q66 6 59 11Q62 18 62 27Z" fill="#e02424" />
                    <path d="M59 11Q62 18 62 27H55Q56 16 59 11Z" fill="#b91c1c" />
                    <rect x="18" y="22" width="48" height="12" rx="6" fill="#fff" stroke="#d5e3f1" stroke-width="1.5" />
                    <circle cx="79" cy="18" r="8" fill="#fff" stroke="#d5e3f1" stroke-width="1.5" />
                </g>
            </g>
            <g v-else-if="season === 'lunar'">
                <path d="M74 4V12M74 36V44" stroke="#fbbf24" stroke-width="3.5" stroke-linecap="round" />
                <ellipse cx="74" cy="24" rx="14" ry="11.5" fill="#ef2b2d" />
                <ellipse cx="74" cy="24" rx="5.5" ry="11.5" fill="none" stroke="#fbbf24" stroke-width="2" />
                <rect x="67" y="10" width="14" height="4.5" rx="2" fill="#fbbf24" />
                <rect x="67" y="33.5" width="14" height="4.5" rx="2" fill="#fbbf24" />
                <path d="M106 4V12M106 36V44" stroke="#fbbf24" stroke-width="3.5" stroke-linecap="round" />
                <ellipse cx="106" cy="24" rx="14" ry="11.5" fill="#ef2b2d" />
                <ellipse cx="106" cy="24" rx="5.5" ry="11.5" fill="none" stroke="#fbbf24" stroke-width="2" />
                <rect x="99" y="10" width="14" height="4.5" rx="2" fill="#fbbf24" />
                <rect x="99" y="33.5" width="14" height="4.5" rx="2" fill="#fbbf24" />
            </g>
            <g v-else-if="season === 'easter'">
                <g stroke="#cfe0f0" stroke-width="1.5">
                    <ellipse cx="31" cy="11" rx="8.5" ry="20" fill="#fff" transform="rotate(-12 31 11)" />
                    <ellipse cx="54" cy="11" rx="8.5" ry="20" fill="#fff" transform="rotate(14 54 11)" />
                </g>
                <ellipse cx="31" cy="12" rx="4" ry="13" fill="#f9a8b8" transform="rotate(-12 31 12)" />
                <ellipse cx="54" cy="12" rx="4" ry="13" fill="#f9a8b8" transform="rotate(14 54 12)" />
            </g>
            <g v-else-if="season === 'halloween'">
                <path d="M87 15Q86 7 93 5" fill="none" stroke="#4ade80" stroke-width="5" stroke-linecap="round" />
                <ellipse cx="78" cy="28" rx="11" ry="14" fill="#ea700c" />
                <ellipse cx="97" cy="28" rx="11" ry="14" fill="#ea700c" />
                <ellipse cx="87.5" cy="28" rx="12.5" ry="15" fill="#fb8c1e" />
                <path d="M76 27l5-7 5 7ZM90 27l5-7 5 7ZM75 32H101Q97 41 88 41T75 32Z" fill="#3b1d05" />
                <path d="M84 32h5v4h-5Z" fill="#fb8c1e" />
            </g>
        </svg>
        <v-tooltip v-if="greeting" location="bottom" activator="parent">{{ greeting }}</v-tooltip>
    </span>
</template>

<script lang="ts">
import { currentTimeZone, seasonFor } from "../../common/season";

export default {
    props: { size: { type: Number, default: 30 } },
    data: () => ({ season: seasonFor(new Date(), currentTimeZone()) }),
    computed: {
        greeting: function () {
            return this.season ? chrome.i18n.getMessage("ferry_season_" + this.season) : "";
        }
    }
};
</script>

<style>
.ferry-logo {
    display: inline-flex;
    flex: none;
}
.ferry-logo > svg {
    overflow: visible;
}
</style>
