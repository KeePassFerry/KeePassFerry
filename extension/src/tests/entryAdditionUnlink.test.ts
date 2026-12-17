// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";
import { createApp, h, reactive } from "vue";
import { createPinia, setActivePinia } from "pinia";
import EntryAddition from "../popup/components/EntryAddition.vue";
import useStore from "../store";

const STUBS = ["v-tooltip", "v-select", "v-text-field", "v-textarea", "v-btn", "v-checkbox", "v-spacer", "v-radio-group", "v-radio"];
Element.prototype.scrollIntoView ??= () => undefined;
const wait = (ms = 0) => new Promise(resolve => setTimeout(resolve, ms));

// Verknüpfung eines gespeicherten Stringfelds lösen: Formularfelder entfernen, Wert bleiben
describe("EntryAddition: Verknüpfung lösen", () => {
    it("meldet die Formularfelder zum Entfernen und nimmt es zurück", async () => {
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: { keepassferry: string }) =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [{ name: "test", isProtected: false, value: "test2", linked: true, fieldId: "kdnr" }], attachments: [], notes: "" }
                : null
        );
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date(), additionDraft: null } as any;
        const emitted: any[] = [];
        const app = createApp({
            render: () => h(EntryAddition, { uuid: "u1", dbFileName: "db.kdbx", title: "T", onStoredFieldToggled: (c: any) => emitted.push(c) })
        });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const root = app.mount(document.createElement("div")) as any;
        await wait();
        const vm = root.$.subTree.component.proxy;
        const row = vm.existing.find((r: any) => r.key === "f:test");
        await vm.startEdit(row);
        vm.editUnlink = true;
        vm.applyEdit();
        expect(row.unlink).toBe(true);
        expect(emitted.at(-1)).toEqual({ name: "test", removed: true, linkedId: "kdnr", linkedName: undefined });
        expect(row.removed).toBeFalsy();

        await vm.startEdit(row);
        expect(vm.editUnlink).toBe(true);
        vm.editUnlink = false;
        vm.applyEdit();
        expect(row.unlink).toBeUndefined();
        expect(emitted.at(-1).removed).toBe(false);
        app.unmount();
    });
    it("schlägt für ein neues Stringfeld einen freien Namen vor", async () => {
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: { keepassferry: string }) =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [{ name: "Postleitzahl", isProtected: false, value: "94469" }, { name: "Postleitzahl (2)", isProtected: false, value: "1" }], attachments: [], notes: "" }
                : null
        );
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date(), additionDraft: null } as any;
        const app = createApp(EntryAddition, { uuid: "u2", dbFileName: "db.kdbx", title: "T" });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const vm = app.mount(document.createElement("div")) as any;
        await wait();
        expect(vm.freeStringName("postleitzahl")).toBe("postleitzahl (3)");
        expect(vm.freeStringName("PLZ")).toBe("PLZ");
        app.unmount();
    });
    it("zeigt die Wahl unter \"Wert aus\" schon in der Liste, ändert die Liste erst mit Übernehmen", async () => {
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: { keepassferry: string }) =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [{ name: "Postleitzahl", isProtected: false, value: "94469" }], attachments: [], notes: "" }
                : null
        );
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date(), additionDraft: null } as any;
        const state = reactive({
            fields: [{ uuid: "p1", name: "Postleitzahl", type: "text", value: "123", locators: [{ id: "plz", name: "plz" }], fromPage: true } as any]
        });
        const links: any[] = [];
        const app = createApp({
            render: () => h(EntryAddition, {
                uuid: "u3", dbFileName: "db.kdbx", title: "T", pageFields: state.fields,
                onPageFieldLinked: (c: any) => {
                    links.push(c);
                    state.fields = state.fields.map(f => (f.uuid === c.uuid
                        ? {
                            ...f,
                            stringName: c.stringName || undefined,
                            offeredValue: f.offeredValue ?? f.value,
                            value: c.stringName ? "" : (f.offeredValue ?? f.value)
                        }
                        : f));
                }
            })
        });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const root = app.mount(document.createElement("div")) as any;
        await wait();
        const vm = root.$.subTree.component.proxy;
        // nichts automatisch verknüpft: vorhandenes Feld unverändert, das neue als eigenes
        expect(links).toEqual([]);
        expect(vm.rows.map((r: any) => [r.name, r.sub, !!r.stringName])).toEqual([["Postleitzahl", "94469", false], ["Postleitzahl (2)", "123", false]]);

        // Formular schlägt das gleichnamige Feld vor
        await vm.startEdit(vm.rows.find((r: any) => r.key === "page:p1"));
        expect(vm.editLink).toBe("Postleitzahl");
        expect(vm.editValue).toBe("94469");
        await vm.editLinkChanged("");
        expect(vm.editValue).toBe("123");
        await vm.editLinkChanged("Postleitzahl");
        // Liste ändert sich erst mit Übernehmen
        expect(links).toEqual([]);
        vm.applyEdit();
        await wait();
        expect(links.at(-1)).toMatchObject({ uuid: "p1", stringName: "Postleitzahl" });
        expect(vm.rows.map((r: any) => [r.name, r.sub, !!r.stringName])).toEqual([["Postleitzahl", "94469", true]]);
        app.unmount();
    });
});
