import "../common/psl";
import { MatchedLoginsPanel } from "./MatchedLoginsPanel";
import "../common/ferry-ui.css";
import { ferryVuetifyOptions } from "../common/ferryTheme";
import { FrameState } from "../common/FrameState";
import { Action } from "../common/Action";
import { FerryLog } from "../common/Logger";
import { configManager } from "../common/ConfigManager";
import { AddonMessage } from "../common/AddonMessage";
import useStore, { FerryStore } from "../store";
import { Port } from "../common/port";
import { App, createApp } from "vue";
import { createVuetify } from "vuetify";
import Panel from "./Panel.vue";
import { createPinia } from "pinia";
import { setup as i18nSetup } from "../common/i18n";
import * as components from "vuetify/components";
import * as directives from "vuetify/directives";
import { IPCPiniaPlugin } from "../common/IPCPiniaPlugin";

let frameState: FrameState;

function updateFrameState(newState: FrameState) {
    frameState = newState;
}

let vueApp: App<Element>;
let store: FerryStore;

async function start() {
    await configManager.load();
    FerryLog.debug("iframe page starting");
    FerryLog.attachConfig(configManager.current);
    Port.startup("iframe_" + parentFrameId + "_" + (params["token"] ?? ""));

    const darkTheme = params["theme"] === "dark";

    switch (params["panel"]) {
        case "generatePassword":
            Port.raw.onMessage.addListener(function (m: AddonMessage) {
                FerryLog.debug("In iframe script, received message from background script");

                if (m.initialState) {
                    try {
                        const piniaInstance = createPinia();
                        vueApp = createApp({
                            render: () => h(Panel, { canInsert: params["insert"] === "1" })
                        });

                        const vuetify = createVuetify({ components, directives, ...ferryVuetifyOptions(darkTheme ? "dark" : "light") });
                        piniaInstance.use(IPCPiniaPlugin);
                        vueApp.use(vuetify);
                        vueApp.use(piniaInstance);
                        vueApp.config.globalProperties.$chrome = chrome;
                        vueApp.config.globalProperties.$i18n = chrome.i18n.getMessage;
                        store = useStore();

                        store.$patch(m.initialState);
                        vueApp.mount("#main");

                        //TODO:5: Could be done earlier to speed up initial rendering?
                        Port.postMessage({
                            action: Action.GetPasswordProfiles
                        });
                    } catch (e) {
                        FerryLog.error("Failed to create user interface.", e);
                    }
                }
                if (m.mutation) {
                    store.onRemoteMessage(Port.raw, m.mutation);
                    return;
                }
                if (m.frameState) updateFrameState(m.frameState);
            });
            break;
    }

    FerryLog.info("iframe page ready");
}

let matchedLoginsPanel: MatchedLoginsPanel;

const params: { [key: string]: string } = {};

document.location.search
    .substr(1)
    .split("&")
    .forEach(pair => {
        const [key, value] = pair.split("=");
        params[key] = value;
    });

const parentFrameId = parseInt(params["parentFrameId"]);

(async () => {
    await start();
})();

i18nSetup();
