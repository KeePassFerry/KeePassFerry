<template>
    <div class="ferry-note ferry-notification">
        <tabler-info-circle class="ferry-ico" />
        <div class="ferry-note-text">
            <p v-for="(msg, index) of messages" :key="index">{{ msg }}</p>
            <p v-if="restartProblem" role="alert"><b>{{ restartProblem }}</b></p>
            <div v-if="buttons.length" class="ferry-notification-actions">
                <v-btn
                    v-for="(but, index) of buttons" :id="but.id" :key="index" size="small"
                    :variant="index === 0 ? 'tonal' : 'text'" color="primary"
                    :loading="(but.action === 'startPluginUpdate' || but.action === 'restartKeePass') && updating"
                    @click="dispatchActionResponse(notification.id, but.action, but.values)">
                    {{ but.label }}
                    <v-tooltip v-if="but.tooltip" location="top" activator="parent">{{ but.tooltip }}</v-tooltip>
                </v-btn>
            </div>
        </div>
        <!-- Plugin-Update ohne ×: der Hinweis bleibt, bis das Plugin aktuell ist -->
        <button v-if="closable" type="button" class="ferry-ib" :aria-label="$i18n('close')" @click="closeNotification(notification.id)">
            <tabler-x class="ferry-ico" />
            <v-tooltip location="bottom" activator="parent">{{ $i18n("close") }}</v-tooltip>
        </button>
    </div>
</template>

<script lang="ts">
import { Button, ButtonAction } from "../../common/Button";
import { configManager } from "../../common/ConfigManager";
import { AddonMessage } from "../../common/AddonMessage";
import { Port } from "../../common/port";
import { tooltipDelay } from "../../common/Timings";
import useStore from "../../store";
import { KEEPASS_TOO_OLD_NOTICE, PLUGIN_RESTART_NOTICE, PLUGIN_UPDATE_NOTICE } from "../../common/FeatureFlags";

export default {
    props: {
        notification: { type: Object, required: true },
        // Keine Verbindung zu KeePass
        offline: { type: Boolean, default: false }
    },
    // setup () {
    //     const { updateSaveState } = useStore();
    //     return { updateSaveState };
    // },
    data: () => ({
        tooltipDelay,
        updating: false,
        restartProblem: ""
    }),
    computed: {
        // Das Update führt KeePass aus: ohne Verbindung kein Knopf, nur der Hinweis
        updateWaits: function (): boolean {
            return this.offline && this.notification?.name === PLUGIN_UPDATE_NOTICE;
        },
        messages: function (): string[] {
            return this.updateWaits ? [this.$i18n("ferry_plugin_update_offline")] : this.notification.messages;
        },
        buttons: function (): Button[] {
            return this.updateWaits ? [] : this.notification.buttons ?? [];
        },
        closable: function (): boolean {
            return ![PLUGIN_UPDATE_NOTICE, PLUGIN_RESTART_NOTICE, KEEPASS_TOO_OLD_NOTICE].includes(this.notification?.name);
        }
    },
    methods: {
        dispatchActionResponse(id: string, action: ButtonAction, data: { [id: string]: string }) {
            const pm = Port.postMessage;
            switch (action) {
                case "startPluginUpdate": {
                    // Hinweis bleibt: bricht man das Setup ab, kann man es erneut starten. Spinner bis zur Antwort
                    // (pluginUpdateResult); läuft das Setup, bleibt er, bis KeePass neu startet
                    this.updating = true;
                    const onResult = (m: AddonMessage) => {
                        if (m.pluginUpdateResult === undefined) return;
                        Port.raw?.onMessage.removeListener(onResult);
                        if (m.pluginUpdateResult !== "started") this.updating = false;
                        else setTimeout(() => (this.updating = false), 60000);
                    };
                    Port.raw?.onMessage.addListener(onResult);
                    pm({ startPluginUpdate: true });
                    return;
                }
                case "restartKeePass": {
                    // Der Hinweis verschwindet, sobald KeePass beendet ist; bricht man dort ab, kann man es erneut versuchen
                    this.updating = true;
                    this.restartProblem = "";
                    const onResult = (m: AddonMessage) => {
                        if (m.keePassRestartResult === undefined) return;
                        Port.raw?.onMessage.removeListener(onResult);
                        if (m.keePassRestartResult === "started") {
                            setTimeout(() => (this.updating = false), 15000);
                            return;
                        }
                        this.updating = false;
                        this.restartProblem = this.$i18n(m.keePassRestartResult === "busy" ? "ferry_plugin_restart_busy" : "ferry_plugin_restart_failed");
                    };
                    Port.raw?.onMessage.addListener(onResult);
                    pm({ restartKeePass: true });
                    return;
                }
                case "disableNotifyWhenEntryUpdated":
                    configManager.current.notifyWhenEntryUpdated = false;
                    configManager.save();
                    break;
                case "launchLoginEditorFromNotification":
                    pm({
                        loginEditor: {
                            uuid: data.uuid,
                            DBfilename: data.fileName
                        }
                    } as AddonMessage);
                    break;
            }
            pm({ removeNotification: id } as AddonMessage);
        },
        closeNotification(id: string) {
            const pm = Port.postMessage;
            pm({ removeNotification: id } as AddonMessage);
            // Sofort ausblenden, nicht erst, wenn die Änderung vom Hintergrund zurückkommt
            const store = useStore();
            store.updateNotifications((store.notifications ?? []).filter(n => n.id !== id), false);
        }
    }
};
</script>

<style>
.ferry-notification {
    align-items: flex-start;
}
.ferry-notification > .ferry-ico {
    margin-top: 2px;
}
.ferry-notification p {
    margin: 0 0 4px;
    /* Absätze im Text (Leerzeile in _locales) */
    white-space: pre-line;
}
.ferry-notification-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
    margin-top: 6px;
}
</style>
