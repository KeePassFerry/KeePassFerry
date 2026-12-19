// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";
import { createApp, h } from "vue";
import { createPinia, setActivePinia } from "pinia";
import Save1stParty from "../popup/components/Save1stParty.vue";
import useStore from "../store";
import { SaveState } from "../common/SaveState";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import { Database } from "../common/model/Database";
import { Group } from "../common/model/Group";

const STUBS = ["v-tooltip", "v-select", "v-text-field", "v-textarea", "v-btn", "v-checkbox", "v-spacer", "FieldEditor", "EntryAddition", "GroupTree"];
const flushPromises = () => new Promise(resolve => setTimeout(resolve, 0));

// Bearbeiten-Fenster: neue KeePass-Platzhalter schon am Feld melden und Speichern sperren
describe("Bearbeiten-Fenster: KeePass-Platzhalter", () => {
    async function mountWith(props: Record<string, unknown>, user: string, storedUser: string) {
        (globalThis as any).chrome.tabs = { query: vi.fn(async () => [{ url: "about:blank" }]) };
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async () => null);
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        const db = new Database({ fileName: "db.kdbx", root: new Group({ uuid: "root", title: "Root" }) } as any);
        const state = new SaveState();
        const field = new Field({ uuid: "f1", name: "KeePass username", type: "text", value: user, resetValue: storedUser, locators: [] } as any);
        state.newEntry = new Entry({ uuid: "e1", title: "Shop", URLs: ["https://shop.example/"], fields: [field], database: db } as any);
        state.titleResetValue = "Shop";
        store.updateSaveState(state, false);
        const host = document.createElement("div");
        document.body.appendChild(host);
        const app = createApp(Save1stParty, props);
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const vm = app.mount(host) as any;
        await flushPromises();
        return { vm, store, field };
    }

    it("neuer Eintrag: Verweis im Benutzernamen wird gemeldet, Weiter ist gesperrt", async () => {
        const { vm, field } = await mountWith({}, "{REF:P@T:Bank}", "");
        expect(vm.fieldPlaceholder(field)).toBe(true);
        expect(vm.hasNewPlaceholder).toBe(true);
    });

    it("vorhandener Eintrag: schon gespeicherter Verweis bleibt erlaubt, ein neuer nicht", async () => {
        const kept = await mountWith({ editingExisting: true }, "{REF:U@T:Original_1}", "{REF:U@T:Original_1}");
        expect(kept.vm.hasNewPlaceholder).toBe(false);
        const changed = await mountWith({ editingExisting: true }, "{REF:P@T:Bank}", "{REF:U@T:Original_1}");
        expect(changed.vm.hasNewPlaceholder).toBe(true);
    });

    it("Titel und Adressen werden ebenso geprüft, gewöhnliche Klammern nicht", async () => {
        const { vm, store } = await mountWith({}, "a{b}c", "");
        expect(vm.hasNewPlaceholder).toBe(false);
        vm.setTitle("{TITLE}");
        expect(vm.titlePlaceholder).toBe(true);
        vm.setTitle("Shop");
        vm.setUrl(0, "https://shop.example/{S:pfad}");
        expect(store.saveState.newEntry.URLs[0]).toContain("{S:pfad}");
        expect(vm.hasNewPlaceholder).toBe(true);
    });
});
