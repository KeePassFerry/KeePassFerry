// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";
import { createApp, h } from "vue";
import { createPinia, setActivePinia } from "pinia";
import Save1stParty from "../popup/components/Save1stParty.vue";
import useStore from "../store";
import { SaveState } from "../common/SaveState";
import { Entry } from "../common/model/Entry";
import { Database } from "../common/model/Database";
import { Group } from "../common/model/Group";

const STUBS = ["v-tooltip", "v-select", "v-text-field", "v-textarea", "v-btn", "v-checkbox", "v-spacer", "FieldEditor", "EntryAddition", "GroupTree"];
const flushPromises = () => new Promise(resolve => setTimeout(resolve, 0));

// Bearbeiten-Fenster: Hauptadresse und weitere Adressen (KP2A_URL_n) bearbeiten, "Seite hinzufügen"
describe("Bearbeiten-Fenster: Adressen", () => {
    async function mountWith(urls: string[], tabUrl: string) {
        (globalThis as any).chrome.tabs = { query: vi.fn(async () => [{ url: tabUrl }]) };
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async () => null);
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        const db = new Database({ fileName: "db.kdbx", root: new Group({ uuid: "root", title: "Root" }) } as any);
        const state = new SaveState();
        state.newEntry = new Entry({ uuid: "e1", title: "Zalando", URLs: urls, fields: [], database: db } as any);
        state.titleResetValue = "Zalando";
        store.updateSaveState(state, false);
        const host = document.createElement("div");
        document.body.appendChild(host);
        const app = createApp(Save1stParty);
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const vm = app.mount(host) as any;
        await flushPromises();
        return { vm, store, host };
    }

    it("zeigt weitere Adressen und bietet die Seite nur als Schema, Host und Port an", async () => {
        const { vm } = await mountWith(["https://accounts.zalando.com/", "https://zalando.at/"], "https://www.zalando.de/damen-home/");
        expect(vm.extraUrls).toEqual(["https://zalando.at/"]);
        expect(vm.pageUrl).toBe("https://www.zalando.de/");
        expect(vm.canAddPageUrl).toBe(true);
        expect(vm.pageUrlAdded).toBe(false);
    });

    it("belegt das neue Feld mit der Seite vor, warnt bei fremder Website, danach leeres Feld", async () => {
        const { vm, store } = await mountWith(["https://accounts.zalando.com/"], "https://www.zalando.de/myaccount/");
        vm.addPage();
        expect(store.saveState.newEntry.URLs).toEqual(["https://accounts.zalando.com/", "https://www.zalando.de/"]);
        expect(vm.canAddPageUrl).toBe(false);
        expect(vm.pageUrlAdded).toBe(true);
        expect(vm.entryChanged).toBe(true);
        vm.addPage();
        expect(store.saveState.newEntry.URLs).toEqual(["https://accounts.zalando.com/", "https://www.zalando.de/", ""]);
    });

    it("Hinweis verschwindet, wenn die vorbelegte Seite gelöscht wird", async () => {
        const { vm, store } = await mountWith(["https://accounts.zalando.com/"], "https://www.zalando.de/");
        vm.addPage();
        vm.removeUrl(1);
        expect(store.saveState.newEntry.URLs).toEqual(["https://accounts.zalando.com/"]);
        expect(vm.pageUrlAdded).toBe(false);
        expect(vm.canAddPageUrl).toBe(true);
    });

    it("warnt nicht, wenn die Seite zur Website einer vorhandenen Adresse gehört", async () => {
        const { vm } = await mountWith(["https://login.example.com/"], "https://www.example.com/konto");
        vm.addPage();
        expect(vm.pageUrlAdded).toBe(false);
    });

    it("ändert und entfernt weitere Adressen und speichert leer gebliebene nicht", async () => {
        const { vm, store } = await mountWith(["https://a.de/", "https://b.de/", "https://c.de/"], "about:blank");
        expect(vm.canAddPageUrl).toBe(false);
        vm.setUrl(1, " https://b2.de/ ");
        vm.removeUrl(2);
        vm.addPage();
        expect(store.saveState.newEntry.URLs).toEqual(["https://a.de/", "https://b2.de/", ""]);
        vm.applyPendingRemovals();
        expect(store.saveState.newEntry.URLs).toEqual(["https://a.de/", "https://b2.de/"]);
    });

    it("macht die Seite zur Hauptadresse, wenn der Eintrag keine hat", async () => {
        const { vm, store } = await mountWith([], "https://www.zalando.de/");
        vm.addPage();
        expect(store.saveState.newEntry.URLs).toEqual(["https://www.zalando.de/"]);
        vm.addPage();
        expect(store.saveState.newEntry.URLs).toEqual(["https://www.zalando.de/", ""]);
    });
});
