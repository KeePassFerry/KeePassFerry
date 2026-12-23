<template>
    <!-- Auswahl-Fenster ohne geöffnete Datenbank: dieselbe Ansicht wie im normalen Popup, dazu "Abbrechen" unten.
         flex als style, weil die Fenster ihren Kindern sonst feste Höhe geben -->
    <div class="locked-notice" style="flex: 1 1 auto">
        <EmptyState :connected="connected" :title="$i18n(texts[0])" :text="$i18n(texts[1])">
            <v-btn v-if="button" color="primary" variant="flat" class="mt-5" :loading="waiting" @click="run">
                <template #prepend>
                    <tabler-lock-open v-if="button === 'ferry_popup_unlock'" class="ferry-ico" />
                    <tabler-download v-else-if="button === 'ferry_popup_install_plugin'" class="ferry-ico" />
                    <tabler-app-window v-else class="ferry-ico" />
                </template>
                {{ $i18n(button) }}
            </v-btn>
        </EmptyState>
        <div class="locked-actions">
            <v-btn variant="text" @click="$emit('cancel')">{{ $i18n("otpSetup_cancel") }}</v-btn>
        </div>
    </div>
</template>

<script lang="ts">
import { mapState } from "pinia";
import useStore from "../../store";
import { Port } from "../../common/port";
import { Action } from "../../common/Action";
import EmptyState from "./EmptyState.vue";
import { offlineTexts, pluginMissing } from "../../common/hostProblem";
import { WELCOME_PAGE } from "../../common/pluginDownload";

export default {
    components: { EmptyState },
    // Fenster, das nach dem Entsperren wieder geöffnet wird, falls es sich dabei geschlossen hat
    props: { kind: { type: String, required: true } },
    emits: ["cancel"],
    data: () => ({
        waiting: false,
        canStartKeePass: false,
        hostError: null as string,
        otherChannel: false
    }),
    computed: {
        ...mapState(useStore, ["connected", "noDatabaseLoaded"]),
        texts: function (): [string, string] {
            if (!this.connected) return offlineTexts(this.hostError, this.otherChannel);
            return this.noDatabaseLoaded
                ? ["ferry_status_no_database", "ferry_popup_no_database_hint"]
                : ["ferry_status_locked", "ferry_popup_locked_hint"];
        },
        button: function (): string {
            if (!this.connected && pluginMissing(this.hostError, this.otherChannel)) return "ferry_popup_install_plugin";
            if (!this.connected) return this.canStartKeePass && this.texts[0] === "ferry_status_not_running" ? "ferry_popup_start_keepass" : null;
            return this.noDatabaseLoaded ? "Menu_Button_open_keepass_label" : "ferry_popup_unlock";
        }
    },
    mounted: async function () {
        const s = await chrome.runtime.sendMessage({ keepassferry: "connectionStatus" }).catch(() => null);
        this.canStartKeePass = !!s?.canStartKeePass;
        this.hostError = s?.hostError ?? null;
        this.otherChannel = !!s?.otherChannel;
    },
    methods: {
        run: async function () {
            if (this.button === "ferry_popup_install_plugin") {
                chrome.tabs.create({ url: WELCOME_PAGE });
            } else if (!this.connected) {
                await chrome.runtime.sendMessage({ keepassferry: "startKeePass" }).catch(() => undefined);
            } else if (this.noDatabaseLoaded) {
                Port.postMessage({ action: Action.OpenKeePass });
            } else {
                this.waiting = true;
                await chrome.runtime.sendMessage({ keepassferry: "unlockForChooser", kind: this.kind }).catch(() => undefined);
                this.waiting = false;
            }
        }
    }
};
</script>

<style scoped>
.locked-notice {
    display: flex;
    flex-direction: column;
    min-height: 0;
}
.locked-actions {
    display: flex;
    justify-content: flex-end;
    margin-top: auto;
}
</style>
