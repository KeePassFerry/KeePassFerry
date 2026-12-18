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
                <v-select
                    v-model="selectedProfile" :items="items" :label="$i18n('password_profile')"
                    variant="outlined" density="comfortable" color="primary"
                    :hint="isKeePassProfile ? $i18n('password_profile_hint') : ''" :persistent-hint="isKeePassProfile"
                    :hide-details="!isKeePassProfile"
                    @update:model-value="profilePicked">
                    <template v-if="isSiteProfile" #prepend-inner>
                        <tabler-world-check class="ferry-ico ferry-gen-site-ico" />
                    </template>
                </v-select>
                <p v-if="siteRuleChecked && !items.length" class="ferry-gen-note">{{ $i18n("ferry_status_not_running") }}</p>
                <!-- Regeln der Website (Passwortfeld oder Apples Password Manager Resources) -->
                <div v-if="localRule" class="ferry-gen-rules">
                    <div class="ferry-gen-chips">
                        <span v-for="c of ruleChips" :key="c" class="ferry-gen-chip">{{ c }}</span>
                    </div>
                    <p class="ferry-gen-note">{{ $i18n("ferry_generator_site_rules_hint") }}</p>
                </div>
                <div class="ferry-gen-pw" :class="{ hidden: !revealed }">
                    <v-progress-linear v-if="loading" indeterminate color="primary" absolute location="top" />
                    <span class="ferry-gen-value">{{ renderedPassword || "—" }}</span>
                    <div class="ferry-gen-tools">
                        <v-btn variant="text" icon size="small" :disabled="!selectedProfile || loading" @click="regenerate">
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
                            <v-tooltip location="top" activator="parent">{{ $i18n("copy_value_to_clipboard") }}</v-tooltip>
                            <tabler-check v-if="copied" class="ferry-ico"/>
                            <tabler-copy v-else class="ferry-ico"/>
                        </v-btn>
                    </div>
                </div>
                <div v-if="isNewEntry && !newEntry.charSet" class="ferry-gen-note">{{ $i18n("ferry_generator_pattern_hint") }}</div>
                <div v-else-if="isNewEntry" class="ferry-gen-options">
                    <p v-if="newEntryProblem" class="ferry-gen-note ferry-gen-warn">{{ newEntryProblem }}</p>
                    <div class="ferry-gen-length">
                        <span id="ferry-gen-length-label">{{ $i18n("ferry_generator_length") }}</span>
                        <v-slider
                            :model-value="newEntry.length" :min="lengthMin" :max="lengthMax" :step="1" color="primary"
                            hide-details aria-labelledby="ferry-gen-length-label"
                            @update:model-value="v => newEntryChanged({ length: v })" />
                        <input
                            class="ferry-gen-length-number" type="number" :min="lengthMin" :max="lengthMax" :value="newEntry.length"
                            aria-labelledby="ferry-gen-length-label" @change="lengthTyped">
                    </div>
                    <div class="ferry-gen-sets">
                        <v-checkbox
                            v-for="c of charSets" :key="c.key" :model-value="newEntry.sets.includes(c.key)" :label="c.label"
                            density="compact" color="primary" hide-details @update:model-value="v => setToggled(c.key, !!v)" />
                    </div>
                    <v-text-field
                        :model-value="newEntry.include" :label="$i18n('ferry_generator_include')" variant="outlined"
                        density="compact" color="primary" hide-details maxlength="100" autocomplete="off" spellcheck="false"
                        @update:model-value="v => newEntryChanged({ include: v ?? '' })" />
                    <details class="ferry-gen-more" :open="moreOpen">
                        <summary>{{ $i18n("ferry_generator_more_options") }}</summary>
                        <v-checkbox
                            :model-value="newEntry.noRepeat" :label="$i18n('ferry_generator_no_repeat')" density="compact"
                            color="primary" hide-details @update:model-value="v => newEntryChanged({ noRepeat: !!v })" />
                        <v-checkbox
                            :model-value="newEntry.noLookAlikes" :label="$i18n('ferry_generator_no_look_alikes')" density="compact"
                            color="primary" hide-details @update:model-value="v => newEntryChanged({ noLookAlikes: !!v })" />
                        <v-text-field
                            :model-value="newEntry.exclude" :label="$i18n('ferry_generator_exclude')" variant="outlined"
                            density="compact" color="primary" hide-details maxlength="100" autocomplete="off" spellcheck="false"
                            @update:model-value="v => newEntryChanged({ exclude: v ?? '' })" />
                    </details>
                    <p class="ferry-gen-note">{{ $i18n("ferry_generator_shared_hint") }}</p>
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
import { Port } from "../../common/port";
import { Action } from "../../common/Action";
import { SaveState } from "../../common/SaveState";
import useStore from "../../store";
import { mapState } from "pinia";
import { generatePassword, parsePasswordRules, passwordRulesForHost, readPageFieldRules, summarizeRules } from "../../common/passwordRules";
import { ALL_SETS, PROFILE_MAX_LENGTH, PROFILE_MIN_LENGTH, profilePassword, profilePoolSize, validLength } from "../../common/newEntryProfile";
import type { CharSetName, NewEntryProfile } from "../../common/newEntryProfile";
import { $STRF } from "../../common/DollarPolyfills";

// Vom Nutzer gewähltes Profil; fehlt es, gilt das Standardprofil
const CHOSEN_PROFILE_KEY = "ferryPasswordProfileChosen";
// Änderungen am gemeinsamen Profil erst speichern, wenn kurz nichts mehr geändert wird
const SAVE_DELAY_MS = 400;
let saveTimer: number = null;

export default {
    props: ["field", "standalone", "topmost", "canInsert"],
    emits: ["copy-to-clipboard", "dialog-closed", "insert"],
    setup() {
        const { updateGeneratedPassword } = useStore();
        return { updateGeneratedPassword };
    },
    data: () => ({
        // Gruppe in KeePass, in der das erzeugte Passwort gesichert wird (null: keine Sicherung bzw. unbekannt)
        selectedProfile: "",
        forceCopy: false,
        revealed: true,
        loading: false,
        copied: false,
        cachedGeneratedPassword: "",
        // Passwortregel der aktuellen Website (Domain und Regeltext) oder null
        siteRule: null as { domain: string; text: string } | null,
        siteRuleChecked: false,
        // Höchstlänge am Passwortfeld der Seite (0: keine Angabe)
        pageMaxLength: 0,
        // Profil für neue Einträge aus KeePass; null: nicht verbunden oder Plugin ohne diese Funktion
        newEntry: null as NewEntryProfile | null,
        moreOpen: false,
        lengthMin: PROFILE_MIN_LENGTH,
        lengthMax: PROFILE_MAX_LENGTH
    }),
    computed: {
        ...mapState(useStore, ["PasswordProfiles", "saveState", "generatedPassword", "databaseIsOpen"]),
        siteProfileName: function () {
            return this.siteRule ? $STRF("ferry_generator_site_profile", [this.siteRule.domain]) : "";
        },
        isSiteProfile: function () {
            return !!this.siteRule && this.selectedProfile === this.siteProfileName;
        },
        newEntryProfileName: function (): string {
            return this.$i18n("ferry_generator_new_entry_profile");
        },
        isNewEntry: function (): boolean {
            return !!this.newEntry && this.selectedProfile === this.newEntryProfileName;
        },
        isKeePassProfile: function (): boolean {
            return !!this.selectedProfile && !this.localRule && !this.isNewEntry;
        },
        charSets: function (): { key: CharSetName; label: string }[] {
            return ALL_SETS.map(key => ({ key, label: this.$i18n("ferry_generator_set_" + key) }));
        },
        // Warum die Auswahl kein oder kein brauchbares Passwort ergibt
        newEntryProblem: function (): string {
            const available = profilePoolSize(this.newEntry);
            if (!available) return this.$i18n("ferry_generator_no_chars");
            if (this.newEntry.noRepeat && available < this.newEntry.length) return $STRF("ferry_generator_too_few", [String(available)]);
            if (this.pageMaxLength && this.newEntry.length > this.pageMaxLength) return $STRF("ferry_generator_too_long", [String(this.pageMaxLength)]);
            return "";
        },
        // Regeln des gewählten Profils, wenn die Erweiterung das Passwort selbst erzeugt; sonst null (Profil aus KeePass)
        localRule: function (): string {
            return this.isSiteProfile ? this.siteRule.text : null;
        },
        items: function () {
            const profiles = [...(this.newEntry ? [this.newEntryProfileName] : []), ...this.PasswordProfiles.map(p => p.name)];
            return this.siteRule ? [this.siteProfileName, ...profiles] : profiles;
        },
        ruleChips: function () {
            if (!this.localRule) return [];
            const s = summarizeRules(parsePasswordRules(this.localRule));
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
            if (s.specialChars && this.isSiteProfile) chips.push($STRF("ferry_generator_rule_special_only", [s.specialChars]));
            return chips;
        },
        disabled: function () {
            return !this.cachedGeneratedPassword;
        },
        forceCopyHint: function () {
            return this.forceCopy ? this.$i18n("generatePassword_done_2") : "";
        },
        renderedPassword: function () {
            return this.revealed
                ? this.cachedGeneratedPassword
                : "*".repeat(this.cachedGeneratedPassword.length);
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
    watch: {
        // Profile kommen evtl. erst nach dem Öffnen an
        PasswordProfiles: function () {
            this.selectDefaultProfile();
        }
    },
    mounted: async function () {
        await Promise.all([this.loadSiteRule(), this.loadNewEntryProfile()]);
        this.selectDefaultProfile();
    },
    beforeUnmount: function () {
        this.saveNewEntryProfile();
    },
    methods: {
        loadNewEntryProfile: async function () {
            const profile = (await chrome.runtime.sendMessage({ keepassferry: "getNewEntryProfile" }).catch(() => null)) as NewEntryProfile;
            if (!profile?.sets) return;
            this.lengthMax = Math.max(PROFILE_MAX_LENGTH, profile.length);
            this.lengthMin = Math.min(PROFILE_MIN_LENGTH, profile.length);
            this.moreOpen = profile.noRepeat || profile.noLookAlikes || !!profile.exclude;
            this.newEntry = profile;
        },
        // Ausstehende Änderung an KeePass geben; eine leere Auswahl bleibt ungespeichert
        saveNewEntryProfile: function () {
            if (saveTimer === null) return;
            window.clearTimeout(saveTimer);
            saveTimer = null;
            if (!profilePoolSize(this.newEntry)) return;
            chrome.runtime.sendMessage({ keepassferry: "setNewEntryProfile", profile: JSON.parse(JSON.stringify(this.newEntry)) }).catch(() => undefined);
        },
        // Regeln der Website, sonst das vom Nutzer gewählte Profil, sonst das Standardprofil; gleich ein Passwort erzeugen
        selectDefaultProfile: function () {
            if (this.selectedProfile || !this.siteRuleChecked) return;
            // Website mit bekannten Passwortregeln: passendes Profil vorauswählen
            if (this.siteRule) {
                this.selectedProfile = this.siteProfileName;
                this.profileChanged(this.selectedProfile);
                return;
            }
            let chosen = "";
            try {
                chosen = localStorage.getItem(CHOSEN_PROFILE_KEY) ?? "";
            } catch (e) {
                chosen = "";
            }
            // Gewähltes Profil aus KeePass: die Liste kommt evtl. erst noch
            if (chosen && chosen !== this.newEntryProfileName && !this.PasswordProfiles.length && this.databaseIsOpen) return;
            // Ohne Wahl das Profil für neue Einträge, sonst das erste aus KeePass
            if (!this.items.length) return;
            this.selectedProfile = this.items.includes(chosen) ? chosen : this.items[0];
            this.profileChanged(this.selectedProfile);
        },
        regenerate: function () {
            if (this.selectedProfile) this.profileChanged(this.selectedProfile);
        },
        setToggled: function (key: CharSetName, on: boolean) {
            this.newEntryChanged({ sets: ALL_SETS.filter(k => (k === key ? on : this.newEntry.sets.includes(k))) });
        },
        newEntryChanged: function (change: Partial<NewEntryProfile>) {
            this.newEntry = { ...this.newEntry, ...change };
            if (saveTimer !== null) window.clearTimeout(saveTimer);
            saveTimer = window.setTimeout(() => this.saveNewEntryProfile(), SAVE_DELAY_MS);
            this.regenerate();
        },
        lengthTyped: function (e: Event) {
            const input = e.target as HTMLInputElement;
            this.newEntryChanged({ length: validLength(input.value, this.lengthMax) });
            input.value = String(this.newEntry.length);
        },
        copyOnly: function () {
            if (!this.cachedGeneratedPassword) return;
            this.$emit("copy-to-clipboard", { value: this.cachedGeneratedPassword });
            this.copied = true;
            setTimeout(() => (this.copied = false), 1500);
        },
        ok: async function () {
            this.saveNewEntryProfile();
            if (this.standalone || this.forceCopy) {
                this.$emit("copy-to-clipboard", { value: this.cachedGeneratedPassword });
            }
            this.$emit("dialog-closed", { value: this.cachedGeneratedPassword });
        },
        // In das Feld eintragen, in das rechts geklickt wurde (mit "Auch kopieren" zusätzlich in die Zwischenablage)
        insert: function () {
            if (!this.cachedGeneratedPassword) return;
            this.saveNewEntryProfile();
            if (this.forceCopy) this.$emit("copy-to-clipboard", { value: this.cachedGeneratedPassword });
            this.$emit("insert", { value: this.cachedGeneratedPassword });
        },
        cancel: function () {
            this.saveNewEntryProfile();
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
            this.siteRuleChecked = true;
        },
        // Auswahl des Nutzers merken; das Profil der Website gilt nur hier
        profilePicked: function (item: string) {
            if (!this.isSiteProfile) {
                try {
                    if (item === this.newEntryProfileName) localStorage.removeItem(CHOSEN_PROFILE_KEY);
                    else localStorage.setItem(CHOSEN_PROFILE_KEY, item);
                } catch (e) {
                    // ohne Merken
                }
            }
            this.profileChanged(item);
        },
        profileChanged: function (item: string) {
            if (this.isNewEntry && !this.newEntry.charSet) {
                this.loading = true;
                chrome.runtime.sendMessage({ keepassferry: "generateNewEntryPassword" })
                    .catch(() => "")
                    .then((password: string) => {
                        if (this.selectedProfile === item) this.cachedGeneratedPassword = password ?? "";
                        this.loading = false;
                    });
                return;
            }
            if (this.localRule || this.isNewEntry) {
                try {
                    this.cachedGeneratedPassword = this.isNewEntry
                        ? profilePassword(this.newEntry)
                        : generatePassword(parsePasswordRules(this.localRule));
                } catch (e) {
                    this.cachedGeneratedPassword = "";
                }
                this.loading = false;
                return;
            }
            this.loading = true;
            const unwatch = this.$watch(
                "generatedPassword",
                newValue => {
                    unwatch();
                    this.cachedGeneratedPassword = newValue ?? "";
                    this.loading = false;
                }
            );
            Port.postMessage({
                action: Action.GeneratePassword,
                passwordProfile: item,
                url: (this.saveState as SaveState)?.newEntry?.URLs?.[0]
            });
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
.ferry-gen-sets {
    display: grid;
    grid-auto-flow: column;
    grid-template-rows: repeat(5, auto);
    grid-template-columns: 1fr 1fr;
    margin-bottom: 8px;
}
.ferry-gen-options .v-selection-control {
    min-height: 30px;
}
.ferry-gen-more {
    margin-top: 4px;
    font-size: 14px;
}
.ferry-gen-more summary {
    padding: 6px 0;
    cursor: pointer;
    color: rgb(var(--v-theme-primary));
}
.ferry-gen-more .v-text-field {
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
