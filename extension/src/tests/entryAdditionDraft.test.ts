// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";
import { createApp, h } from "vue";
import { createPinia, setActivePinia } from "pinia";
import EntryAddition from "../popup/components/EntryAddition.vue";
import useStore from "../store";

const STUBS = ["v-tooltip", "v-select", "v-text-field", "v-textarea", "v-btn", "v-checkbox", "v-spacer", "v-radio-group", "v-radio"];
Element.prototype.scrollIntoView ??= () => undefined;
const wait = (ms = 0) => new Promise(resolve => setTimeout(resolve, ms));

// #54: "Hinzufügen" übersteht ein Schließen des Popups (Entwurf im Bearbeiten-Zustand)
describe("EntryAddition: Entwurf", () => {
    function mount(props: Record<string, unknown>) {
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: { keepassferry: string }) =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [{ name: "PIN", isProtected: false, value: "1" }], attachments: [], notes: "" }
                : null
        );
        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date() } as any;
        const host = document.createElement("div");
        document.body.appendChild(host);
        const app = createApp(EntryAddition, props);
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        return { vm: app.mount(host) as any, store, unmount: () => { app.unmount(); host.remove(); } };
    }

    it("merkt offenes Hinzufügen, Eingaben, Vorgemerktes und Entfernungen", async () => {
        const w = mount({ uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        await wait();
        w.vm.openAdd();
        w.vm.kind = "custom";
        w.vm.name = "Kundennummer";
        w.vm.value = "4711";
        w.vm.staged.push({ key: "s1", type: "field", name: "Frage", sub: "x", isNew: true, value: "Antwort" });
        w.vm.existing.find((r: any) => r.key === "f:PIN").removed = true;
        await wait(300);
        const d = w.store.saveState.additionDraft;
        expect(d.uuid).toBe("u1");
        expect([d.adding, d.kind, d.name, d.value]).toEqual([true, "custom", "Kundennummer", "4711"]);
        expect(d.staged.map((r: any) => r.value)).toEqual(["Antwort"]);
        expect(d.changes).toEqual([{ key: "f:PIN", removed: true, newValue: undefined, newProtect: undefined }]);
        w.unmount();
    });

    it("stellt den Entwurf beim nächsten Öffnen wieder her, nur für denselben Eintrag", async () => {
        const draft = {
            uuid: "u1", adding: true, kind: "custom", name: "Kundennummer", value: "4711", protect: false, imageName: "",
            staged: [{ key: "s1", type: "field", name: "Frage", sub: "x", isNew: true, value: "Antwort" }],
            changes: [{ key: "f:PIN", removed: true }]
        };
        const w = mount({ uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        w.unmount();
        const again = mount({ uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        again.unmount();

        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date(), additionDraft: draft } as any;
        const host = document.createElement("div");
        const app = createApp(EntryAddition, { uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const vm = app.mount(host) as any;
        await wait();
        expect([vm.adding, vm.name, vm.value]).toEqual([true, "Kundennummer", "4711"]);
        expect(vm.staged.map((r: any) => r.value)).toEqual(["Antwort"]);
        expect(vm.existing.find((r: any) => r.key === "f:PIN").removed).toBe(true);
        app.unmount();

        // Anderer Eintrag: kein Entwurf
        const other = createApp(EntryAddition, { uuid: "u2", dbFileName: "db.kdbx", title: "T" });
        other.config.globalProperties.$i18n = (k: string) => k;
        other.use(pinia);
        for (const name of STUBS) other.component(name, { render: () => h("div") });
        const vm2 = other.mount(document.createElement("div")) as any;
        await wait();
        expect([vm2.adding, vm2.value, vm2.staged.length]).toEqual([false, "", 0]);
        other.unmount();
    });
    it("merkt ein offenes Stift-Formular samt Eingaben und öffnet es wieder", async () => {
        const w = mount({ uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        await wait();
        await w.vm.startEdit(w.vm.existing.find((r: any) => r.key === "f:PIN"));
        w.vm.editValue = "2";
        w.vm.editName = "Online-PIN";
        await wait(300);
        const d = w.store.saveState.additionDraft;
        expect(d.edit).toEqual({ key: "f:PIN", value: "2", link: "", name: "Online-PIN", protect: false, unlink: false, fromAdd: false });
        w.unmount();

        const pinia = createPinia();
        setActivePinia(pinia);
        const store = useStore();
        store.saveState = { ...store.saveState, lastActiveAt: new Date(), additionDraft: { ...d, staged: [], changes: [] } } as any;
        const app = createApp(EntryAddition, { uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const vm = app.mount(document.createElement("div")) as any;
        await wait(50);
        expect(vm.editing?.key).toBe("f:PIN");
        expect([vm.editValue, vm.editName]).toEqual(["2", "Online-PIN"]);
        app.unmount();
    });
});

// #84: Schlüssel von KeeOtp oder KeeTrayTOTP lässt sich unverändert übernehmen und wird dabei umgewandelt
describe("EntryAddition: altes Einmalcode-Format", () => {
    const uri = "otpauth://totp/T?secret=GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";
    async function open(otpLegacy: boolean | undefined) {
        (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: { keepassferry: string }) =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [], attachments: [], notes: "", hasOtp: true, historyKept: true, otpLegacy }
                : msg.keepassferry === "getEntryOtpUri" ? uri : null
        );
        const pinia = createPinia();
        setActivePinia(pinia);
        const app = createApp(EntryAddition, { uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const host = document.createElement("div");
        const vm = app.mount(host) as any;
        await wait();
        await vm.startReplaceOtp(vm.existing.find((r: any) => r.type === "otp"));
        await wait();
        return { vm, host, app };
    }

    it.each([[true, true], [false, false], [undefined, false]])("otpLegacy %s: Übernehmen %s", async (legacy, allowed) => {
        const { vm, host, app } = await open(legacy);
        expect(vm.value).toBe(uri);
        expect(vm.canAdd).toBe(allowed);
        expect(host.textContent.includes("ferry_add_totp_legacy")).toBe(allowed);
        app.unmount();
    });
});
