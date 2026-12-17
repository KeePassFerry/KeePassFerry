import "../common/psl";
import { App as VueApp, createApp, h } from "vue";
import { createVuetify } from "vuetify";
import App from "./App.vue";
import OtpSetup from "./OtpSetup.vue";
import SelectionSave from "./SelectionSave.vue";
import useStore, { FerryStore } from "../store";
import { FerryLog } from "../common/Logger";
import { configManager } from "../common/ConfigManager";
import { AddonMessage } from "../common/AddonMessage";
import { Port } from "../common/port";
import { createPinia } from "pinia";
import { Action } from "../common/Action";
import "../styles";
import "../common/ferry-ui.css";
import { ferryVuetifyOptions } from "../common/ferryTheme";
import * as components from "vuetify/components";
import * as directives from "vuetify/directives";
import { IPCPiniaPlugin } from "../common/IPCPiniaPlugin";

const piniaInstance = createPinia();
let vueApp: VueApp<Element>;
let store: FerryStore;

// Diagnose: Zeiten seit dem Öffnen des Popups (performance.now() zählt ab dem Laden der Seite)
const timing: Record<string, number> = { skript: Math.round(performance.now()) };

async function start() {
    await configManager.load();
    timing.einstellungen = Math.round(performance.now());
    FerryLog.debug("popup starting");
    FerryLog.attachConfig(configManager.current);
    Port.startup("browserPopup");

    Port.raw.onMessage.addListener(function (m: AddonMessage) {
        FerryLog.debug("In browser popup script, received message from background script.");

        if (m.initialState) {
        timing.daten = Math.round(performance.now());

        try {
            vueApp = createApp({
                mounted: function () {
                    // This can wait until after the popup app has rendered, at least until there is
                    // some way to launch in password generation mode
                    Port.postMessage({
                        action: Action.GetPasswordProfiles
                    });
                },
                // ?otp=1: aus dem Seitenhinweis "Zwei-Faktor-Schlüssel gefunden" geöffnet,
                // ?selection=1: aus dem Kontextmenü "„…“ zu Eintrag hinzufügen"
                // Begonnener neuer Eintrag in diesem Tab (resumeCreate, #54): zurück in dasselbe Fenster
                render: () => new URLSearchParams(window.location.search).get("otp") === "1" || m.resumeCreate === "otp"
                    ? h(OtpSetup, { resume: m.resumeCreate === "otp" })
                    : new URLSearchParams(window.location.search).get("selection") === "1" || m.resumeCreate === "selection"
                    ? h(SelectionSave, { resume: m.resumeCreate === "selection" })
                    : h(App, {
                        matchedEntries: !m.entries ? null : m.entries,
                        siteEntries: (m as any).siteEntries ?? null,
                        frameId: m.frameId
                    })
            });

            const vuetify = createVuetify({ components, directives, ...ferryVuetifyOptions(configManager.activeTheme) });
            piniaInstance.use(IPCPiniaPlugin);
            vueApp.use(vuetify);
            vueApp.use(piniaInstance);
            vueApp.config.globalProperties.$chrome = chrome;
            vueApp.config.globalProperties.$i18n = chrome.i18n.getMessage;
            store = useStore();

            store.$patch(m.initialState);

            vueApp.mount("#main");
            timing.angezeigt = Math.round(performance.now());
            window.setTimeout(() => {
                timing.fertig = Math.round(performance.now());
                chrome.runtime.sendMessage({ keepassferry: "popupTiming", timing }).catch(() => undefined);
            }, 0);
            //TODO:f: Sometimes popup size is wrong initially. Possibly only when in dev
            // mode and it's much slower to load everything? In any case, might be
            // affected by timing of when we mount the main app to the popup DOM
            // Each time I've seen it, it's an extra 16px right and bottom.
            // (footer padding = 8px each side; extra width and height = 16px.
            // I changed default from 16px 8px so height is unchanged.)

            // This maybe could be moved to onMounted once all vuex state is changed before this popup is opened.
            window.setTimeout(() => {
                window.focus();
                const sb = $("#searchBox");
                if (sb) sb.focus();
                window.scrollTo(0, 0);
            }, 50);
        } catch (e) {
            FerryLog.error("Failed to create user interface.", e);
        }
        }
        if (m.mutation) {
            store.onRemoteMessage(Port.raw, m.mutation);
            return;
        }

        if (store?.connected && m.findMatchesResult) {
            store.updateSearchResultWithFullDetails(
                JSON.parse(JSON.stringify(m.findMatchesResult[0]))
            );
        }
    });

    FerryLog.info("popup ready");
}

(async () => {
    await start();
})();
