using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Utility;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>Der private Schlüssel eines Passkeys geht auf keinem Weg als Feldwert an den Browser</summary>
    [TestClass]
    public class PasskeySecretTests
    {
        private const string KeyField = "KPEX_PASSKEY_PRIVATE_KEY_PEM";
        private const string Secret = "-----BEGIN PRIVATE KEY-----TESTSCHLUESSEL-----END PRIVATE KEY-----";

        private static PwEntry Entry(PwDatabase db)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "alice"));
            e.Strings.Set(KeyField, new ProtectedString(true, Secret));
            e.Strings.Set("KPEX_PASSKEY_USERNAME", new ProtectedString(false, "alice@example.com"));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static PwDatabase Db()
        {
            return new PwDatabase { RootGroup = new PwGroup(true, true, "Root", PwIcon.Folder) };
        }

        [TestMethod]
        public void FormFieldPointingToTheKey_IsEmpty()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db);
            var ext = new KeePassFerryExt();
            Assert.AreEqual("", ext.GetPwEntryString(e, KeyField, db));
            Assert.AreEqual("alice", ext.GetPwEntryString(e, PwDefs.UserNameField, db));
            Assert.AreEqual("alice@example.com", ext.GetPwEntryString(e, "KPEX_PASSKEY_USERNAME", db));
        }

        [TestMethod]
        public void Placeholders_DoNotReachTheKey()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db);
            e.Strings.Set("Umweg", new ProtectedString(false, "{S:" + KeyField + "}"));
            foreach (string value in new[]
                     {
                         "{S:" + KeyField + "}", "{s:kpex_passkey_private_key_pem}", "{S:Umweg}",
                         "{T-CONV:/{S:" + KeyField + "}/Base64/}", "{T-REPLACE-RX:/{S:" + KeyField + "}/-/_/}"
                     })
            {
                string result = References.Resolve(e, value, db);
                Assert.IsFalse(result.Contains("TESTSCHLUESSEL"), value);
                Assert.IsFalse(result.Contains(System.Convert.ToBase64String(StrUtil.Utf8.GetBytes(Secret))), value);
            }
            Assert.AreEqual("alice", References.Resolve(e, "{USERNAME}", db));
        }

        [TestMethod]
        public void ReferenceToAnotherEntry_DoesNotReachTheKey()
        {
            PwDatabase db = Db();
            PwEntry other = Entry(db);
            other.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "{S:" + KeyField + "}"));
            var e = new PwEntry(true, true);
            db.RootGroup.AddEntry(e, true);
            string value = "{REF:U@I:" + MemUtil.ByteArrayToHexString(other.Uuid.UuidBytes) + "}";
            Assert.IsFalse(References.Resolve(e, value, db).Contains("TESTSCHLUESSEL"));
        }

        [TestMethod]
        public void OwnPrivateKeyInAField_StaysUsable()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db);
            e.Strings.Set("SSH", new ProtectedString(true, "-----BEGIN PRIVATE KEY-----EIGENER-----END PRIVATE KEY-----"));
            StringAssert.Contains(References.Resolve(e, "{S:SSH}", db), "EIGENER");
        }

        [TestMethod]
        public void StoredKey_StaysInTheEntry()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db);
            References.Resolve(e, "{USERNAME}", db);
            Assert.AreEqual(Secret, e.Strings.ReadSafe(KeyField));
        }
    }
}
