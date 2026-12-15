using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KeePassFerry.Models;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Eigenes Feld in der Erweiterung umbenennen: Wert und Schutz bleiben, Formularfelder mit "Wert aus" zeigen auf den
    /// neuen Namen; Standardfelder, interne Felder und vorhandene Namen bleiben unberührt
    /// </summary>
    [TestClass]
    public class StringRenameTests
    {
        private static PwEntry EntryLinkedTo(string name, string value, bool isProtected = false)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(name, new ProtectedString(isProtected, value));
            var f = new Field
            {
                Name = name,
                ValuePath = name,
                Type = FieldType.Password,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch("pin", "pin", "password", null) }
            };
            var conf = new EntryConfigv1(MatchAccuracyMethod.Domain).ConvertToV2(new GuidService());
            conf.Fields = new[] { f };
            e.SetFerryConfig(conf);
            return e;
        }

        private static Field FirstField(PwEntry e)
        {
            return e.GetFerryConfigNormalised(MatchAccuracyMethod.Domain).Fields[0];
        }

        [TestMethod]
        public void Rename_MovesValueAndProtection_AndFormField()
        {
            var e = EntryLinkedTo("test", "test2", true);
            Assert.IsTrue(FerryService.RenameString(e, "test", "Online-PIN", null));
            Assert.IsFalse(e.Strings.Exists("test"));
            Assert.AreEqual("test2", e.Strings.ReadSafe("Online-PIN"));
            Assert.IsTrue(e.Strings.Get("Online-PIN").IsProtected);
            Assert.AreEqual("Online-PIN", FirstField(e).ValuePath);
            Assert.AreEqual("Online-PIN", FirstField(e).Name);
        }

        [TestMethod]
        public void Rename_ExistingName_IsRefused()
        {
            var e = EntryLinkedTo("test", "test2");
            e.Strings.Set("PIN", new ProtectedString(false, "1"));
            Assert.IsFalse(FerryService.RenameString(e, "test", "pin", null));
            Assert.AreEqual("test2", e.Strings.ReadSafe("test"));
            Assert.AreEqual("test", FirstField(e).ValuePath);
        }

        [TestMethod]
        public void Rename_CaseOnly_IsAllowed()
        {
            var e = EntryLinkedTo("test", "test2");
            Assert.IsTrue(FerryService.RenameString(e, "test", "Test", null));
            Assert.AreEqual("test2", e.Strings.ReadSafe("Test"));
            Assert.AreEqual("Test", FirstField(e).ValuePath);
        }

        [TestMethod]
        public void Rename_ReservedNames_AreRefused()
        {
            var e = EntryLinkedTo("test", "test2");
            Assert.IsFalse(FerryService.RenameString(e, "test", PwDefs.PasswordField, null));
            Assert.IsFalse(FerryService.RenameString(e, PwDefs.UserNameField, "Login", null));
            Assert.IsFalse(FerryService.RenameString(e, "test", "  ", null));
            Assert.AreEqual("test2", e.Strings.ReadSafe("test"));
        }

        [TestMethod]
        public void Remove_AlsoRemovesLinkedFormFields()
        {
            var e = EntryLinkedTo("test", "test2");
            FerryService.RemoveString(e, "test");
            Assert.IsFalse(e.Strings.Exists("test"));
            Assert.AreEqual(0, e.GetFerryConfigNormalised(MatchAccuracyMethod.Domain).Fields.Length);
        }
    }
}
