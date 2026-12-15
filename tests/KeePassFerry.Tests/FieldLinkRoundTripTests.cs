using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KeePassFerry.Models.Shared;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Gegenstück zu fieldLinkScenarios.test.ts der Erweiterung: Felder, wie sie die Erweiterung nach den Abläufen schickt
    /// (Name = displayName, ValuePath = stringName oder "."), mit den gespeicherten Formularfeldern davor
    /// </summary>
    [TestClass]
    public class FieldLinkRoundTripTests
    {
        private static Field Incoming(string displayName, string id, string value, string stringName = null)
        {
            return new Field
            {
                Name = displayName,
                ValuePath = string.IsNullOrEmpty(stringName) ? "." : stringName,
                Value = value,
                Type = FieldType.Text,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch(id, id, "text", null) }
            };
        }

        private static Field Saved(string name, string id, string valuePath)
        {
            return new Field
            {
                Name = name,
                ValuePath = valuePath,
                Type = FieldType.Text,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch(id, id, "text", null) }
            };
        }

        private static PwEntry Entry(params string[] nameValue)
        {
            var e = new PwEntry(true, true);
            for (int i = 0; i < nameValue.Length; i += 2) e.Strings.Set(nameValue[i], new ProtectedString(false, nameValue[i + 1]));
            return e;
        }

        [TestMethod]
        public void SameName_Linked_KeepsKeePassValue()
        {
            var e = Entry("Postleitzahl", "94469");
            var f = Incoming("Postleitzahl", "plz", "94469", "Postleitzahl");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("94469", e.Strings.ReadSafe("Postleitzahl"));
            Assert.AreEqual("Postleitzahl", f.ValuePath);
            Assert.IsFalse(e.Strings.Exists("Postleitzahl (2)"));
        }

        [TestMethod]
        public void NewStringInsteadOfLink_GetsOwnName()
        {
            var e = Entry("Postleitzahl", "94469");
            var f = Incoming("Postleitzahl (2)", "plz", "94539");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("94469", e.Strings.ReadSafe("Postleitzahl"));
            Assert.AreEqual("94539", e.Strings.ReadSafe("Postleitzahl (2)"));
            Assert.AreEqual("Postleitzahl (2)", f.ValuePath);
        }

        [TestMethod]
        public void Relink_NewId_OldFieldDropped_NoSecondString()
        {
            var e = Entry("Kundennummer", "ABCDE");
            var previous = new[] { Saved("Kundennummer", "kdnr", "Kundennummer") };
            var f = Incoming("Kunden-Nr.", "kundennr", "ABCDE", "Kundennummer");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, previous);
            Assert.AreEqual("Kundennummer", f.ValuePath);
            Assert.IsFalse(e.Strings.Exists("Kunden-Nr."));
        }

        [TestMethod]
        public void RelinkUndone_OldFieldKept_NewFieldOwnString()
        {
            var e = Entry("Kundennummer", "ABCDE");
            var previous = new[] { Saved("Kundennummer", "kdnr", "Kundennummer") };
            var old = Incoming("Kundennummer", "kdnr", "ABCDE");
            var f = Incoming("Kunden-Nr.", "kundennr", "ABCDE");
            FerryService.MoveExtraFieldsToStrings(e, new[] { old, f }, previous);
            Assert.AreEqual("Kundennummer", old.ValuePath);
            Assert.AreEqual("Kunden-Nr.", f.ValuePath);
            Assert.AreEqual("ABCDE", e.Strings.ReadSafe("Kunden-Nr."));
        }

        [TestMethod]
        public void AfterRename_StoredFieldStaysOnRenamedString()
        {
            var e = Entry("test", "test2");
            var conf = new KeePassFerry.Models.Persistent.EntryConfigv1(MatchAccuracyMethod.Domain).ConvertToV2(new KeePassFerry.Models.GuidService());
            conf.Fields = new[] { Saved("test", "pin", "test") };
            e.SetFerryConfig(conf);
            Assert.IsTrue(FerryService.RenameString(e, "test", "Online-PIN", null));
            var previous = e.GetFerryConfigNormalised(MatchAccuracyMethod.Domain).Fields;
            var f = Incoming("Online-PIN", "pin", "test2");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, previous);
            Assert.AreEqual("Online-PIN", f.ValuePath);
            Assert.IsFalse(e.Strings.Exists("test"));
            Assert.IsFalse(e.Strings.Exists("Online-PIN (2)"));
        }

        [TestMethod]
        public void ProtectedLinked_SameValue_StaysProtected()
        {
            var e = new PwEntry(true, true);
            e.Strings.Set("PIN", new ProtectedString(true, "4711"));
            var f = Incoming("PIN", "pin", "4711", "PIN");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.IsTrue(e.Strings.Get("PIN").IsProtected);
            Assert.AreEqual("4711", e.Strings.ReadSafe("PIN"));
        }
    }
}
