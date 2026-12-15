using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KeePassFerry.Models.Shared;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Feld der Seite mit vorhandenem Stringfeld verknüpfen ("Wert aus" in der Erweiterung, #70): wie bei einem
    /// wiedererkannten Feld gilt der Wert der Seite, ein leerer ändert nichts; kein doppeltes Stringfeld
    /// </summary>
    [TestClass]
    public class StringLinkTests
    {
        private static PwEntry EntryWith(string name, string value, bool isProtected = false)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(name, new ProtectedString(isProtected, value));
            return e;
        }

        private static Field PageField(string valuePath, string value)
        {
            return new Field
            {
                Name = "plz",
                ValuePath = valuePath,
                Value = value,
                Type = FieldType.Text,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch("plz", "plz", "text", null) }
            };
        }

        [TestMethod]
        public void Linked_TakesPageValue()
        {
            var e = EntryWith("Postleitzahl", "94469");
            var f = PageField("Postleitzahl", "12345");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("12345", e.Strings.ReadSafe("Postleitzahl"));
            Assert.AreEqual("Postleitzahl", f.ValuePath);
            Assert.AreEqual("Postleitzahl", f.Name);
            Assert.IsNull(f.Value);
            Assert.IsFalse(e.Strings.Exists("plz"));
        }

        [TestMethod]
        public void Linked_EmptyStringTakesPageValue_KeepsProtection()
        {
            var e = EntryWith("PIN", "", true);
            var f = PageField("PIN", "4711");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("4711", e.Strings.ReadSafe("PIN"));
            Assert.IsTrue(e.Strings.Get("PIN").IsProtected);
            Assert.AreEqual("PIN", f.ValuePath);
        }

        [TestMethod]
        public void Linked_EmptyPageValue_KeepsKeePassValue()
        {
            var e = EntryWith("Postleitzahl", "94469");
            var f = PageField("Postleitzahl", "");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("94469", e.Strings.ReadSafe("Postleitzahl"));
            Assert.AreEqual("Postleitzahl", f.ValuePath);
        }

        [TestMethod]
        public void Linked_MissingString_BecomesNewString()
        {
            var e = new PwEntry(true, true);
            var f = PageField("Postleitzahl", "12345");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("plz", f.ValuePath);
            Assert.AreEqual("12345", e.Strings.ReadSafe("plz"));
        }

        [TestMethod]
        public void Linked_ReservedName_IsNotLinked()
        {
            var e = EntryWith("otp", "otpauth://totp/x?secret=ABC");
            var f = PageField("otp", "999999");
            FerryService.MoveExtraFieldsToStrings(e, new[] { f }, null);
            Assert.AreEqual("otpauth://totp/x?secret=ABC", e.Strings.ReadSafe("otp"));
            Assert.AreEqual("plz", f.ValuePath);
        }
    }
}
