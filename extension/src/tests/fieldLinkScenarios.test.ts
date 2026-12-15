// @vitest-environment jsdom
import { describe, expect, it, vi } from "vitest";
import { createApp, defineComponent, h } from "vue";
import { createPinia, setActivePinia } from "pinia";
import EntryAddition from "../popup/components/EntryAddition.vue";
import Save1stParty from "../popup/components/Save1stParty.vue";
import { addPageField } from "../popup/addPageField";
import { requestExtraEdit } from "../popup/extras";
import { Entry } from "../common/model/Entry";
import { Field } from "../common/model/Field";
import useStore from "../store";

// "Dieses Feld zum Eintrag hinzufügen" mit vorhandenen Stringfeldern (#70): alle Abläufe im Bearbeiten-Fenster mit der
// echten Logik von EntryAddition und Save1stParty (Feldliste, Verknüpfen, Umbenennen, Lösen, Löschen, Entwurf)

const STUBS = ["v-tooltip", "v-select", "v-text-field", "v-textarea", "v-btn", "v-checkbox", "v-spacer", "v-radio-group", "v-radio"];
Element.prototype.scrollIntoView ??= () => undefined;
const wait = (ms = 0) => new Promise(resolve => setTimeout(resolve, ms));
const S0 = Save1stParty as any;
const S = S0.methods;

type Extra = { name: string; value: string; isProtected?: boolean; linked?: boolean; fieldId?: string; fieldName?: string };

function stored(name: string, id: string, value: string): Field {
    return new Field({ name, value, type: "text", inString: true, locators: [{ id, name: id, type: "text" } as any] });
}

function pageField(name: string, id: string, value: string): Field {
    return new Field({ name, value, type: "text", locators: [{ id, name: id, type: "text" } as any] });
}

async function open(opts: { extras: Extra[]; storedFields?: Field[]; page: Field; state?: any }) {
    const calls: any[] = [];
    (globalThis as any).chrome.runtime.sendMessage = vi.fn(async (msg: any) => {
        if (msg.keepassferry === "getEntryExtras") {
            return { fields: opts.extras.map(e => ({ ...e })), attachments: [], notes: "" };
        }
        if (msg.keepassferry === "getEntryFieldValue") return opts.extras.find(e => e.name === msg.name)?.value ?? null;
        if (msg.keepassferry === "connectionStatus") return { fieldProtection: true };
        calls.push(msg);
        return true;
    });
    const pinia = createPinia();
    setActivePinia(pinia);
    const store = useStore();
    if (opts.state) {
        // Popup wieder geöffnet: Bearbeiten-Zustand von vorher
        store.saveState = { ...opts.state, newEntry: new Entry({ ...opts.state.newEntry, fields: opts.state.newEntry.fields.map((f: any) => new Field(f)) }) };
    } else {
        const entry = new Entry({ uuid: "E1", title: "Bank", fields: addPageField(opts.storedFields ?? [], opts.page) });
        const added = entry.fields.find(f => f.fromPage);
        store.saveState = { ...store.saveState, newEntry: entry, titleResetValue: "Bank", lastActiveAt: new Date(), additionDraft: null } as any;
        // wie SelectionSave.showEditor: Formular des übernommenen Felds gleich öffnen
        if (added) requestExtraEdit("E1", "page:" + added.uuid);
        else requestExtraEdit("E1", "loc:" + JSON.stringify([opts.page.locators[0].id, opts.page.locators[0].name]));
    }

    const Harness = defineComponent({
        data: () => ({ pendingRemoval: [] as string[], linkReplaced: {} as Record<string, string[]>, additionEditing: false, originalFieldCount: 0, originalUrls: "[]" }),
        computed: {
            editingExisting: () => true,
            entryChanged: (S0 as any).computed.entryChanged,
            saveState: () => useStore().saveState,
            pageFields: function () {
                return (this.saveState.newEntry.fields as Field[]).filter(f => f.fromPage);
            }
        },
        created: function () {
            this.originalFieldCount = this.storedFieldCount();
            this.originalUrls = JSON.stringify(this.saveState.newEntry.URLs ?? []);
        },
        methods: {
            updateSaveState: (s: any) => useStore().updateSaveState(s),
            fieldValueChanged: S.fieldValueChanged,
            fieldLinked: S.fieldLinked,
            storedFieldToggled: S.storedFieldToggled,
            storedFieldRenamed: S.storedFieldRenamed,
            fieldDeleted: S.fieldDeleted,
            pageFieldDiscarded: S.pageFieldDiscarded,
            storedFieldCount: S.storedFieldCount
        },
        render: function () {
            return h(EntryAddition, {
                ref: "addition",
                uuid: "E1",
                dbFileName: "db.kdbx",
                title: "Bank",
                pageFields: this.pageFields,
                removedPageFields: this.pendingRemoval,
                onEditing: (v: boolean) => (this.additionEditing = v),
                onPageFieldChanged: this.fieldValueChanged,
                onPageFieldToggled: (u: string) => this.fieldDeleted({ uuid: u }),
                onPageFieldLinked: this.fieldLinked,
                onStoredFieldRenamed: this.storedFieldRenamed,
                onStoredFieldToggled: this.storedFieldToggled,
                onPageFieldDiscarded: this.pageFieldDiscarded
            });
        }
    });
    const app = createApp(Harness);
    app.config.globalProperties.$i18n = (k: string, a?: string[]) => (a?.length ? k + ":" + a.join("|") : k);
    app.use(pinia);
    for (const name of STUBS) app.component(name, { render: () => h("div") });
    const parent = app.mount(document.createElement("div")) as any;
    await wait(20);
    const vm = parent.$refs.addition;
    const list = () => (vm.rows as any[]).map(r => {
        const badge = r.stringName ? (r.pageFieldUuid ? "Wird verknüpft" : "Verknüpft")
            : r.linked && !r.unlink ? "Verknüpft"
                : r.isNew ? "Neu"
                    : r.newValue !== undefined || r.newName !== undefined || r.unlink ? "Geändert" : "";
        return [r.newName ?? r.name, r.sub, badge];
    });
    // Was mit "Speichern" an das Plugin geht: Aufrufe von commit, dann die Formularfelder von UpdateEntry
    const save = async () => {
        await vm.commit();
        const fields = (useStore().saveState.newEntry.fields as Field[]).filter(f => !parent.pendingRemoval.includes(f.uuid));
        return {
            calls,
            fields: fields.map(f => {
                const dto = Field.toPluginFieldDTO(f, false);
                return { displayName: dto.displayName, id: dto.id, value: dto.value, stringName: dto.stringName };
            })
        };
    };
    return { vm, parent, list, save, unmount: () => app.unmount(), store: useStore() };
}

describe("Feld der Seite einem Stringfeld zuordnen: Abläufe", () => {
    it("1 kein gleichnamiges Feld: neues Stringfeld, Formular offen, Speichern erst nach Übernehmen", async () => {
        const t = await open({ extras: [{ name: "Kundennummer", value: "ABCDE" }], page: pageField("Postleitzahl", "plz", "94539") });
        expect(t.vm.editing?.key).toMatch(/^page:/);
        expect(t.parent.additionEditing).toBe(true);
        expect([t.vm.editLink, t.vm.editName, t.vm.editValue]).toEqual(["", "Postleitzahl", "94539"]);
        expect(t.list()).toEqual([["Kundennummer", "ABCDE", ""], ["Postleitzahl", "94539", "Neu"]]);
        t.vm.applyEdit();
        await wait();
        expect(t.parent.additionEditing).toBe(false);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Postleitzahl", id: "plz", value: "94539", stringName: undefined }]);
        t.unmount();
    });

    it("2 gleichnamiges Feld: Formular schlägt es vor, Liste ändert sich erst mit Übernehmen, Wert aus KeePass bleibt", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        expect([t.vm.editLink, t.vm.editName, t.vm.editValue]).toEqual(["Postleitzahl", "Postleitzahl", "94469"]);
        expect(t.vm.$i18n).toBeDefined();
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", "Wird verknüpft"]]);
        const s = await t.save();
        // Wert unverändert, nur die id plz wird dem Stringfeld zugeordnet
        expect(s.fields).toEqual([{ displayName: "Postleitzahl", id: "plz", value: "94469", stringName: "Postleitzahl" }]);
        expect(s.calls).toEqual([]);
        t.unmount();
    });

    it("3 gleichnamiges Feld, Inhalt im Formular geändert: neuer Wert landet im Stringfeld", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        t.vm.editValue = "94539";
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94539", "Wird verknüpft"]]);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Postleitzahl", id: "plz", value: "94539", stringName: "Postleitzahl" }]);
        t.unmount();
    });

    it("4 auf Neues Stringfeld umgestellt: Übernehmen legt Postleitzahl (2) mit dem Wert der Seite an", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        await t.vm.editLinkChanged("");
        expect([t.vm.editName, t.vm.editValue]).toEqual(["Postleitzahl (2)", "94539"]);
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Postleitzahl (2)", id: "plz", value: "94539", stringName: undefined }]);
        t.unmount();
    });

    it("5 nach dem Hinzufügen gleich X: das Hinzufügen ist zurückgenommen, alter Stand", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        expect(t.parent.entryChanged).toBe(true);
        await t.vm.editLinkChanged("");
        t.vm.cancelEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""]]);
        // nichts mehr zu speichern
        expect(t.parent.entryChanged).toBe(false);
        expect(t.parent.additionEditing).toBe(false);
        const s = await t.save();
        expect(s.fields).toEqual([]);
        t.unmount();
    });

    it("5b später mit dem Stift Wert aus umgestellt, dann X: Stand von vor dem Öffnen", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        t.vm.applyEdit();
        await wait();
        await t.vm.startEdit(t.vm.rows.find((r: any) => r.pageFieldUuid));
        await t.vm.editLinkChanged("");
        expect(t.list()).toEqual([["Postleitzahl", "94469", "Wird verknüpft"]]);
        t.vm.cancelEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", "Wird verknüpft"]]);
        // und umgekehrt: als neues Stringfeld übernommen, verknüpft, X: wieder neues Stringfeld
        await t.vm.startEdit(t.vm.rows.find((r: any) => r.pageFieldUuid));
        await t.vm.editLinkChanged("");
        t.vm.applyEdit();
        await wait();
        await t.vm.startEdit(t.vm.rows.find((r: any) => r.pageFieldUuid));
        await t.vm.editLinkChanged("Postleitzahl");
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        t.vm.cancelEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Postleitzahl (2)", id: "plz", value: "94539", stringName: undefined }]);
        t.unmount();
    });

    it("5c bekanntes Feld mit anderem Wert hinzugefügt, X: alter Wert bleibt, nichts zu speichern", async () => {
        const t = await open({
            extras: [{ name: "Kundennummer", value: "ABCDE", linked: true, fieldId: "kdnr" }],
            storedFields: [stored("Kundennummer", "kdnr", "ABCDE")],
            page: pageField("Kundennummer", "kdnr", "XYZ")
        });
        t.vm.cancelEdit();
        await wait();
        expect(t.list()).toEqual([["Kundennummer", "ABCDE", "Verknüpft"]]);
        expect(t.parent.entryChanged).toBe(false);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Kundennummer", id: "kdnr", value: "ABCDE", stringName: undefined }]);
        t.unmount();
    });

    it("6 Neues Stringfeld übernommen, später wieder verknüpft: kein erneuter Vorschlag dazwischen", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        await t.vm.editLinkChanged("");
        t.vm.applyEdit();
        await wait();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", ""], ["Postleitzahl (2)", "94539", "Neu"]]);
        await t.vm.startEdit(t.vm.rows.find((r: any) => r.pageFieldUuid));
        expect([t.vm.editLink, t.vm.editName, t.vm.editValue]).toEqual(["", "Postleitzahl (2)", "94539"]);
        await t.vm.editLinkChanged("Postleitzahl");
        expect([t.vm.editName, t.vm.editValue]).toEqual(["Postleitzahl", "94469"]);
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Postleitzahl", "94469", "Wird verknüpft"]]);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Postleitzahl (2)", id: "plz", value: "94469", stringName: "Postleitzahl" }]);
        t.unmount();
    });

    it("7 Name eines neuen Stringfelds, der schon vergeben ist: Übernehmen gesperrt", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        await t.vm.editLinkChanged("");
        t.vm.editName = "postleitzahl";
        expect(t.vm.editNameError).toBe("ferry_extras_field_name_taken");
        expect(t.vm.canApplyEdit).toBe(false);
        t.vm.editName = "PLZ Lieferadresse";
        expect(t.vm.canApplyEdit).toBe(true);
        t.vm.applyEdit();
        await wait();
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "PLZ Lieferadresse", id: "plz", value: "94539", stringName: undefined }]);
        t.unmount();
    });

    it("8 Feld mit neuer id auf schon verknüpftes Stringfeld umhängen: alte Zuordnung fällt weg, zurücknehmen geht", async () => {
        const t = await open({
            extras: [{ name: "Kundennummer", value: "ABCDE", linked: true, fieldId: "kdnr" }],
            storedFields: [stored("Kundennummer", "kdnr", "ABCDE")],
            page: pageField("Kunden-Nr.", "kundennr", "ABCDE")
        });
        expect(t.list()).toEqual([["Kundennummer", "ABCDE", "Verknüpft"], ["Kunden-Nr.", "ABCDE", "Neu"]]);
        const targets = t.vm.linkTargets(t.vm.editing);
        expect(targets[1]).toMatchObject({ value: "Kundennummer", subtitle: "ferry_extras_value_from_relink:kdnr" });
        await t.vm.editLinkChanged("Kundennummer");
        t.vm.applyEdit();
        await wait();
        expect(t.parent.pendingRemoval.length).toBe(1);
        let s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Kunden-Nr.", id: "kundennr", value: "ABCDE", stringName: "Kundennummer" }]);
        // wieder neues Stringfeld: alte Zuordnung kommt zurück
        await t.vm.startEdit(t.vm.rows.find((r: any) => r.pageFieldUuid));
        await t.vm.editLinkChanged("");
        t.vm.applyEdit();
        await wait();
        expect(t.parent.pendingRemoval).toEqual([]);
        s = await t.save();
        expect(s.fields.map(f => [f.displayName, f.id, f.stringName])).toEqual([["Kundennummer", "kdnr", undefined], ["Kunden-Nr.", "kundennr", undefined]]);
        t.unmount();
    });

    it("9 schon gespeichertes Feld mit gleichem Wert erneut hinzugefügt: Formular des verknüpften Stringfelds öffnet", async () => {
        const t = await open({
            extras: [{ name: "test", value: "test2", linked: true, fieldId: "pin" }],
            storedFields: [stored("test", "pin", "test2")],
            page: pageField("Online-PIN", "pin", "test2")
        });
        expect(t.vm.editing?.key).toBe("f:test");
        expect(t.list()).toEqual([["test", "test2", "Verknüpft"]]);
        t.unmount();
    });

    it("10 verknüpftes Stringfeld umbenennen: Plugin benennt um, Formularfeld zeigt auf den neuen Namen", async () => {
        const t = await open({
            extras: [{ name: "test", value: "test2", linked: true, fieldId: "pin" }],
            storedFields: [stored("test", "pin", "test2")],
            page: pageField("Online-PIN", "pin", "test2")
        });
        t.vm.editName = "Online-PIN";
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Online-PIN", "test2", "Verknüpft"]]);
        const s = await t.save();
        expect(s.calls).toEqual([{ uuid: "E1", dbFileName: "db.kdbx", keepassferry: "renameEntryField", name: "test", newName: "Online-PIN" }]);
        expect(s.fields).toEqual([{ displayName: "Online-PIN", id: "pin", value: "test2", stringName: undefined }]);
        t.unmount();
    });

    it("11 unter Wert aus gewähltes Feld umbenennen: erst umbenennen, dann verknüpft das Feld der Seite mit dem neuen Namen", async () => {
        const t = await open({ extras: [{ name: "test", value: "test2" }], page: pageField("Online-PIN", "pin", "") });
        await t.vm.editLinkChanged("test");
        expect([t.vm.editName, t.vm.editValue]).toEqual(["test", "test2"]);
        t.vm.editName = "Online-PIN";
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["Online-PIN", "test2", "Wird verknüpft"]]);
        const s = await t.save();
        expect(s.calls.map(c => [c.keepassferry, c.name, c.newName])).toEqual([["renameEntryField", "test", "Online-PIN"]]);
        expect(s.fields).toEqual([{ displayName: "Online-PIN", id: "pin", value: "test2", stringName: "Online-PIN" }]);
        t.unmount();
    });

    it("12 Verknüpfung lösen: Formularfeld fällt weg, Stringfeld bleibt; Rückgängig hebt es auf", async () => {
        const t = await open({
            extras: [{ name: "test", value: "test2", linked: true, fieldId: "pin" }],
            storedFields: [stored("test", "pin", "test2")],
            page: pageField("Online-PIN", "pin", "test2")
        });
        t.vm.editUnlink = true;
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["test", "test2", "Geändert"]]);
        let s = await t.save();
        expect(s.fields).toEqual([]);
        expect(s.calls).toEqual([]);
        await t.vm.startEdit(t.vm.rows[0]);
        expect(t.vm.editUnlink).toBe(true);
        t.vm.editUnlink = false;
        t.vm.applyEdit();
        await wait();
        s = await t.save();
        expect(s.fields.length).toBe(1);
        t.unmount();
    });

    it("13 verknüpftes Stringfeld löschen: Formularfeld fällt mit weg; Zurücknehmen behält beides", async () => {
        const t = await open({
            extras: [{ name: "test", value: "test2", linked: true, fieldId: "pin" }],
            storedFields: [stored("test", "pin", "test2")],
            page: pageField("Online-PIN", "pin", "test2")
        });
        t.vm.editing = null;
        t.vm.toggleRow(t.vm.rows[0]);
        await wait();
        let s = await t.save();
        expect(s.calls.map(c => [c.keepassferry, c.kind, c.name])).toEqual([["removeEntryExtra", "field", "test"]]);
        expect(s.fields).toEqual([]);
        t.vm.toggleRow(t.vm.rows[0]);
        await wait();
        s.calls.length = 0;
        s = await t.save();
        expect(s.calls).toEqual([]);
        expect(s.fields.length).toBe(1);
        t.unmount();
    });

    it("14 Popup zu bei offenem Formular (Neues Stringfeld gewählt): beim Öffnen wieder genauso da", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        await t.vm.editLinkChanged("");
        t.vm.editName = "PLZ alt";
        await wait(300);
        const state = JSON.parse(JSON.stringify(t.store.saveState));
        t.unmount();

        const pinia = createPinia();
        setActivePinia(pinia);
        const again = await open({
            extras: [{ name: "Postleitzahl", value: "94469" }],
            page: pageField("Postleitzahl", "plz", "94539"),
            state
        });
        expect([again.vm.editLink, again.vm.editName, again.vm.editValue]).toEqual(["", "PLZ alt", "94539"]);
        again.unmount();
    });
    it("15 geschütztes gleichnamiges Feld: Punkte in der Liste, Wert wird fürs Formular aus KeePass geholt", async () => {
        const t = await open({ extras: [{ name: "PIN", value: "4711", isProtected: true }], page: pageField("PIN", "pin", "9999") });
        expect([t.vm.editLink, t.vm.editValue]).toEqual(["PIN", "4711"]);
        t.vm.applyEdit();
        await wait();
        expect(t.list()).toEqual([["PIN", "••••••••", "Wird verknüpft"]]);
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "PIN", id: "pin", value: "4711", stringName: "PIN" }]);
        t.unmount();
    });

    it("16 bekanntes Feld mit anderem Wert: Zeile Geändert, kein Wert aus", async () => {
        const t = await open({
            extras: [{ name: "Kundennummer", value: "ABCDE", linked: true, fieldId: "kdnr" }],
            storedFields: [stored("Kundennummer", "kdnr", "ABCDE")],
            page: pageField("Kundennummer", "kdnr", "XYZ")
        });
        expect(t.vm.editing?.pageLinkable).toBe(false);
        expect(t.vm.editValue).toBe("XYZ");
        t.vm.applyEdit();
        await wait();
        const s = await t.save();
        expect(s.fields).toEqual([{ displayName: "Kundennummer", id: "kdnr", value: "XYZ", stringName: undefined }]);
        t.unmount();
    });

    it("17 verknüpftes Feld von der Seite wieder entfernt: nichts wird gespeichert, Stringfeld bleibt sichtbar", async () => {
        const t = await open({ extras: [{ name: "Postleitzahl", value: "94469" }], page: pageField("Postleitzahl", "plz", "94539") });
        t.vm.editing = null;
        await wait();
        t.vm.toggleRow(t.vm.rows.find((r: any) => r.pageFieldUuid));
        await wait();
        const s = await t.save();
        expect(s.fields).toEqual([]);
        expect(t.vm.rows.map((r: any) => [r.name, r.sub, !!r.removed])).toEqual([["Postleitzahl", "94469", false], ["Postleitzahl", "94539", true]]);
        t.unmount();
    });
});
