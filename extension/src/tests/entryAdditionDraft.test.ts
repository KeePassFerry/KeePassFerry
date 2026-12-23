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

// #84: Schlüssel von KeeOtp oder KeeTrayTOTP mit einem Klick zum Umwandeln vormerken
describe("EntryAddition: altes Einmalcode-Format", () => {
    const URI = "otpauth://totp/T?secret=GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ&digits=6";
    async function open(otpLegacy: boolean | undefined, historyKept = true, uri = URI) {
        const sent = vi.fn(async (msg: { keepassferry: string }): Promise<unknown> =>
            msg.keepassferry === "getEntryExtras"
                ? { fields: [], attachments: [], notes: "", hasOtp: true, historyKept, otpLegacy }
                : msg.keepassferry === "getEntryOtpUri" ? uri : msg.keepassferry === "setTotp" ? { status: "ok" } : null
        );
        (globalThis as any).chrome.runtime.sendMessage = sent;
        const pinia = createPinia();
        setActivePinia(pinia);
        const app = createApp(EntryAddition, { uuid: "u1", dbFileName: "db.kdbx", title: "T" });
        app.config.globalProperties.$i18n = (k: string) => k;
        app.use(pinia);
        for (const name of STUBS) app.component(name, { render: () => h("div") });
        const host = document.createElement("div");
        const vm = app.mount(host) as any;
        await wait();
        const button = (label: string) => host.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`);
        return { vm, host, app, sent, button };
    }

    it.each([false, undefined])("kein Symbol bei otpLegacy %s", async legacy => {
        const { button, app } = await open(legacy);
        expect(button("ferry_otp_convert")).toBeNull();
        app.unmount();
    });

    it("merkt die Umwandlung vor, nimmt sie zurück und schreibt sie beim Speichern", async () => {
        const { vm, host, app, sent, button } = await open(true);
        expect(vm.hasChanges).toBe(false);
        button("ferry_otp_convert").click();
        await wait();
        expect(vm.hasChanges).toBe(true);
        expect(host.textContent).toContain("ferry_otp_converting");
        expect(button("ferry_otp_convert")).toBeNull();
        expect(sent.mock.calls.some(c => c[0].keepassferry === "setTotp")).toBe(false);

        button("ferry_extras_undo").click();
        await wait();
        expect(vm.hasChanges).toBe(false);
        expect(host.textContent).not.toContain("ferry_otp_converting");

        button("ferry_otp_convert").click();
        await wait();
        expect(await vm.commit()).toBe(true);
        expect(sent).toHaveBeenCalledWith({ uuid: "u1", dbFileName: "db.kdbx", keepassferry: "setTotp", uri: URI, overwrite: true });
        app.unmount();
    });

    it("ohne Chronik gesperrt", async () => {
        const { vm, app, sent, button } = await open(true, false);
        const b = button("ferry_otp_convert_needs_history");
        expect(b.getAttribute("aria-disabled")).toBe("true");
        b.click();
        await wait();
        expect(vm.hasChanges).toBe(false);
        expect(sent.mock.calls.some(c => c[0].keepassferry === "getEntryOtpUri")).toBe(false);
        app.unmount();
    });

    it("Steam: nur das Feld otp", async () => {
        const { host, app, button } = await open(true, true, URI + "&encoder=steam");
        button("ferry_otp_convert").click();
        await wait();
        expect(host.textContent).toContain("ferry_otp_converting_otp_only");
        app.unmount();
    });
});
