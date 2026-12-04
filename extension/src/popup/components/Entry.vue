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
                <!-- Benutzername kürzt sich zuerst, die Gruppe (mit Ordner) bleibt lesbar; alles im Tooltip -->
                <span v-if="subLine" class="ferry-entry-sub" :title="subLine">
                    <span v-if="subUser" class="ferry-entry-user">{{ subUser }}</span>
                    <span v-if="groupName" class="ferry-entry-group">
                        <tabler-folder class="ferry-ico" />
                        <span class="ferry-entry-group-name">{{ groupName }}</span>
                    </span>
                    <span v-if="databaseLabel" class="ferry-entry-group">
                        <tabler-database class="ferry-ico" />
                        <span class="ferry-entry-group-name">{{ databaseLabel }}</span>
                    </span>
                </span>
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
            <hr class="ferry-sep" />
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
            <!-- Trennlinien überall gleich: eingerückt bis zu den Feldsymbolen, unter jedem Abschnitt -->
            <hr class="ferry-sep" />
            <!-- Suchtreffer, der nicht zur Seite passt (#61), nur auf Seiten mit Anmeldefeldern: eine Zeile; der
                 Adressvergleich mit der Phishing-Warnung erst beim Klick, als Bestätigung vor dem Hinzufügen -->
            <div v-if="addUrlOffer && !addUrlConfirm" class="ferry-row ferry-add-url-line">
                <span class="ferry-row-icon"><tabler-alert-triangle class="ferry-ico" /></span>
                <span class="ferry-row-value">{{ $i18n("ferry_add_url_title") }}</span>
                <!-- Nur Symbol wie bei den Feldzeilen, in der Spalte der Kopieren-Knöpfe -->
                <button type="button" class="ferry-ib" :aria-label="$i18n('ferry_add_url_ask')" @click.stop="addUrlConfirm = true">
                    <tabler-link-plus class="ferry-ico" />
                    <v-tooltip location="top" activator="parent">{{ $i18n("ferry_add_url_ask") }}</v-tooltip>
                </button>
            </div>
            <div v-if="addUrlOffer && addUrlConfirm" class="ferry-note warn ferry-leak-note ferry-add-url">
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
                    <div class="ferry-add-url-buttons">
                        <button type="button" class="ferry-entry-action" :disabled="addingUrl" @click.stop="addUrlAndFill">
                            <tabler-link-plus class="ferry-ico" />
                            {{ $i18n("ferry_add_url_and_fill") }}
                        </button>
                        <button type="button" class="ferry-entry-action" :disabled="addingUrl" @click.stop="addUrlConfirm = false; addUrlError = ''">
                            <tabler-x class="ferry-ico" />
                            {{ $i18n("cancel") }}
                        </button>
                    </div>
                </div>
            </div>
            <!-- Ergebnis der Passwortprüfung des Plugins bzw. von "HIBP Offline Check" in KeePass -->
            <!-- Eine Zeile: Befund (rot) bzw. ausgenommen (grau), rechts der Schalter "prüfen". Ausschalten = bewusst so
                 gelassen (Testkonto, Gast-WLAN …), wie "Excluded" in HIBP Offline Check -->
            <div
                v-if="entrySummary.passwordLeaked || leakExcluded" class="ferry-row ferry-leak-row"
                :class="{ danger: !leakExcluded }">
                <span class="ferry-row-icon">
                    <tabler-alert-triangle v-if="!leakExcluded" class="ferry-ico" />
                    <tabler-shield-off v-else class="ferry-ico" />
                </span>
                <span class="ferry-row-value ferry-leak-row-text">
                    {{ leakExcluded ? $i18n("ferry_leak_excluded") : leakTitle }}
                    <v-tooltip v-if="!leakExcluded" location="top" activator="parent">{{ $i18n("ferry_password_leaked_hint") }}</v-tooltip>
                </span>
                <!-- In der Spalte der Kopieren-Knöpfe -->
                <span class="ferry-switch-cell">
                    <button
                        type="button" role="switch" class="ferry-switch" :class="{ on: !leakExcluded }" :aria-checked="!leakExcluded"
                        :aria-label="leakExcluded ? $i18n('ferry_leak_include') : $i18n('ferry_leak_exclude')" :disabled="leakBusy"
                        @click.stop="setLeakExcluded(!leakExcluded)">
                        <span class="ferry-switch-knob" />
                        <v-tooltip location="top" activator="parent">{{ leakExcluded ? $i18n("ferry_leak_include") : $i18n("ferry_leak_exclude") }}</v-tooltip>
                    </button>
                </span>
            </div>
            <!-- Option "Ablaufdaten prüfen": KeePass "Gültig bis" überschritten (rot) bzw. bald erreicht (gelb), eine Zeile
                 wie die Datenleck-Prüfung; was zu tun ist, steht im Tooltip -->
            <div v-if="expiry" class="ferry-row ferry-leak-row" :class="expiry.kind === 'expired' ? 'danger' : 'warn'">
                <span class="ferry-row-icon">
                    <tabler-clock-x v-if="expiry.kind === 'expired'" class="ferry-ico" />
                    <tabler-clock-exclamation v-else class="ferry-ico" />
                </span>
                <span class="ferry-row-value ferry-leak-row-text">
                    {{ expiryTitle }}
                    <v-tooltip location="top" activator="parent" max-width="280">{{ expiryHint }}</v-tooltip>
                </span>
            </div>
            <!-- Eine Linie unter dem Block Adresse / Datenleck / Ablauf -->
            <hr v-if="addUrlOffer || entrySummary.passwordLeaked || leakExcluded || expiry" class="ferry-sep" />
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
import { pageFieldKinds } from "../pageFields";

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
        // Datenleck-Prüfung für diesen Eintrag ausgenommen (null = wie vom Plugin gemeldet); Umschalten läuft
        leakExcludedNow: null as boolean,
        leakBusy: false,
        // Adresse des aktiven Tabs (nur für "Adresse hinzufügen und ausfüllen", #61)
        pageUrl: null as string,
        addingUrl: false,
        addUrlError: "",
        // Seite hat Anmeldefelder (sonst gibt es nichts auszufüllen, kein Angebot)
        pageHasLogin: false,
        addUrlConfirm: false
    }),
    computed: {
        leakState: function (): string {
            const e = this.entrySummary as EntrySummary;
            return [!!e.passwordLeaked, e.passwordLeakCount ?? 0, !!e.passwordLeakExcluded].join("|");
        },
        leakExcluded: function (): boolean {
            return this.leakExcludedNow ?? !!(this.entrySummary as EntrySummary).passwordLeakExcluded;
        },
        // Vollständiger Eintrag: aus der Suche bzw. dem Store, sonst beim Aufklappen geholt
        details: function (): Entry {
            return ((this.entrySummary as EntrySummary).fullDetails as Entry) ?? this.loadedDetails;
        },
        // Seite und Eintrag zum Vergleich nebeneinander; null, wenn es nichts anzubieten gibt
        addUrlOffer: function (): { page: string; entry: string } {
            if (!this.offerAddUrl || this.readOnly || !this.pageUrl || !this.pageHasLogin) return null;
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
        subUser: function (): string {
            const e = this.entrySummary as EntrySummary;
            return e.usernameValue === "<no username>" ? "" : e.usernameValue ?? "";
        },
        // Voller Gruppenpfad (für den Tooltip); in der Zeile steht nur die letzte Gruppe
        groupPath: function (): string {
            const e = this.entrySummary as EntrySummary;
            const path = (this.details as Entry)?.parentGroup?.path ?? e.path;
            if (!path || path === "UNKNOWN PATH") return "";
            // Direkt in der obersten Gruppe: die heißt wie die Datenbank, sagt also nichts
            const db = (this.KeePassDatabases as Database[])?.find(d => d.fileName === e.dbFileName);
            return db?.root?.path && path === db.root.path ? "" : path;
        },
        groupName: function (): string {
            const parts = (this.groupPath as string).split("/").filter(Boolean);
            return parts[parts.length - 1] ?? "";
        },
        // Ganze Unterzeile zum Nachlesen, wenn etwas gekürzt ist
        subLine: function (): string {
            return [this.subUser, this.groupPath, this.databaseLabel].filter(Boolean).join(" · ");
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
        // Frischer Prüfstand aus KeePass (auch dort geändert): gilt statt der eben im Popup gesetzten Anzeige
        leakState: function () {
            this.leakExcludedNow = null;
        },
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
                pageFieldKinds().then(
                    kinds => (this.pageHasLogin = !!(kinds?.username || kinds?.password)),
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
        // Von der Datenleck-Prüfung ausnehmen bzw. wieder prüfen (Feld wie HIBP Offline Check, gilt für alle Rechner)
        // Anzeige gleich umschalten; kommen danach frische Daten zum Eintrag (auch aus KeePass geändert), gelten diese
        async setLeakExcluded(excluded: boolean) {
            this.leakBusy = true;
            this.leakExcludedNow = excluded;
            const result = await chrome.runtime
                .sendMessage({ keepassferry: "setHibpExcluded", uuid: this.entrySummary.uuid, dbFileName: this.entrySummary.dbFileName, excluded })
                .catch(() => null);
            this.leakBusy = false;
            if (result !== "ok") this.leakExcludedNow = null;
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
    padding: 2px 8px 6px var(--ferry-row-indent);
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
    display: flex;
    align-items: center;
    gap: 10px;
    min-width: 0;
    font-size: 12px;
    color: var(--ferry-muted);
    white-space: nowrap;
}
.ferry-entry-user {
    flex: 0 1 auto;
    min-width: 48px;
    overflow: hidden;
    text-overflow: ellipsis;
}
/* Gruppe/Datenbank: kürzt sich erst, wenn sie allein zu lang ist (höchstens gut die halbe Breite) */
.ferry-entry-group {
    display: inline-flex;
    align-items: center;
    gap: 3px;
    flex: 0 0 auto;
    max-width: 55%;
    min-width: 0;
}
.ferry-entry-group .ferry-ico {
    flex: none;
    width: 13px;
    height: 13px;
    opacity: 0.8;
}
.ferry-entry-group-name {
    min-width: 0;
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
    /* Volle Breite: Feldsymbole mittig unter der Kachel (34 px), Werte direkt dahinter */
    --ferry-row-indent: 6px;
    padding: 0 8px 8px 12px;
}
/* Hinweiskästen (Adresse, Ablauf) bündig mit Aktionsleiste und Feldzeilen */
.ferry-entry-details .ferry-note {
    margin: 6px 4px 6px var(--ferry-row-indent);
}
.ferry-entry-mark.ferry-entry-leak {
    color: rgb(var(--v-theme-error));
}
.ferry-entry-mark.ferry-entry-expiring {
    color: rgb(var(--v-theme-warning));
}
/* Symbol und Text auf einer Linie mit den Feldzeilen (Innenabstand 12 px + Außenabstand 32 px = 44 px) */
/* Datenleck-Prüfung als Feldzeile (.ferry-row): Symbol, Text und Schalter in denselben Spalten wie die Felder */
.ferry-leak-row {
    color: var(--ferry-muted);
}
.ferry-leak-row.danger,
.ferry-leak-row.danger .ferry-row-icon {
    color: rgb(var(--v-theme-error));
}
.ferry-leak-row.danger .ferry-leak-row-text {
    font-weight: 600;
}
.ferry-leak-row.warn,
.ferry-leak-row.warn .ferry-row-icon {
    color: rgb(var(--v-theme-warning));
}
.ferry-leak-row.warn .ferry-leak-row-text {
    font-weight: 600;
}
.ferry-switch-cell {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    flex: none;
    width: 32px;
    height: 32px;
}
/* Kleiner Schalter (an = wird geprüft) */
.ferry-switch {
    position: relative;
    flex: none;
    width: 30px;
    height: 17px;
    padding: 0;
    border: none;
    border-radius: 9px;
    background: rgba(var(--v-theme-on-surface), 0.25);
    cursor: pointer;
    transition: background 0.15s;
}
.ferry-switch.on {
    background: rgb(var(--v-theme-primary));
}
.ferry-switch:disabled {
    opacity: 0.6;
    cursor: default;
}
.ferry-switch:focus-visible {
    outline: 2px solid rgb(var(--v-theme-primary));
    outline-offset: 2px;
}
.ferry-switch-knob {
    position: absolute;
    top: 2px;
    left: 2px;
    width: 13px;
    height: 13px;
    border-radius: 50%;
    background: #fff;
    box-shadow: 0 1px 2px rgba(0, 0, 0, 0.3);
    transition: transform 0.15s;
}
.ferry-switch.on .ferry-switch-knob {
    transform: translateX(13px);
}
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
/* Bricht um, wenn beide Knöpfe nicht nebeneinander passen (sonst ragt "Abbrechen" über das Popup hinaus) */
.ferry-add-url-buttons {
    display: flex;
    flex-wrap: wrap;
    gap: 4px 20px;
    margin-top: 2px;
}
.ferry-add-url {
    min-width: 0;
    overflow-wrap: anywhere;
}
/* Trennlinie unter jedem Abschnitt des aufgeklappten Eintrags, bündig mit den Feldsymbolen */
.ferry-sep {
    margin: 4px 4px 4px var(--ferry-row-indent);
    border: 0;
    border-top: 1px solid var(--ferry-line);
}
/* Einzeilig wie eine Feldzeile; Symbol in Warnfarbe */
.ferry-add-url-line .ferry-row-icon {
    color: rgb(var(--v-theme-warning));
}
.ferry-add-url-line .ferry-row-value {
    font-size: 12.5px;
    color: var(--ferry-muted);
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
    margin: 2px 0 0 calc(var(--ferry-row-indent) - 6px);
}
</style>
