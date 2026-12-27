<template>
    <v-dialog
        :model-value="true" fullscreen persistent :scrim="false" :transition="dialogTransition"
        @keydown.esc="cancel">
        <v-card class="ferry-gen">
            <div class="ferry-gen-head">
                <span class="ferry-gen-title">{{ $i18n("ferry_generator_heading") }}</span>
                <v-btn variant="text" icon size="small" @click="cancel">
                    <v-tooltip location="start" activator="parent">{{ cancelButtonText }}</v-tooltip>
                    <tabler-x class="ferry-ico" />
                </v-btn>
            </div>
            <div class="ferry-gen-body">
                <!-- Woher das Profil kommt; ohne Profile von KeePass gibt es nichts umzuschalten -->
                <div v-if="keepassNames.length" class="ferry-gen-source" role="radiogroup" :aria-label="$i18n('password_profile')">
                    <label v-for="s of sources" :key="s.title" :class="{ active: isKeePass === s.keepass }">
                        <input type="radio" name="ferry-gen-source" :checked="isKeePass === s.keepass" @change="sourcePicked(s.keepass)">{{ s.title }}
                    </label>
                </div>
                <v-select
                    v-model="selectedProfile" :items="items" :label="$i18n('password_profile')"
                    variant="outlined" density="comfortable" color="primary" hide-details
                    @update:model-value="profilePicked">
                    <template v-if="isSiteProfile" #prepend-inner>
                        <tabler-world-check class="ferry-ico ferry-gen-site-ico" />
                    </template>
                </v-select>
                <!-- Regeln der Website (Passwortfeld oder Apples Password Manager Resources) -->
                <div v-if="isSiteProfile" class="ferry-gen-rules">
                    <div class="ferry-gen-chips">
                        <span v-for="c of ruleChips" :key="c" class="ferry-gen-chip">{{ c }}</span>
                    </div>
                    <p class="ferry-gen-note">{{ $i18n("ferry_generator_site_rules_hint") }}</p>
                </div>
                <div class="ferry-gen-pw" :class="{ hidden: !revealed }">
                    <span class="ferry-gen-value">{{ renderedPassword || "—" }}</span>
                    <div class="ferry-gen-tools">
                        <v-btn variant="text" icon size="small" :disabled="!selectedProfile" @click="regenerate">
                            <v-tooltip location="top" activator="parent">{{ $i18n("ferry_generator_again") }}</v-tooltip>
                            <tabler-refresh class="ferry-ico" />
                        </v-btn>
                        <v-btn variant="text" icon size="small" @click="revealed = !revealed">
                            <v-tooltip location="top" activator="parent">
                                {{ revealed ? $i18n("ferry_generator_hide") : $i18n("ferry_generator_show") }}
                            </v-tooltip>
                            <tabler-eye-off v-if="revealed" class="ferry-ico"/>
                            <tabler-eye v-else class="ferry-ico"/>
                        </v-btn>
                        <v-btn variant="text" icon size="small" :disabled="disabled" :color="copied ? 'success' : undefined" @click="copyOnly">
                            <v-tooltip location="top" activator="parent">{{ $i18n("copy_value_to_clipboard") }}<template v-if="clearNote()"><span class="ferry-tip-note">{{ clearNote() }}</span></template></v-tooltip>
                            <tabler-check v-if="copied" class="ferry-ico"/>
                            <tabler-copy v-else class="ferry-ico"/>
                        </v-btn>
                    </div>
                </div>
                <p v-if="isRecommended" class="ferry-gen-note">{{ recommendedHint }}</p>
                <div v-else-if="isManual" class="ferry-gen-options">
                    <p v-if="manualProblem" class="ferry-gen-note ferry-gen-warn">{{ manualProblem }}</p>
                    <div class="ferry-gen-length">
                        <span id="ferry-gen-length-label">{{ $i18n("ferry_generator_length") }}</span>
                        <v-slider
                            :model-value="manual.length" :min="lengthMin" :max="lengthMax" :step="1" color="primary"
                            hide-details aria-labelledby="ferry-gen-length-label"
                            @update:model-value="v => manualChanged({ length: v })" />
                        <input
                            class="ferry-gen-length-number" type="number" :min="lengthMin" :max="lengthMax" :value="manual.length"
                            aria-labelledby="ferry-gen-length-label" @change="lengthTyped">
                    </div>
                    <v-checkbox
                        v-for="c of charSets" :key="c.key" :model-value="manual.sets.includes(c.key)" :label="c.label"
                        density="compact" color="primary" hide-details @update:model-value="v => setToggled(c.key, !!v)" />
                    <v-checkbox
                        :model-value="manual.noLookAlikes" :label="$i18n('ferry_generator_no_look_alikes')" density="compact"
                        color="primary" hide-details @update:model-value="v => manualChanged({ noLookAlikes: !!v })" />
                    <v-text-field
                        :model-value="manual.exclude" :label="$i18n('ferry_generator_exclude')" variant="outlined" class="ferry-gen-exclude"
                        density="compact" color="primary" hide-details maxlength="100" autocomplete="off" spellcheck="false"
                        @update:model-value="v => manualChanged({ exclude: v ?? '' })" />
                </div>
                <div v-else-if="isWords" class="ferry-gen-options">
                    <p v-if="wordsProblem" class="ferry-gen-note ferry-gen-warn">{{ wordsProblem }}</p>
                    <p v-else class="ferry-gen-note ferry-gen-words-hint">{{ $i18n("ferry_generator_words_hint") }}</p>
                    <div class="ferry-gen-length">
                        <span id="ferry-gen-count-label">{{ $i18n("ferry_generator_word_count") }}</span>
                        <v-slider
                            :model-value="words.count" :min="wordsMin" :max="wordsMax" :step="1" color="primary"
                            hide-details aria-labelledby="ferry-gen-count-label"
                            @update:model-value="v => wordsChanged({ count: v })" />
                        <input
                            class="ferry-gen-length-number" type="number" :min="wordsMin" :max="wordsMax" :value="words.count"
                            aria-labelledby="ferry-gen-count-label" @change="wordCountTyped">
                    </div>
                    <v-checkbox
                        :model-value="words.capitalize" :label="$i18n('ferry_generator_capitalize')" density="compact"
                        color="primary" hide-details @update:model-value="v => wordsChanged({ capitalize: !!v })" />
                    <v-checkbox
                        :model-value="words.digit" :label="$i18n('ferry_generator_add_digit')" density="compact"
                        color="primary" hide-details @update:model-value="v => wordsChanged({ digit: !!v })" />
                    <v-text-field
                        :model-value="words.separator" :label="$i18n('ferry_generator_separator')" variant="outlined" class="ferry-gen-exclude"
                        density="compact" color="primary" hide-details :maxlength="separatorMax" autocomplete="off" spellcheck="false"
                        @update:model-value="v => wordsChanged({ separator: v ?? '' })" />
                </div>
                <div v-else-if="isKeePass" class="ferry-gen-options">
                    <p v-if="keepassProblem" class="ferry-gen-note ferry-gen-warn">{{ keepassProblem }}</p>
                    <p v-if="!keepassFailed" class="ferry-gen-note ferry-gen-words-hint">{{ $i18n("ferry_generator_keepass_hint") }}</p>
                    <v-btn variant="outlined" color="primary" rounded="lg" size="small" class="ferry-gen-keepass-edit" @click="editInKeePass">
                        <tabler-external-link class="ferry-ico" />{{ $i18n("ferry_generator_keepass_edit") }}
                    </v-btn>
                </div>
                <template v-if="!standalone">
                    <p class="ferry-gen-note">{{ $i18n("password_will_be_set_on_field") }}</p>
                    <v-checkbox v-model="forceCopy" :label="$i18n('also_copy_to_clipboard')" density="compact" color="primary" hide-details />
                    <p v-if="forceCopyHint" class="ferry-gen-note">{{ forceCopyHint }}</p>
                </template>
            </div>
            <div class="ferry-gen-actions">
                <v-btn variant="text" rounded="lg" @click="cancel">
                    {{ cancelButtonText }}
                </v-btn>
                <v-btn v-if="canInsert" variant="text" rounded="lg" :disabled="disabled" @click="ok">
                    {{ okButtonText }}
                </v-btn>
                <v-btn v-if="canInsert" variant="flat" color="primary" rounded="lg" :disabled="disabled" @click="insert">
                    {{ $i18n("generator_action_insert") }}
                </v-btn>
                <v-btn v-else variant="flat" color="primary" rounded="lg" :disabled="disabled" @click="ok">
                    {{ okButtonText }}
                </v-btn>
            </div>
        </v-card>
    </v-dialog>
</template>

<script lang="ts">
import { clipboardClearNote } from "../clipboardNote";
import { generatePassword, parsePasswordRules, passwordRulesForHost, readPageFieldRules, summarizeRules } from "../../common/passwordRules";
import {
    ALL_SETS, MANUAL_DEFAULT, MAX_LENGTH, MAX_SEPARATOR, MAX_WORDS, MIN_LENGTH, MIN_WORDS, WORDS_DEFAULT, keepassProfile, keepassProfileName,
    loadGeneratorSettings, loadWordList, manualPassword, poolSize, recommendedLength, recommendedPassword, saveGeneratorSettings, validLength,
    validWordCount, wordsPassword
} from "../../common/passwordGenerator";
import type { CharSetName, ChosenProfile, KeePassProfile, ManualProfile, OwnProfile, WordsProfile } from "../../common/passwordGenerator";
import { $STRF } from "../../common/DollarPolyfills";

// "site": Regeln der aktuellen Website, nur dort in der Liste
type ProfileName = "site" | ChosenProfile;
type ProfileItem = { title: string; value: ProfileName };

// Änderungen erst speichern, wenn kurz nichts mehr geändert wird
const SAVE_DELAY_MS = 400;
let saveTimer: number = null;
// Geladene Wortliste für "Wörter"
let wordList: string[] = null;
// Nummer der letzten Anfrage an KeePass: eine überholte Antwort zählt nicht mehr
let keepassRequest = 0;
let onWindowFocus: (windowId: number) => void = null;

function askBackground<T>(request: string, name?: string): Promise<T> {
    return chrome.runtime.sendMessage({ keepassferry: request, name }).catch((): T => null);
}

export default {
    props: ["standalone", "topmost", "canInsert"],
    emits: ["copy-to-clipboard", "dialog-closed", "insert"],
    data: () => ({
        selectedProfile: "" as ProfileName | "",
        // Zuletzt gewählt; gilt überall, wo es keine Regeln der Website gibt
        chosen: "recommended" as ChosenProfile,
        forceCopy: false,
        revealed: true,
        copied: false,
        password: "",
        // Passwortregel der aktuellen Website (Domain und Regeltext) oder null
        siteRule: null as { domain: string; text: string } | null,
        // Höchstlänge am Passwortfeld der Seite (0: keine Angabe)
        pageMaxLength: 0,
        manual: { ...MANUAL_DEFAULT } as ManualProfile,
        lengthMin: MIN_LENGTH,
        lengthMax: MAX_LENGTH,
        words: { ...WORDS_DEFAULT } as WordsProfile,
        wordsMin: MIN_WORDS,
        wordsMax: MAX_WORDS,
        separatorMax: MAX_SEPARATOR,
        // Umschalter über der Auswahl
        sources: [{ title: "KeePassFerry", keepass: false }, { title: "KeePass", keepass: true }],
        // Zuletzt gewähltes Profil je Seite, wird gespeichert
        lastOwn: "recommended" as OwnProfile,
        lastKeePass: "" as KeePassProfile | "",
        // Vor dem Umschalten galten die Regeln der Website: beim Zurückschalten wieder
        siteBefore: false,
        // Profile von KeePass; leer ohne Verbindung
        keepassNames: [] as string[],
        keepassFailed: false,
        // Von KeePass deaktiviert, bis die Profile dort freigegeben sind
        keepassDisabled: false,
        // In KeePass zum Bearbeiten geöffnet: bei der Rückkehr neu erzeugen
        keepassEditing: false
    }),
    computed: {
        isSiteProfile: function (): boolean {
            return this.selectedProfile === "site";
        },
        isRecommended: function (): boolean {
            return this.selectedProfile === "recommended";
        },
        isManual: function (): boolean {
            return this.selectedProfile === "manual";
        },
        isWords: function (): boolean {
            return this.selectedProfile === "words";
        },
        isKeePass: function (): boolean {
            return keepassProfileName(this.selectedProfile) !== null;
        },
        keepassProblem: function (): string {
            if (this.keepassDisabled) return this.$i18n("ferry_generator_keepass_disabled");
            if (this.keepassFailed) return this.$i18n("ferry_generator_keepass_failed");
            if (this.pageMaxLength && this.password.length > this.pageMaxLength) {
                return $STRF("ferry_generator_keepass_too_long", [String(this.pageMaxLength), String(this.password.length)]);
            }
            return "";
        },
        // Das erzeugte Passwort ist länger, als das Passwortfeld der Website erlaubt
        wordsProblem: function (): string {
            if (this.pageMaxLength && this.password.length > this.pageMaxLength) return $STRF("ferry_generator_too_long", [String(this.pageMaxLength)]);
            return "";
        },
        recommendedHint: function (): string {
            return $STRF("ferry_generator_recommended_hint", [String(recommendedLength(this.pageMaxLength))]);
        },
        charSets: function (): { key: CharSetName; label: string }[] {
            return ALL_SETS.map(key => ({ key, label: this.$i18n("ferry_generator_set_" + key) }));
        },
        // Warum die Auswahl kein oder kein brauchbares Passwort ergibt
        manualProblem: function (): string {
            if (!poolSize(this.manual)) return this.$i18n("ferry_generator_no_chars");
            if (this.pageMaxLength && this.manual.length > this.pageMaxLength) return $STRF("ferry_generator_too_long", [String(this.pageMaxLength)]);
            return "";
        },
        items: function (): ProfileItem[] {
            if (this.isKeePass) return this.keepassNames.map(name => ({ title: name, value: keepassProfile(name) }));
            const own: ProfileItem[] = [
                { title: this.$i18n("ferry_generator_recommended"), value: "recommended" },
                { title: this.$i18n("ferry_generator_words"), value: "words" },
                { title: this.$i18n("ferry_generator_manual"), value: "manual" }
            ];
            return this.siteRule ? [{ title: $STRF("ferry_generator_site_profile", [this.siteRule.domain]), value: "site" }, ...own] : own;
        },
        ruleChips: function () {
            if (!this.isSiteProfile) return [];
            const s = summarizeRules(parsePasswordRules(this.siteRule.text));
            const chips: string[] = [];
            if (s.minLength && s.maxLength) {
                chips.push(s.minLength === s.maxLength
                    ? $STRF("ferry_generator_rule_exact", [String(s.maxLength)])
                    : $STRF("ferry_generator_rule_range", [String(s.minLength), String(s.maxLength)]));
            } else if (s.minLength) chips.push($STRF("ferry_generator_rule_min", [String(s.minLength)]));
            else if (s.maxLength) chips.push($STRF("ferry_generator_rule_max", [String(s.maxLength)]));
            for (const set of s.required) {
                const names = set.includes("upper") && set.includes("lower")
                    ? ["letter", ...set.filter(c => c !== "upper" && c !== "lower")]
                    : set;
                chips.push(names.map(c => this.$i18n("ferry_generator_class_" + c)).join(" " + this.$i18n("ferry_generator_or") + " "));
            }
            if (s.specialChars) chips.push($STRF("ferry_generator_rule_special_only", [s.specialChars]));
            return chips;
        },
        disabled: function () {
            return !this.password;
        },
        forceCopyHint: function () {
            return this.forceCopy ? this.$i18n("generatePassword_done_2") : "";
        },
        renderedPassword: function () {
            return this.revealed ? this.password : "*".repeat(this.password.length);
        },
        okButtonText: function () {
            if (this.standalone) {
                return this.$i18n("generator_action_copy");
            } else if (this.forceCopy) {
                return this.$i18n("generator_action_apply_and_copy");
            } else {
                return this.$i18n("generator_action_apply");
            }
        },
        cancelButtonText: function () {
            return this.standalone ? this.$i18n("close") : this.$i18n("cancel");
        },
        dialogTransition: function () {
            return this.topmost ? "false" : "dialog-transition";
        }
    },
    mounted: async function () {
        const [settings] = await Promise.all([loadGeneratorSettings(), this.loadSiteRule(), this.loadKeePassProfiles()]);
        this.manual = settings.manual;
        this.words = settings.words;
        this.chosen = settings.profile;
        this.lastOwn = settings.own;
        this.lastKeePass = settings.keepass;
        // Website mit bekannten Passwortregeln: passendes Profil vorauswählen
        this.selectedProfile = this.siteRule ? "site" : this.available(this.chosen) ? this.chosen : "recommended";
        this.regenerate();
        onWindowFocus = windowId => {
            if (windowId !== chrome.windows.WINDOW_ID_NONE) this.backInBrowser();
        };
        chrome.windows?.onFocusChanged.addListener(onWindowFocus);
    },
    beforeUnmount: function () {
        if (onWindowFocus) chrome.windows?.onFocusChanged.removeListener(onWindowFocus);
        onWindowFocus = null;
        keepassRequest++;
        this.saveSettings();
    },
    methods: {
        clearNote: function (): string {
            return clipboardClearNote();
        },
        // Ausstehende Änderung speichern; eine leere Auswahl bleibt ungespeichert
        saveSettings: function () {
            if (saveTimer === null) return;
            window.clearTimeout(saveTimer);
            saveTimer = null;
            if (poolSize(this.manual)) {
                saveGeneratorSettings({ profile: this.chosen, own: this.lastOwn, keepass: this.lastKeePass, manual: this.manual, words: this.words });
            }
        },
        saveSoon: function () {
            if (saveTimer !== null) window.clearTimeout(saveTimer);
            saveTimer = window.setTimeout(() => this.saveSettings(), SAVE_DELAY_MS);
        },
        // Die Profile werden nie gespeichert, sondern jedes Mal bei KeePass abgefragt
        loadKeePassProfiles: async function () {
            this.keepassNames = (await askBackground<string[]>("getGeneratorProfiles")) ?? [];
        },
        // Ein KeePass-Profil gibt es nur mit Verbindung und solange es in KeePass steht
        available: function (profile: ProfileName | ""): boolean {
            const name = keepassProfileName(profile);
            return name === null || this.keepassNames.includes(name);
        },
        editInKeePass: function () {
            this.keepassEditing = true;
            askBackground("openPasswordGenerator", keepassProfileName(this.selectedProfile));
        },
        backInBrowser: async function () {
            const edited = this.keepassEditing;
            this.keepassEditing = false;
            await this.loadKeePassProfiles();
            if (!this.available(this.selectedProfile)) this.selectedProfile = "recommended";
            else if (!edited || !this.isKeePass) return;
            this.regenerate();
        },
        keepassGenerate: async function () {
            const request = ++keepassRequest;
            const password = await askBackground<string>("generateFromProfile", keepassProfileName(this.selectedProfile));
            const disabled = !password && (await askBackground<boolean>("generatorProfilesEnabled")) === false;
            if (request !== keepassRequest || !this.isKeePass) return;
            this.password = password ?? "";
            this.keepassDisabled = disabled;
            this.keepassFailed = !password;
        },
        regenerate: function () {
            this.keepassFailed = false;
            this.keepassDisabled = false;
            try {
                if (this.isSiteProfile) this.password = generatePassword(parsePasswordRules(this.siteRule.text));
                else if (this.isManual) this.password = manualPassword(this.manual);
                else if (this.isWords) this.wordsGenerate();
                else if (this.isKeePass) this.keepassGenerate();
                else this.password = recommendedPassword(this.pageMaxLength);
            } catch (e) {
                this.password = "";
            }
        },
        // Die Wortliste wird beim ersten Mal geladen; bis dahin steht kein Passwort da
        wordsGenerate: async function () {
            if (!wordList) {
                this.password = "";
                try {
                    wordList = await loadWordList(chrome.i18n.getMessage("ferry_locale"));
                } catch (e) {
                    return;
                }
                if (!this.isWords) return;
            }
            this.password = wordsPassword(wordList, this.words);
        },
        wordsChanged: function (change: Partial<WordsProfile>) {
            this.words = { ...this.words, ...change };
            this.saveSoon();
            this.regenerate();
        },
        wordCountTyped: function (e: Event) {
            const input = e.target as HTMLInputElement;
            this.wordsChanged({ count: validWordCount(input.value) });
            input.value = String(this.words.count);
        },
        setToggled: function (key: CharSetName, on: boolean) {
            this.manualChanged({ sets: ALL_SETS.filter(k => (k === key ? on : this.manual.sets.includes(k))) });
        },
        manualChanged: function (change: Partial<ManualProfile>) {
            this.manual = { ...this.manual, ...change };
            this.saveSoon();
            this.regenerate();
        },
        lengthTyped: function (e: Event) {
            const input = e.target as HTMLInputElement;
            this.manualChanged({ length: validLength(input.value) });
            input.value = String(this.manual.length);
        },
        copyOnly: function () {
            if (!this.password) return;
            this.$emit("copy-to-clipboard", { value: this.password });
            this.copied = true;
            setTimeout(() => (this.copied = false), 1500);
        },
        ok: async function () {
            this.saveSettings();
            if (this.standalone || this.forceCopy) {
                this.$emit("copy-to-clipboard", { value: this.password });
            }
            this.$emit("dialog-closed", { value: this.password });
        },
        // In das Feld eintragen, in das rechts geklickt wurde (mit "Auch kopieren" zusätzlich in die Zwischenablage)
        insert: function () {
            if (!this.password) return;
            this.saveSettings();
            if (this.forceCopy) this.$emit("copy-to-clipboard", { value: this.password });
            this.$emit("insert", { value: this.password });
        },
        cancel: function () {
            this.saveSettings();
            this.$emit("dialog-closed");
        },
        // Regel für die Website im aktiven Tab (Popup und Panel auf der Seite gehören zu diesem Tab)
        loadSiteRule: async function () {
            try {
                const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
                const url = tab?.url ? new URL(tab.url) : null;
                if (url && (url.protocol === "https:" || url.protocol === "http:")) {
                    const page = await chrome.scripting
                        .executeScript({ target: { tabId: tab.id }, func: readPageFieldRules })
                        .then(r => r?.[0]?.result)
                        .catch(() => null);
                    this.pageMaxLength = page?.maxLength ?? 0;
                    // Angabe der Website am Passwortfeld ist aktueller als die gesammelte Liste
                    const own = page?.text ? parsePasswordRules(page.text) : null;
                    const usable = !!own && (own.required.length > 0 || own.minLength > 0 || own.maxLength >= 6);
                    this.siteRule = usable ? { domain: url.hostname, text: page.text } : passwordRulesForHost(url.hostname);
                }
            } catch (e) {
                this.siteRule = null;
            }
        },
        sourcePicked: function (keepass: boolean) {
            if (keepass === this.isKeePass) return;
            const fromKeePass = this.lastKeePass && this.available(this.lastKeePass) ? this.lastKeePass : keepassProfile(this.keepassNames[0]);
            if (keepass) this.siteBefore = this.isSiteProfile;
            this.selectedProfile = keepass ? fromKeePass : this.siteBefore ? "site" : this.lastOwn;
            this.profilePicked(this.selectedProfile);
        },
        // Auswahl des Nutzers merken; das Profil der Website gilt nur hier
        profilePicked: function (profile: ProfileName) {
            if (profile !== "site") {
                this.chosen = profile;
                if (keepassProfileName(profile) === null) this.lastOwn = profile as OwnProfile;
                else this.lastKeePass = profile as KeePassProfile;
                this.saveSoon();
            }
            // Bis KeePass antwortet, steht nicht mehr das Passwort des vorigen Profils da
            if (this.isKeePass) this.password = "";
            this.regenerate();
        }
    }
};
</script>
<style>
.ferry-gen {
    display: flex;
    flex-direction: column;
    height: 100%;
    background: rgb(var(--v-theme-background)) !important;
}
.ferry-gen-head {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 8px 8px 0 16px;
}
.ferry-gen-title {
    font-size: 15px;
    font-weight: 600;
}
.ferry-gen-body {
    flex: 1;
    overflow-y: auto;
    padding: 12px 16px;
}
.ferry-gen-source {
    display: flex;
    gap: 4px;
    margin-bottom: 16px;
    padding: 4px;
    border-radius: 10px;
    background: var(--ferry-field);
}
.ferry-gen-source label {
    position: relative;
    flex: 1;
    padding: 6px 10px;
    border-radius: 7px;
    text-align: center;
    font-size: 13.5px;
    color: var(--ferry-muted);
    cursor: pointer;
}
.ferry-gen-source label.active {
    background: rgb(var(--v-theme-surface));
    color: rgb(var(--v-theme-primary));
    font-weight: 600;
    box-shadow: 0 1px 3px rgba(0, 0, 0, 0.2);
}
.ferry-gen-source label:focus-within:has(:focus-visible) {
    outline: 2px solid rgb(var(--v-theme-primary));
}
.ferry-gen-source input {
    position: absolute;
    opacity: 0;
    pointer-events: none;
}
.ferry-gen-pw {
    position: relative;
    display: flex;
    align-items: center;
    gap: 8px;
    margin-top: 16px;
    padding: 10px 6px 10px 14px;
    border: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
    border-radius: 8px;
    background: rgb(var(--v-theme-surface));
    overflow: hidden;
}
.ferry-gen-value {
    flex: 1;
    min-width: 0;
    font-family: "Cascadia Mono", Consolas, monospace;
    font-size: 15px;
    letter-spacing: 0.04em;
    overflow-wrap: anywhere;
}
.ferry-gen-tools {
    display: flex;
    flex: none;
}
.ferry-gen-site-ico {
    color: rgb(var(--v-theme-primary));
}
.ferry-gen-rules {
    margin-top: 8px;
}
.ferry-gen-chips {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
}
.ferry-gen-chip {
    padding: 2px 9px;
    border-radius: 999px;
    font-size: 12px;
    background: var(--ferry-field);
    color: var(--ferry-muted);
}
.ferry-gen-rules .ferry-gen-note {
    margin-top: 6px;
}
.ferry-gen-options {
    margin-top: 16px;
}
.ferry-gen-length {
    display: flex;
    align-items: center;
    gap: 12px;
    font-size: 14px;
}
.ferry-gen-length-number {
    width: 64px;
    padding: 5px 8px;
    border: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
    border-radius: 8px;
    background: rgb(var(--v-theme-surface));
    color: inherit;
    font: inherit;
}
.ferry-gen-options .v-selection-control {
    min-height: 30px;
}
.ferry-gen-exclude {
    margin-top: 10px;
}
.ferry-gen-options .ferry-gen-warn {
    margin-top: 0;
    opacity: 1;
    color: rgb(var(--v-theme-error));
}
.ferry-gen-note {
    font-size: 12.5px;
    opacity: 0.75;
    margin: 12px 0 4px;
}
.ferry-gen-options .ferry-gen-words-hint {
    margin-top: 0;
}
.ferry-gen-keepass-edit {
    margin-top: 8px;
}
.ferry-gen-keepass-edit .ferry-ico {
    margin-right: 6px;
}
.ferry-gen-actions {
    display: flex;
    justify-content: flex-end;
    gap: 8px;
    padding: 10px 16px;
    border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
}
.ferry-gen-actions .v-btn {
    min-width: 112px;
}
</style>
