<template>
    <v-app>
        <!-- Neuer Eintrag (#54): dasselbe Bearbeiten-Fenster wie beim Hinzufügen einer Markierung; angelegt wird erst
             mit "Speichern", danach kommt der Schlüssel hinein -->
        <div v-if="editing" class="ferry-shell">
            <main class="ferry-body">
                <Save1stParty :create-on-save="createOnSave" @cancel-clicked="cancelEditor" @saved-additions-only="editorSaved" />
            </main>
        </div>
        <v-main v-else>
            <div v-if="done" class="otp-done">
                <tabler-circle-check class="ferry-ico done-icon"/>
                <div>
                    <div class="ferry-sheet-title">{{ $i18n("otpSetup_doneTitle") }}</div>
                    <div class="subtitle">{{ $i18n("otpSetup_done") }}</div>
                </div>
            </div>
            <div v-else class="otp-setup">
                <header class="head">
                    <img src="/assets/images/48.png" alt="" class="logo" />
                    <div>
                        <div class="ferry-sheet-title">{{ $i18n("otpSetup_heading") }}</div>
                        <div v-if="setup && !setup.stored" class="subtitle">{{ subtitle }}</div>
                    </div>
                </header>

                <v-progress-linear v-if="loading" indeterminate color="primary" class="my-4" />

                <v-alert v-else-if="!setup" type="info" variant="tonal" density="comfortable" class="mt-3">
                    {{ $i18n("otpSetup_nothing") }}
                </v-alert>

                <v-alert v-else-if="setup.stored" type="success" variant="tonal" density="comfortable" class="mt-3">
                    {{ $i18n("ferry_qr_stored") }}
                </v-alert>

                <LockedNotice v-else-if="setup.locked" kind="otp" @cancel="close" />

                <template v-else>
                    <div class="question">{{ $i18n("otpSetup_choose") }}</div>

                    <v-text-field
                        v-model="query"
                        :placeholder="$i18n('otpSetup_search')"
                        variant="outlined"
                        density="comfortable"
                        rounded="lg"
                        hide-details
                        clearable
                        class="mb-3"
                    >
                        <template #prepend-inner><tabler-search class="ferry-ico" /></template>
                    </v-text-field>

                    <div class="list">
                        <button
                            v-for="c of shownEntries"
                            :key="c.dbFileName + c.uuid"
                            type="button"
                            class="item"
                            :class="{ selected: isSelected(c) }"
                            :aria-pressed="isSelected(c)"
                            @click="select(c)"
                        >
                            <span class="tile">
                                <img v-if="c.icon" :src="'data:image/png;base64,' + c.icon" alt="" />
                                <tabler-key v-else class="ferry-ico tile-fallback"/>
                            </span>
                            <span class="text">
                                <span class="item-title">{{ c.title || "—" }}</span>
                                <span class="item-user">{{ c.username }}</span>
                            </span>
                            <span v-if="c.uuid === setup.lastFilledUuid" class="badge">
                                <tabler-history class="ferry-ico" />
                                <v-tooltip activator="parent" location="top">{{ $i18n("otpSetup_lastUsed") }}</v-tooltip>
                            </span>
                            <span v-if="c.hasTotp" class="badge badge-otp">
                                <tabler-shield-lock class="ferry-ico" />
                                <v-tooltip activator="parent" location="top">{{ $i18n("otpSetup_hasOtp") }}</v-tooltip>
                            </span>
                            <span class="check">
                                <tabler-circle-check v-if="isSelected(c)" class="ferry-ico"/>
                            </span>
                        </button>
                        <div v-if="shownEntries.length === 0" class="empty">{{ $i18n("otpSetup_none") }}</div>
                        <button
                            type="button"
                            class="item"
                            :class="{ selected: newEntry }"
                            :aria-pressed="newEntry"
                            @click="selectNew"
                        >
                            <span class="tile"><tabler-plus class="ferry-ico" /></span>
                            <span class="text">
                                <span class="item-title">{{ $i18n("selSave_newEntry") }}</span>
                                <span class="item-user">{{ setup.issuer || setup.domain }}</span>
                            </span>
                            <span class="check">
                                <tabler-circle-check v-if="newEntry" class="ferry-ico"/>
                            </span>
                        </button>
                    </div>

                    <v-alert v-if="selected?.hasTotp" type="warning" variant="tonal" density="compact" class="mt-3">
                        {{ $i18n("otpSetup_replaceWarning") }}
                    </v-alert>
                    <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mt-3">
                        {{ $i18n("otpSetup_error") }}
                    </v-alert>

                    <div class="actions">
                        <v-btn variant="text" @click="close">{{ $i18n("otpSetup_cancel") }}</v-btn>
                        <v-btn
                            color="primary"
                            variant="flat"
                            rounded="lg"
                            :disabled="!selected && !newEntry"
                            :loading="saving"
                            @click="newEntry ? openNewEntryEditor() : save()"
                        >
                            {{ newEntry ? $i18n("selSave_next") : selected?.hasTotp ? $i18n("otpSetup_replace") : $i18n("otpSetup_save") }}
                        </v-btn>
                    </div>
                </template>
            </div>
        </v-main>
    </v-app>
</template>

<script lang="ts">
import { inWritableDatabase } from "../common/writableDatabases";
import { mapActions, mapState } from "pinia";
import useStore from "../store";
import { SearcherAll } from "../common/SearcherAll";
import { configManager } from "../common/ConfigManager";
import Save1stParty from "./components/Save1stParty.vue";
import LockedNotice from "./components/LockedNotice.vue";
import { supplementEntryState } from "./supplementEntryState";
import { SaveState } from "../common/SaveState";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { currentTabId } from "./currentTab";

// Popup-Ansicht "Zwei-Faktor-Schlüssel speichern": Eintrag wählen (Vorschläge oder Suche) und speichern.
// Das Secret selbst sieht das Popup nie; Speichern läuft über den Hintergrund zum KeePass-Plugin.
interface Candidate {
    uuid: string;
    dbFileName: string;
    title: string;
    username: string;
    icon: string;
    hasTotp: boolean;
}

export default {
    components: { Save1stParty, LockedNotice },
    // resume: über das Symbol geöffnet, um einen begonnenen neuen Eintrag fortzusetzen (#54)
    props: { resume: { type: Boolean, default: false } },
    data: () => ({
        loading: true,
        setup: null as {
            issuer: string;
            account: string;
            domain: string;
            origin: string;
            candidates: Candidate[];
            lastFilledUuid: string;
            locked?: boolean;
            stored?: boolean;
        },
        query: "",
        selected: null as Candidate,
        newEntry: false,
        editing: false,
        createOnSave: null as (group: { uuid: string; dbFileName: string }) => Promise<{ uuid: string; dbFileName: string }>,
        saving: false,
        error: false,
        done: false
    }),
    computed: {
        ...mapState(useStore, ["KeePassDatabases", "ActiveKeePassDatabaseIndex", "saveState"]),
        subtitle: function () {
            const parts = [this.setup.issuer || this.setup.domain, this.setup.account].filter(Boolean);
            return parts.join(" · ");
        },
        shownEntries: function (): Candidate[] {
            const q = (this.query ?? "").trim();
            if (!q) return this.setup?.candidates ?? [];
            const search = new SearcherAll(
                { KeePassDatabases: this.KeePassDatabases, ActiveKeePassDatabaseIndex: this.ActiveKeePassDatabaseIndex } as any,
                { version: 1, searchAllDatabases: configManager.current.searchAllOpenDBs, maximumResults: 20 }
            );
            const results = ((search.execute(q, undefined, []) ?? []) as any[]).filter(inWritableDatabase(this.KeePassDatabases as any[]));
            return results.map(r => {
                const known = this.setup.candidates.find(c => c.uuid === r.uuid);
                return {
                    uuid: r.uuid,
                    dbFileName: r.dbFileName,
                    title: r.title,
                    username: r.usernameValue ?? "",
                    icon: r.icon?.iconImageData ?? known?.icon ?? "",
                    hasTotp: known?.hasTotp ?? false
                };
            });
        }
    },
    watch: {
        // KeePass wurde entsperrt, während die Auswahl offen ist: passende Einträge nachladen
        KeePassDatabases: function (dbs: unknown[]) {
            if (this.setup?.locked && !this.loading && dbs?.length > 0) this.load();
        }
    },
    mounted: async function () {
        await this.load();
    },
    methods: {
        ...mapActions(useStore, ["updateSaveState"]),
        load: async function (retry = true): Promise<void> {
            this.loading = true;
            try {
                this.setup = await chrome.runtime.sendMessage({ keepassferry: "getOtpSetup" });
            } catch (e) {
                this.setup = null;
            }
            // Vorauswahl: eben verwendeter Eintrag, sonst Benutzername = Konto aus dem QR-Code, sonst der einzige Vorschlag
            const c = this.setup?.candidates ?? [];
            const account = (this.setup?.account ?? "").trim().toLowerCase();
            const byAccount = account ? c.find(x => (x.username ?? "").trim().toLowerCase() === account) : null;
            if (byAccount && this.setup) {
                this.setup.candidates = [byAccount, ...c.filter(x => x !== byAccount)];
            }
            this.selected = c.find(x => x.uuid === this.setup?.lastFilledUuid) ?? byAccount ?? (c.length === 1 ? c[0] : null);
            // Kein Eintrag für die Seite: "Neuer Eintrag" ist vorausgewählt
            this.newEntry = !!this.setup && !this.setup.locked && c.length === 0;
            this.loading = false;
            // Während des Ladens entsperrt: gleich noch einmal mit geöffneter Datenbank
            if (retry && this.setup?.locked && (this.KeePassDatabases as unknown[]).length > 0) return this.load(false);
            if (this.setup?.stored) return;

            // Schließt sich das Popup von selbst (Tab/Fenster gewechselt), öffnet das Symbol in diesem Tab diese Ansicht
            // wieder (#54); "Abbrechen" und Speichern beenden das
            if (this.setup) chrome.runtime.sendMessage({ keepassferry: "popupView", kind: "otp", on: true }).catch(() => undefined);

            // Begonnener neuer Eintrag (Popup war zu): mit den Eingaben im Bearbeiten-Fenster weitermachen.
            // Fund inzwischen weg (gespeichert, verworfen, zu alt): Zustand verwerfen und das normale Popup zeigen
            if (this.resume && !this.setup?.locked) {
                const pendingCreate = (this.saveState as SaveState)?.pendingCreate?.kind === "otp";
                if (pendingCreate && this.setup) {
                    this.newEntry = true;
                    this.selected = null;
                    this.createOnSave = this.makeCreateOnSave();
                    this.editing = true;
                } else if (!this.setup) {
                    if (pendingCreate) this.resetSaveState();
                    window.location.reload();
                }
            }
        },
        isSelected: function (c: Candidate) {
            return !this.newEntry && this.selected?.uuid === c.uuid && this.selected?.dbFileName === c.dbFileName;
        },
        select: function (c: Candidate) {
            this.selected = c;
            this.newEntry = false;
            this.error = false;
        },
        selectNew: function () {
            this.selected = null;
            this.newEntry = true;
            this.error = false;
        },
        // Neuer Eintrag nur im Popup (Titel = Anbieter aus dem QR-Code, Benutzername = Konto, Adresse = Ursprung der
        // Seite, aktive Datenbank); KeePass bekommt ihn erst mit "Speichern", Abbrechen hinterlässt nichts
        openNewEntryEditor: async function () {
            const dbs = (this.KeePassDatabases as any[]).filter(d => !d.readOnly);
            const active = (this.KeePassDatabases as any[])[this.ActiveKeePassDatabaseIndex];
            const db = active && !active.readOnly ? active : dbs[0];
            if (!db) {
                this.error = true;
                return;
            }
            const entry = new Entry({
                title: this.setup.issuer || this.setup.domain,
                URLs: [this.setup.origin],
                fields: [
                    new Field({ name: "KeePass username", type: "text", value: this.setup.account ?? "" }),
                    new Field({ name: "KeePass password", type: "password", value: "" })
                ],
                // Nur Kennung der Datenbank, nicht der ganze Baum (der Bearbeiten-Zustand wird an den Hintergrund verteilt)
                database: { name: db.name, fileName: db.fileName, root: { uuid: db.root?.uuid } } as any
            });
            this.createOnSave = this.makeCreateOnSave();
            const ss = this.saveState as SaveState;
            const updated = Object.assign({}, ss);
            updated.newEntry = supplementEntryState(entry, { ...ss, submittedData: null }, entry.URLs);
            updated.showURLMismatchWarning = false;
            updated.titleResetValue = entry.title;
            updated.lastActiveAt = new Date();
            // Schließt sich das Popup (z. B. Fenster gewechselt), geht es in diesem Tab hierher zurück (#54)
            updated.pendingCreate = { kind: "otp", tabId: await currentTabId() };
            updated.additionDraft = null;
            this.updateSaveState(updated);
            this.editing = true;
        },
        // Speichern im Bearbeiten-Fenster: Eintrag in der gewählten Gruppe anlegen, Schlüssel hineinschreiben
        makeCreateOnSave: function () {
            return async (group: { uuid: string; dbFileName: string }) => {
                const e = (this.saveState as SaveState).newEntry;
                const created = await chrome.runtime.sendMessage({
                    keepassferry: "createOtpEntry",
                    title: e.title,
                    fields: e.fields.map(f => ({ name: f.name, type: f.type, value: f.value })),
                    dbFileName: group.dbFileName,
                    groupUuid: group.uuid
                });
                // Gewählte Gruppe merken wie beim normalen Speichern (Vorauswahl beim nächsten Mal)
                if (created) {
                    if (!configManager.current.mruGroup) configManager.current.mruGroup = {};
                    configManager.current.mruGroup[group.dbFileName] = group.uuid;
                    configManager.current.mruGroup["{<{{<<ferry-primary>>}}>}"] = group.uuid;
                    configManager.save();
                }
                return created;
            };
        },
        // Bearbeiten-Zustand zurücksetzen wie App.vue saveDiscard, damit das normale Popup nicht "Bearbeiten" wieder öffnet
        resetSaveState: function () {
            const updated = Object.assign({}, JSON.parse(JSON.stringify(this.saveState as SaveState)));
            updated.newEntry = new Entry({});
            updated.titleResetValue = null;
            updated.lastActiveAt = null;
            updated.showURLMismatchWarning = false;
            updated.favicon = null;
            updated.pendingCreate = null;
            updated.additionDraft = null;
            this.updateSaveState(updated);
        },
        // Gespeichert: Popup schließen wie bisher (das Bearbeiten-Fenster schließt seit der Rückkehr zur Liste nicht
        // mehr selbst; ohne window.close bliebe ein leeres Fenster stehen)
        editorSaved: function () {
            this.resetSaveState();
            this.$nextTick(() => window.close());
        },
        // Abbrechen im Bearbeiten-Fenster: zurück zur Auswahl, der gefundene Schlüssel bleibt vorgemerkt
        cancelEditor: function () {
            this.resetSaveState();
            this.editing = false;
        },
        save: async function () {
            if (!this.selected) return;
            this.saving = true;
            this.error = false;
            try {
                const result = await chrome.runtime.sendMessage({
                    keepassferry: "applyOtpSetup",
                    uuid: this.selected.uuid,
                    dbFileName: this.selected.dbFileName,
                    overwrite: this.selected.hasTotp
                });
                if (result?.status === "ok") {
                    this.done = true;
                    // Kurze Bestätigung in kleinem Fenster statt der vollen Popup-Höhe
                    for (const p of ["height", "min-height", "max-height"]) document.body.style.setProperty(p, "auto");
                    document.body.classList.add("ferry-compact");
                    window.setTimeout(() => window.close(), 2000);
                } else if (result?.status === "exists") {
                    // Über die Suche gewählter Eintrag hat schon einen Code: Warnung zeigen, Knopf wird "Ersetzen"
                    this.selected = { ...this.selected, hasTotp: true };
                } else {
                    this.error = true;
                }
            } catch (e) {
                this.error = true;
            }
            this.saving = false;
        },
        // "Abbrechen": bewusst geschlossen, das Symbol öffnet danach wieder das normale Popup (der Fund bleibt dort)
        close: async function () {
            await chrome.runtime.sendMessage({ keepassferry: "popupView", kind: "otp", on: false }).catch(() => undefined);
            window.close();
        }
    }
};
</script>

<style scoped>
.otp-setup {
    width: 400px;
    height: 600px;
    display: flex;
    flex-direction: column;
    padding: 16px 16px 14px;
    font-family: var(--ferry-font);
}
.otp-done {
    width: 400px;
    display: flex;
    align-items: center;
    gap: 12px;
    padding: 16px 18px;
    font-family: var(--ferry-font);
}
.done-icon {
    flex: none;
    font-size: 30px;
    color: rgb(var(--v-theme-success));
}
/* Nur die Liste wächst; Suchfeld, Hinweise und Knöpfe behalten ihre Höhe */
.otp-setup > :not(.list) {
    flex: none;
}
.head {
    display: flex;
    align-items: center;
    gap: 12px;
    margin-bottom: 12px;
}
.logo {
    width: 36px;
    height: 36px;
}
.ferry-sheet-title {
    /* wie .ferry-pagehead-title */
    font-size: 14.5px;
    font-weight: 600;
}
.subtitle {
    font-size: 13px;
    opacity: 0.75;
}
.question {
    font-size: 14px;
    font-weight: 500;
    margin: 4px 0 10px;
}
.list {
    display: flex;
    flex-direction: column;
    gap: 8px;
    flex: 1;
    min-height: 0;
    overflow-y: auto;
    padding: 2px;
}
.item {
    display: flex;
    align-items: center;
    gap: 12px;
    width: 100%;
    flex: none;
    text-align: left;
    padding: 8px 10px 8px 8px;
    border-radius: 4px;
    border: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
    background: rgb(var(--v-theme-surface));
    color: inherit;
    font: inherit;
    cursor: pointer;
    transition: border-color 0.15s, box-shadow 0.15s, background-color 0.15s;
}
.item:hover {
    border-color: rgba(var(--v-theme-primary), 0.55);
}
.item.selected {
    border-color: rgb(var(--v-theme-primary));
    box-shadow: 0 0 0 1px rgb(var(--v-theme-primary));
    background: rgba(var(--v-theme-primary), 0.05);
}
.item:focus-visible {
    outline: 2px solid rgb(var(--v-theme-primary));
    outline-offset: 1px;
}
.tile {
    width: 36px;
    height: 36px;
    flex: none;
    border-radius: 10px;
    background: rgba(var(--v-theme-on-surface), 0.05);
    display: flex;
    align-items: center;
    justify-content: center;
}
.tile img {
    width: 26px;
    height: 26px;
}
.tile-fallback {
    opacity: 0.55;
}
.badge {
    flex: none;
    display: inline-flex;
    font-size: 18px;
    opacity: 0.6;
}
.badge-otp {
    opacity: 0.75;
    color: rgb(var(--v-theme-primary));
}
.check {
    flex: none;
    width: 22px;
    display: inline-flex;
    justify-content: center;
    font-size: 22px;
    color: rgb(var(--v-theme-primary));
}
.text {
    display: flex;
    flex-direction: column;
    min-width: 0;
    flex: 1;
}
.item-title {
    font-weight: 500;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}
.item-user {
    font-size: 12px;
    opacity: 0.7;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
}
.empty {
    font-size: 13px;
    opacity: 0.7;
    padding: 8px 2px;
}
.actions {
    display: flex;
    justify-content: flex-end;
    gap: 8px;
    margin-top: 14px;
    flex: none;
}
</style>

<style>
/* Bestätigung: Vuetify-Mindesthöhe (100vh) aufheben, damit das Popup auf den Inhalt schrumpft */
body.ferry-compact .v-application__wrap,
body.ferry-compact .v-application {
    min-height: 0 !important;
}
</style>
