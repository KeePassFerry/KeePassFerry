using System;
using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Utility;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Feldreferenzen (#62): Ziel finden, neues Passwort ins Original schreiben, keine Referenzen vom Browser annehmen
    /// </summary>
    [TestClass]
    public class ReferencesTests
    {
        private static PwDatabase Db()
        {
            return new PwDatabase { RootGroup = new PwGroup(true, true, "Root", PwIcon.Folder), HistoryMaxItems = 10 };
        }

        private static PwEntry Entry(PwDatabase db, string user, string password)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, user));
            e.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, password));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static string Ref(char field, PwEntry target)
        {
            return "{REF:" + field + "@I:" + MemUtil.ByteArrayToHexString(target.Uuid.UuidBytes) + "}";
        }

        [TestMethod]
        public void FindTarget_FollowsUuidReferenceChain()
        {
            PwDatabase db = Db();
            PwEntry original = Entry(db, "alice", "geheim");
            PwEntry copy = Entry(db, Ref('U', original), Ref('P', original));
            PwEntry copyOfCopy = Entry(db, "bob", Ref('P', copy));

            string field;
            Assert.AreSame(original, References.FindTarget(copyOfCopy, PwDefs.PasswordField, db, out field));
            Assert.AreEqual(PwDefs.PasswordField, field);
            Assert.IsNull(References.FindTarget(original, PwDefs.PasswordField, db, out field));
            Assert.IsNull(References.FindTarget(copyOfCopy, PwDefs.UserNameField, db, out field));
        }

        [TestMethod]
        public void FindTarget_ReferenceToItselfOrMissingEntry_IsNoTarget()
        {
            PwDatabase db = Db();
            PwEntry self = Entry(db, "alice", "");
            self.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, Ref('P', self)));
            PwEntry dangling = Entry(db, "bob", "{REF:P@I:00000000000000000000000000000000}");

            string field;
            Assert.IsNull(References.FindTarget(self, PwDefs.PasswordField, db, out field));
            Assert.IsNull(References.FindTarget(dangling, PwDefs.PasswordField, db, out field));
        }

        [TestMethod]
        public void WriteThrough_NewPasswordGoesToOriginal_ReferenceStays()
        {
            PwDatabase db = Db();
            PwEntry original = Entry(db, "alice", "alt");
            PwEntry copy = Entry(db, Ref('U', original), Ref('P', original));
            string reference = copy.Strings.ReadSafe(PwDefs.PasswordField);

            Assert.IsTrue(References.WriteThrough(copy, PwDefs.PasswordField, "neu", db, true));

            Assert.AreEqual("neu", original.Strings.ReadSafe(PwDefs.PasswordField));
            Assert.IsTrue(original.Strings.Get(PwDefs.PasswordField).IsProtected);
            Assert.AreEqual(1u, original.History.UCount);
            Assert.AreEqual(reference, copy.Strings.ReadSafe(PwDefs.PasswordField));
        }

        [TestMethod]
        public void WriteThrough_SameValue_ChangesNothing()
        {
            PwDatabase db = Db();
            PwEntry original = Entry(db, "alice", "gleich");
            PwEntry copy = Entry(db, "alice", Ref('P', original));

            Assert.IsTrue(References.WriteThrough(copy, PwDefs.PasswordField, "gleich", db, true));
            Assert.AreEqual(0u, original.History.UCount);
        }

        [TestMethod]
        public void WriteThrough_NoReference_LeavesItToTheCaller()
        {
            PwDatabase db = Db();
            PwEntry plain = Entry(db, "alice", "alt");

            Assert.IsFalse(References.WriteThrough(plain, PwDefs.PasswordField, "neu", db, true));
            Assert.AreEqual("alt", plain.Strings.ReadSafe(PwDefs.PasswordField));
        }

        [TestMethod]
        public void ReferenceSourceTitle_NamesTheOriginalEntry()
        {
            PwDatabase db = Db();
            PwEntry original = Entry(db, "alice", "geheim");
            original.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "Server (server.lan)"));
            PwEntry copy = Entry(db, "bob", Ref('P', original));

            Assert.AreEqual("Server (server.lan)", FerryService.ReferenceSourceTitle(copy, PwDefs.PasswordField, db));
            Assert.IsNull(FerryService.ReferenceSourceTitle(copy, PwDefs.UserNameField, db));
        }

        [TestMethod]
        public void ValuesFromTheBrowser_MustNotContainAReference()
        {
            Assert.IsTrue(References.ContainsPlaceholder("{REF:P@T:Bank}"));
            Assert.IsTrue(References.ContainsPlaceholder("x{ref:u@i:0123}"));
            Assert.IsFalse(References.ContainsPlaceholder("pa{ss}word"));
            Assert.IsFalse(References.ContainsPlaceholder(null));
            Assert.ThrowsException<PlaceholderRejectedException>(() => References.RejectNewPlaceholder("{REF:P@T:Bank}"));
            References.RejectNewPlaceholder("alice");
        }
    }
}
