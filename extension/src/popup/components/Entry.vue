<template>
    <div
        ref="card" class="ferry-entry" :class="{ open: expanded }" :data-index="dataIndex" tabindex="0"
        @focusin="focusin" @focusout="focusout" @keyup="onKeyup">
        <div
            class="ferry-entry-head" @click="onHeadClick" @mouseup="onHeadMouseup" @contextmenu.stop.prevent="showFullDetails">
            <span class="ferry-tile" :class="{ 'ferry-tile-light': tileLight }">
                <img v-if="iconSrc" :src="iconSrc" alt="" />
                <tabler-key v-else class="ferry-ico" />
            </span>
            <span class="ferry-entry-text">
                <span class="ferry-entry-line">
                    <span class="ferry-entry-title">{{ displayTitle }}</span>
                    <span v-if="entrySummary.hasNotes" class="ferry-entry-mark">
                        <tabler-note class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">{{ $i18n("ferry_extras_has_notes") }}</v-tooltip>
                    </span>
                    <span v-if="entrySummary.hasPasskey" class="ferry-entry-mark">
                        <tabler-fingerprint class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">{{ $i18n("ferry_extras_has_passkey") }}</v-tooltip>
                    </span>
                    <span v-if="entrySummary.hasOtp" class="ferry-entry-mark">
                        <tabler-shield-lock class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">{{ $i18n("ferry_extras_has_otp") }}</v-tooltip>
                    </span>
                    <span v-if="expiry" class="ferry-entry-mark" :class="expiry.kind === 'expired' ? 'ferry-entry-leak' : 'ferry-entry-expiring'">
                        <tabler-clock-x v-if="expiry.kind === 'expired'" class="ferry-ico" />
                        <tabler-clock-exclamation v-else class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">{{ expiryTitle }}</v-tooltip>
                    </span>
                    <span v-if="entrySummary.passwordLeaked" class="ferry-entry-mark ferry-entry-leak">
                        <tabler-alert-triangle class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">{{ $i18n("ferry_password_leaked") }}</v-tooltip>
                    </span>
                    <span v-if="entrySummary.attachmentCount" class="ferry-entry-mark">
                        <tabler-paperclip class="ferry-ico" />
                        <v-tooltip location="top" activator="parent">
                            {{ $i18n("ferry_extras_attachment_count", [String(entrySummary.attachmentCount)]) }}
                        </v-tooltip>
                    </span>
                </span>
                <span class="ferry-entry-sub">{{ subLine }}</span>
                <span v-if="entrySummary.relatedDomain" class="ferry-entry-related">
                    {{ $i18n("ferry_related_domain", [entrySummary.relatedDomain]) }}
                </span>
            </span>
            <button
                type="button" class="ferry-ib" :aria-label="expanded ? $i18n('ferry_hide_details') : $i18n('ferry_show_details')"
                @click.stop="toggleFullDetails">
                <tabler-chevron-up v-if="expanded" class="ferry-ico" />
                <tabler-chevron-down v-else class="ferry-ico" />
                <v-tooltip location="bottom" activator="parent">{{ expanded ? $i18n("ferry_hide_details") : $i18n("ferry_show_details") }}</v-tooltip>
            </button>
        </div>
        <div v-if="expanded && details" class="ferry-entry-details">
            <!-- Suchtreffer, der nicht zur Seite passt (#61): Adresse hinzufügen statt einfach auszufüllen -->
            <div v-if="addUrlOffer" class="ferry-note warn ferry-leak-note ferry-add-url">
                <tabler-alert-triangle class="ferry-ico" />
                <div class="ferry-note-text">
                    <p class="ferry-leak-title">{{ $i18n("ferry_add_url_title") }}</p>
                    <p class="ferry-add-url-row">
                        <span>{{ $i18n("ferry_add_url_this_page") }}</span><code>{{ addUrlOffer.page }}</code>
                    </p>
                    <p class="ferry-add-url-row">
                        <span>{{ $i18n("ferry_add_url_in_entry") }}</span><code>{{ addUrlOffer.entry }}</code>
                    </p>
                    <p class="ferry-leak-hint">{{ addUrlError || $i18n("ferry_add_url_hint") }}</p>
                    <button type="button" class="ferry-entry-action" :disabled="addingUrl" @click.stop="addUrlAndFill">
                        <tabler-link-plus class="ferry-ico" />
                        {{ $i18n("ferry_add_url_and_fill") }}
                    </button>
                </div>
            </div>
            <div class="ferry-entry-actions">
                <button v-if="hasWebsite" type="button" class="ferry-entry-action" @click.stop="loadInNewTab">
                    <tabler-external-link class="ferry-ico" />
                    {{ $i18n("ferry_action_website") }}
                    <v-tooltip location="top" activator="parent">
                        <div>{{ $i18n("ferry_open_website") }}</div>
                        <div style="overflow-wrap: anywhere">{{ entryAddress }}</div>
                    </v-tooltip>
                </button>
                <button v-if="changeUrl" type="button" class="ferry-entry-action" @click.stop="openChangePassword">
                    <tabler-key class="ferry-ico" />
                    {{ $i18n("ferry_change_password") }}
                    <v-tooltip location="top" activator="parent">{{ $i18n("ferry_change_password_on_site") }}</v-tooltip>
                </button>
                <button
                    type="button" class="ferry-entry-action" :class="{ 'ferry-ib-off': readOnly }" :aria-disabled="readOnly"
                    @click.stop="readOnly || editEntry()">
                    <tabler-pencil class="ferry-ico" />
                    {{ $i18n("ferry_action_edit") }}
                    <v-tooltip location="top" activator="parent">
                        {{ readOnly ? $i18n("ferry_edit_read_only") : $i18n("ferry_edit_entry") }}
                    </v-tooltip>
                </button>
            </div>
            <!-- Ergebnis der Passwortprüfung des Plugins bzw. von "HIBP Offline Check" in KeePass -->
            <div v-if="entrySummary.passwordLeaked" class="ferry-note danger ferry-leak-note">
                <tabler-alert-triangle class="ferry-ico" />
                <div class="ferry-note-text">
                    <p class="ferry-leak-title">{{ leakTitle }}</p>
                    <p class="ferry-leak-hint">{{ $i18n("ferry_password_leaked_hint") }}</p>
                </div>
            </div>
            <!-- Option "Ablaufdaten prüfen": KeePass "Gültig bis" bald erreicht bzw. überschritten -->
            <div v-if="expiry" class="ferry-note ferry-leak-note" :class="expiry.kind === 'expired' ? 'danger' : 'warn ferry-expiry-soon'">
                <tabler-clock-x v-if="expiry.kind === 'expired'" class="ferry-ico" />
                <tabler-clock-exclamation v-else class="ferry-ico" />
                <div class="ferry-note-text">
                    <p class="ferry-leak-title">{{ expiryTitle }}</p>
                    <p class="ferry-leak-hint">{{ expiryHint }}</p>
                </div>
            </div>
            <Field
                v-for="f of allFields" :key="f.uuid" :field="f" :kind="fillKind(f)" :source="referenceSource(f)"
                :uuid="entrySummary.uuid" :db-file-name="entrySummary.dbFileName" />
            <OtpRow :uuid="entrySummary.uuid" :db-file-name="entrySummary.dbFileName" />
            <EntryExtras
                :uuid="entrySummary.uuid" :db-file-name="entrySummary.dbFileName" :title="entrySummary.title"
                @edit-extra="editExtra" />
            <v-checkbox
                v-if="isMatchedEntry" :label="$i18n('preferred_matching_entry')"
                :model-value="entrySummary.isPreferredMatch" hide-details class="ferry-pref"
                @update:model-value="onPreferredEntryClick" />
        </div>
    </div>
</template>

<script lang="ts">
import Field from "./Field.vue";
import OtpRow from "./OtpRow.vue";
import EntryExtras from "./EntryExtras.vue";
import { requestExtraEdit } from "../extras";
import { AddonMessage } from "../../common/AddonMessage";
import { Port } from "../../common/port";
import useStore from "../../store";
import { FerryURL } from "../../common/FerryURL";
import { sameSite as sameSiteDomain } from "../../common/relatedDomains";
import { Action } from "../../common/Action";
import { supplementEntryState, supplementExistingEntry } from "../supplementEntryState";
import { reconcileURLs } from "../reconcileURLs";
import { SaveState } from "../../common/SaveState";
import { Entry } from "../../common/model/Entry";
import type { Database } from "../../common/model/Database";
import { databaseLabel } from "../../common/databaseLabel";
import { displayDomains, displayUrl } from "../../common/displayDomain";
import { EntrySummary } from "../../common/model/EntrySummary";
import { tooltipDelay } from "../../common/Timings";
import { mapState } from "pinia";
import { toRaw } from "vue";
import { $STR, $STRF } from "~/common/DollarPolyfills";
import { configManager } from "../../common/ConfigManager";
import { expiryState, expirySoonTitle, formatExpiryDate } from "../../common/expiry";
import { isWebUrl } from "../../common/webUrl";
import { iconNeedsLightTile } from "../../common/iconTile";

export default {
    components: { Field, OtpRow, EntryExtras },
    // offerAddUrl: Suchtreffer, der nicht zur Seite passt; aufgeklappt bietet er an, die Adresse hinzuzufügen (#61)
    props: ["entrySummary", "isFirstInAList", "entryIndex", "frameId", "dataIndex", "startExpanded", "noNavigate", "offerAddUrl"],
    emits: ["move-next-in-list", "move-prev-in-list", "move-out-of-list", "pref-entry-toggle", "editing"],
    setup() {
        const { updateSaveState } = useStore();
        return { updateSaveState };
    },
    data: (vm: any) => ({
        expanded: !!vm.startExpanded,
        tileLight: false,
        focussed: false,
        tooltipDelay: tooltipDelay,
        // Adresse zum Passwortändern auf der Website (Apples Liste oder /.well-known/change-password)
        changeUrl: null as string,
        changeUrlChecked: false,
        // Beim Aufklappen geholte Details eines Treffers ohne Passwort (#56)
        loadedDetails: null as Entry,
        // Adresse des aktiven Tabs (nur für "Adresse hinzufügen und ausfüllen", #61)
        pageUrl: null as string,
        addingUrl: false,
        addUrlError: ""
    }),
    computed: {
        // Vollständiger Eintrag: aus der Suche bzw. dem Store, sonst beim Aufklappen geholt
        details: function (): Entry {
            return ((this.entrySummary as EntrySummary).fullDetails as Entry) ?? this.loadedDetails;
        },
        // Seite und Eintrag zum Vergleich nebeneinander; null, wenn es nichts anzubieten gibt
        addUrlOffer: function (): { page: string; entry: string } {
            if (!this.offerAddUrl || this.readOnly || !this.pageUrl) return null;
            let page = "";
            try {
                page = new URL(this.pageUrl).host;
            } catch (e) {
                return null;
            }
            // Passt der Eintrag doch (Seite ohne Anmeldeformular hat keine Treffer-Liste): nichts anbieten
            const domain = (u: string) => FerryURL.fromString(u ?? "")?.domainOrIPAddress;
            const pageDomain = domain(this.pageUrl);
            if (((this.entrySummary as EntrySummary).uRLs ?? []).some(u => sameSiteDomain(domain(u), pageDomain))) return null;
            const hosts = ((this.entrySummary as EntrySummary).uRLs ?? [])
                .map(u => {
                    try {
                        return new URL(u).host;
                    } catch (e) {
                        return "";
                    }
                })
                .filter((h, i, all) => h && all.indexOf(h) === i);
            return { page: displayDomains(page), entry: displayDomains(hosts.slice(0, 2).join(", ")) || "–" };
        },
        hasWebsite: function (): boolean {
            return isWebUrl((this.entrySummary as EntrySummary).url);
        },
        ...mapState(useStore, ["saveState", "KeePassDatabases", "searchResults"]),
        // Mehrere Datenbanken offen: in welcher der Eintrag liegt
        databaseLabel: function (): string {
            const dbs = this.KeePassDatabases as Database[];
            if (!dbs || dbs.length < 2) return "";
            return databaseLabel(dbs.find(db => db.fileName === this.entrySummary?.dbFileName));
        },
        // Datenbank nur lesbar (z. B. nur lesend geteilt): Bearbeiten nicht möglich
        readOnly: function (): boolean {
            const dbs = this.KeePassDatabases as Database[];
            return !!dbs?.find(db => db.fileName === this.entrySummary?.dbFileName)?.readOnly;
        },
        // Benutzername und Gruppe, auf- und zugeklappt gleich; die Datenbank nur, wenn mehrere offen sind
        subLine: function (): string {
            const e = this.entrySummary as EntrySummary;
            const group = (this.details as Entry)?.parentGroup?.path ?? (e.path === "UNKNOWN PATH" ? "" : e.path);
            const username = e.usernameValue === "<no username>" ? "" : e.usernameValue;
            return [username, group, this.databaseLabel].filter(Boolean).join(" · ");
        },
        iconSrc: function () {
            const data = (this.entrySummary as EntrySummary)?.icon?.iconImageData;
            return data ? "data:image/png;base64," + data : null;
        },
        tabindex: function () {
            return "0"; //this.isFirstInAList ? "0" : "-1"; // new treeview component needs this to be 0 for everything
        },
        // Benutzername, Passwort und alte Formularfelder ohne eigenes Stringfeld; Felder unter "Erweitert" stehen unten
        // in der Liste "Im Eintrag" (EntryExtras)
        allFields: function () {
            const e = this.details as Entry;
            return e.fields.filter(f => !f.inString);
        },
        // Internationale Domains lesbar (Option, Issue #33)
        displayTitle: function (): string {
            return displayDomains(this.entrySummary.title);
        },
        // Adresse für den Tooltip am Knopf "Website": Domain ganz, Pfad gekürzt, Parameter nur angedeutet
        entryAddress: function (): string {
            return displayUrl(this.entrySummary.url);
        },
        entryPath: function () {
            if (!this.entryPathIsLong) {
                return this.fullEntryPath;
            }
            const e = this.details as Entry;
            return "... > " + e.parentGroup.path;
        },
        entryPathIsLong: function () {
            return this.fullEntryPath.length > 35;
        },
        fullEntryPath: function () {
            const e = this.details as Entry;
            return e.database.name + " > " + e.parentGroup.path;
        },
        leakTitle: function () {
            const n = (this.entrySummary as EntrySummary).passwordLeakCount;
            return n > 0
                ? $STRF("ferry_password_leaked_count", [n.toLocaleString()])
                : $STR("ferry_password_leaked");
        },
        // KeePass "Gültig bis" bald erreicht bzw. überschritten (abgelaufene liefert das Plugin bei "Ausblenden" nicht)
        expiry: function () {
            return expiryState((this.entrySummary as EntrySummary).expiryTime, configManager.current.ferryExpiryWarnDays ?? 7);
        },
        expiryTitle: function () {
            const s = this.expiry;
            if (!s) return "";
            return s.kind === "expired" ? $STRF("ferry_expiry_expired_on", [formatExpiryDate(s.date)]) : expirySoonTitle(s.daysLeft);
        },
        expiryHint: function () {
            const s = this.expiry;
            if (!s) return "";
            const hint = $STR("ferry_expiry_hint");
            return s.kind === "expired" ? hint : $STRF("ferry_expiry_soon_on", [formatExpiryDate(s.date)]) + ". " + hint;
        },
        isMatchedEntry: function () {
            const e = this.entrySummary as EntrySummary;
            return typeof e.isPreferredMatch === "boolean";
        }
    },
    watch: {
        // Nach dem Speichern eines Eintrags lädt die Erweiterung die Datenbanken neu: selbst geholte Details auch
        // Aufgeklappt: neu holen und erst dann austauschen (kein Flackern); zugeklappt: beim nächsten Aufklappen holen
        KeePassDatabases: async function () {
            if (!this.loadedDetails) return;
            if (!this.expanded) {
                this.loadedDetails = null;
                return;
            }
            const raw = await chrome.runtime
                .sendMessage({ keepassferry: "findEntryForEdit", uuid: this.entrySummary.uuid, dbFileName: this.entrySummary.dbFileName })
                .catch(() => null);
            if (raw) this.loadedDetails = new Entry(raw);
        },
        iconSrc: {
            immediate: true,
            handler: async function (src: string) {
                this.tileLight = await iconNeedsLightTile(src);
            }
        }
    },
    mounted() {
        this.lookupChangeUrl(true);
        if (this.expanded) this.lookupChangeUrl();
        // Startet aufgeklappt (erster Treffer der Seite), Details aber noch nicht da (Treffer ohne Passwort, #56): holen
        if (this.expanded && !this.details) this.requestDetails();
    },
    methods: {
        // Titel des Eintrags, aus dem Benutzername bzw. Passwort per Feldreferenz stammen (#62)
        referenceSource(f): string {
            const e = this.details as Entry;
            if (f.type === "password") return e.passwordFrom ?? null;
            return f === Entry.getUsernameField(e) ? e.userNameFrom ?? null : null;
        },
        async addUrlAndFill() {
            this.addingUrl = true;
            this.addUrlError = "";
            const result = await chrome.runtime
                .sendMessage({ keepassferry: "addUrlAndFill", uuid: this.entrySummary.uuid, dbFileName: this.entrySummary.dbFileName })
                .catch(() => null);
            this.addingUrl = false;
            if (result?.status === "ok") {
                window.close();
                return;
            }
            this.addUrlError = this.$i18n(result?.status === "pluginTooOld" ? "ferry_add_url_plugin_old" : "ferry_add_url_failed");
        },
        // Benutzername- und Passwortzeile können in die Seite eingetragen werden, andere Felder nicht
        fillKind(f) {
            const e = this.details as Entry;
            if (f.type === "password") return "password";
            return f === Entry.getUsernameField(e) ? "username" : null;
        },
        toggleFullDetails() {
            if (!this.expanded) {
                this.showFullDetails();
            } else {
                this.hideFullDetails();
            }
        },
        showFullDetails() {
            this.lookupChangeUrl();
            if (this.offerAddUrl && !this.pageUrl) {
                chrome.tabs.query({ active: true, currentWindow: true }).then(
                    tabs => {
                        const url = tabs?.[0]?.url ?? "";
                        if (/^https?:/.test(url)) this.pageUrl = url;
                    },
                    () => undefined
                );
            }
            if (!this.expanded && !this.details) this.requestDetails();
            this.expanded = true;
        },
        requestDetails() {
            // Genau dieser Suchtreffer, nicht nur dieselbe UUID: ein Seiten-Treffer, der auch in der Suche steht (dort
            // ausgeblendet), holt seine Details selbst
            const self = toRaw(this.entrySummary);
            if ((this.searchResults ?? []).some(s => toRaw(s) === self)) {
                // Suchtreffer: Details kommen über den Store (bleiben nach Änderungen an der Datenbank erhalten)
                Port.postMessage({
                    findMatches: {
                        uuid: this.entrySummary.uuid,
                        DBfilename: this.entrySummary.dbFileName
                    }
                } as AddonMessage);
            } else {
                // Treffer der Seite (ohne Passwort, #56): Details erst jetzt aus KeePass holen
                this.loadDetails();
            }
        },
        async loadDetails(): Promise<Entry> {
            if (this.details) return this.details;
            const raw = await chrome.runtime
                .sendMessage({ keepassferry: "findEntryForEdit", uuid: this.entrySummary.uuid, dbFileName: this.entrySummary.dbFileName })
                .catch(() => null);
            if (raw) this.loadedDetails = new Entry(raw);
            return this.details;
        },
        hideFullDetails() {
            this.expanded = false;
        },
        // Erst Apples Liste (ohne Netz), beim Aufklappen auch /.well-known/change-password bei der Website selbst
        async lookupChangeUrl(quick = false) {
            if (this.changeUrl || (!quick && this.changeUrlChecked)) return;
            const url = (this.entrySummary as EntrySummary).url;
            if (!isWebUrl(url)) return;
            try {
                const found = await chrome.runtime.sendMessage({ keepassferry: "changePasswordUrl", url, quick });
                if (found) this.changeUrl = found;
            } catch (e) {
                // ohne Knopf
            }
            if (!quick) this.changeUrlChecked = true;
        },
        async openChangePassword() {
            if (!this.changeUrl && !this.changeUrlChecked) await this.lookupChangeUrl();
            // Ohne bekannte Adresse: die Website des Eintrags
            const target = this.changeUrl || (this.entrySummary as EntrySummary).url;
            if (!isWebUrl(target)) return;
            chrome.tabs.create({ url: target });
            window.close();
        },
        async editEntry() {
            const ss = this.saveState as SaveState;
            const entry = (await this.loadDetails()) as Entry;
            if (!entry) return;
            const updatedSaveState = Object.assign({}, ss);
            // Gerade abgeschickte Anmeldedaten nur übernehmen, wenn sie von derselben Website stammen (Passwort
            // geändert); sonst ist es reines Bearbeiten: Adressen und Felder bleiben, keine Warnung
            const submittedDomain = FerryURL.fromString(ss.submittedData?.url ?? "")?.domainOrIPAddress;
            const sameSite =
                !!submittedDomain && entry.URLs.some(u => FerryURL.fromString(u)?.domainOrIPAddress === submittedDomain);
            if (sameSite) {
                const { urls, showWarning } = await reconcileURLs(entry.URLs, ss.submittedData.url);
                updatedSaveState.newEntry = supplementExistingEntry(entry, ss, urls);
                updatedSaveState.showURLMismatchWarning = showWarning;
            } else {
                updatedSaveState.newEntry = supplementEntryState(entry, { ...ss, submittedData: null }, entry.URLs);
                updatedSaveState.showURLMismatchWarning = false;
            }
            updatedSaveState.titleResetValue = entry.title;
            // Bearbeiten im normalen Popup: kein begonnener neuer Eintrag aus 2FA/Kontextmenü mehr (#54)
            updatedSaveState.pendingCreate = null;
            updatedSaveState.additionDraft = null;
            updatedSaveState.lastActiveAt = new Date();
            //TODO: Confirm that we don't have to roundtrip JSON here too
//            this.updateSaveState(JSON.parse(JSON.stringify(updatedSaveState)));
            this.updateSaveState(updatedSaveState);
            this.$emit("editing");
        },
        // Stift in der Vorschau: Bearbeiten-Fenster öffnen, dort gleich diesen Zusatz zum Bearbeiten
        editExtra: async function (key: string) {
            if (this.readOnly) return;
            requestExtraEdit(this.entrySummary.uuid, key);
            await this.editEntry();
        },
        focusin: function (e) {
            if (!(this.$refs.card as HTMLElement).contains(e.relatedTarget)) {
                this.focussed = true;
            }
        },
        focusout: function (e) {
            if (!(this.$refs.card as HTMLElement).contains(e.relatedTarget)) {
                this.focussed = false;
            }
        },
        focusRow: function () {
            (this.$refs.card as HTMLElement)?.focus();
        },
        async primaryClickAction() {
            // Ein Eintrag der aktuellen Seite mit Formular wird ausgefüllt; sonst nur auf- und zuklappen, nie die Seite wechseln
            if (!this.noNavigate && this.entryIndex !== undefined) {
                this.manualFill();
            } else {
                this.toggleFullDetails();
            }
        },
        loadInNewTab() {
            if (!this.hasWebsite) return;
            chrome.tabs.create({ url: this.entrySummary.url });
            window.close();
        },
        manualFill() {
            Port.postMessage({
                action: Action.ManualFill,
                selectedEntryIndex: this.entryIndex,
                frameId: this.frameId
            });
            window.close();
        },
        // Tastatur in der Eintragsliste: ↓/↑ nächster/vorheriger Eintrag, →/Kontextmenü-Taste aufklappen, ← zuklappen,
        // Esc zurück ins Suchfeld, Enter ausfüllen bzw. Website öffnen, Strg+Enter in neuem Tab.
        // Ein Handler je Ereignis (vorher je Taste ein @keyup.…, das vue-tsc als doppelte Eigenschaft meldete)
        onKeyup(e: KeyboardEvent) {
            const byKey: Record<string, () => void> = {
                ContextMenu: this.showFullDetails,
                ArrowDown: this.nextInList,
                ArrowUp: this.prevInList,
                ArrowRight: this.showFullDetails,
                ArrowLeft: this.hideFullDetails,
                Escape: this.exitList
            };
            const action = byKey[e.key] ?? (e.key === "Enter" && e.target === e.currentTarget
                ? (e.ctrlKey ? this.loadInNewTab : this.primaryClickAction)
                : null);
            if (!action) return;
            e.stopPropagation();
            e.preventDefault();
            action();
        },
        // Klick auf den Kopf: links ausfüllen/öffnen, Strg+links in neuem Tab
        onHeadClick(e: MouseEvent) {
            if (e.button !== 0) return;
            if (e.ctrlKey) this.loadInNewTab();
            else if (!e.altKey && !e.shiftKey && !e.metaKey) this.primaryClickAction();
        },
        // Mittlere Maustaste: in neuem Tab, Strg+mittlere wie Linksklick
        onHeadMouseup(e: MouseEvent) {
            if (e.button !== 1) return;
            if (e.ctrlKey) this.primaryClickAction();
            else if (!e.altKey && !e.shiftKey && !e.metaKey) this.loadInNewTab();
        },
        nextInList() {
            this.$emit("move-next-in-list");
        },
        prevInList() {
            this.$emit("move-prev-in-list");
        },
        exitList() {
            this.$emit("move-out-of-list");
        },
        onPreferredEntryClick() {
            // json may be unncessary
            this.$emit("pref-entry-toggle", { uuid: JSON.parse(JSON.stringify(this.entrySummary.uuid)) });
        }
    }
};
</script>

<style>
.ferry-ib-off { opacity: 0.4; cursor: not-allowed; }
.ferry-entry {
    border-bottom: 1px solid var(--ferry-line);
    outline: none;
}
.ferry-entry:focus-visible {
    box-shadow: inset 0 0 0 2px rgb(var(--v-theme-primary));
}
.ferry-entry.open {
    background: var(--ferry-tint);
}
.ferry-entry-head {
    display: flex;
    align-items: center;
    gap: 10px;
    min-height: 54px;
    padding: 8px 8px 8px 12px;
    cursor: pointer;
}
.ferry-entry:not(.open) .ferry-entry-head:hover {
    background: var(--ferry-hover);
}
.ferry-entry.open .ferry-tile {
    background: rgb(var(--v-theme-surface));
}
.ferry-entry-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 2px 12px;
    padding: 0 8px 8px 44px;
    margin-bottom: 4px;
    border-bottom: 1px solid var(--ferry-line);
}
.ferry-entry-action {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    padding: 2px 0;
    border: 0;
    background: none;
    color: var(--ferry-muted);
    font: inherit;
    font-size: 12px;
    white-space: nowrap;
    cursor: pointer;
}
.ferry-entry-action:hover {
    color: rgb(var(--v-theme-on-surface));
}
/* Symbolspalte wie .ferry-row-icon (22 px), damit der erste Text bündig über den Feldwerten steht */
.ferry-entry-action:first-child .ferry-ico {
    margin-right: 4px;
}
.ferry-entry-text {
    display: flex;
    flex-direction: column;
    min-width: 0;
    flex: 1;
}
.ferry-entry-title {
    min-width: 0;
    font-size: 13.5px;
    font-weight: 600;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-entry-line {
    display: flex;
    align-items: center;
    gap: 4px;
    min-width: 0;
}
.ferry-entry-mark {
    display: inline-flex;
    flex: none;
    color: var(--ferry-muted);
}
.ferry-entry-mark .ferry-ico {
    width: 14px;
    height: 14px;
}
.ferry-entry-sub {
    font-size: 12px;
    color: var(--ferry-muted);
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
/* Treffer über eine zugehörige Domain (z. B. outlook.com auf login.live.com) */
.ferry-entry-related {
    font-size: 11.5px;
    font-style: italic;
    color: var(--ferry-muted);
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}
.ferry-entry-details {
    padding: 0 8px 8px 12px;
}
.ferry-entry-mark.ferry-entry-leak {
    color: rgb(var(--v-theme-error));
}
.ferry-entry-mark.ferry-entry-expiring,
.ferry-expiry-soon .ferry-leak-title {
    color: rgb(var(--v-theme-warning));
}
/* Symbol und Text auf einer Linie mit den Feldzeilen (Innenabstand 12 px + Außenabstand 32 px = 44 px) */
.ferry-leak-note {
    align-items: flex-start;
    margin: 0 0 8px 32px;
}
.ferry-leak-note > .ferry-ico {
    margin-top: 1px;
}
.ferry-leak-note p {
    margin: 0;
}
.ferry-leak-title {
    font-weight: 600;
    color: rgb(var(--v-theme-error));
}
.ferry-add-url-row {
    display: flex;
    gap: 6px;
    font-size: 12px;
    margin: 0 !important;
}
.ferry-add-url-row span {
    color: var(--ferry-muted);
    min-width: 72px;
}
.ferry-add-url-row code {
    font-size: 12px;
    word-break: break-all;
}
.ferry-add-url .ferry-entry-action {
    margin-top: 2px;
}
.ferry-leak-hint {
    font-size: 12px;
    color: var(--ferry-muted);
    margin: 2px 0 8px !important;
}
.ferry-leak-btn .ferry-ico {
    width: 15px;
    height: 15px;
    margin-right: 4px;
    color: inherit;
}
.ferry-pref {
    margin: 2px 0 0 38px;
}
.ferry-pref .v-label {
    font-size: 12.5px;
}
</style>
