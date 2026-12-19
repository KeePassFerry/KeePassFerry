using System;
using System.IO;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Änderungen aus dem Browser: In einer schreibgeschützten Datenbank wird nichts geändert, gelöschte Einträge sind
    /// für den Browser nicht mehr erreichbar (Papierkorb in KeePass)
    /// </summary>
    [TestClass]
    public class BrowserWriteAccessTests
    {
        private const string Totp = "otpauth://totp/Shop?secret=JBSWY3DPEHPK3PXP";
        private const string Png = "iVBORw0KGgoAAAANSUhEUg==";
        private string _file;

        [TestInitialize]
        public void CreateFile()
        {
            _file = Path.GetTempFileName();
        }

        [TestCleanup]
        public void DeleteFile()
        {
            File.SetAttributes(_file, FileAttributes.Normal);
            File.Delete(_file);
        }

        [TestMethod]
        public void ReadOnlyDatabase_NoCallChangesAnything()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db);
            string id = e.Uuid.ToHexString();
            string before = Snapshot(db, e);
            FerryService s = Service(db);
            File.SetAttributes(_file, FileAttributes.ReadOnly);

            foreach (Action call in new Action[]
                     {
                         () => s.SetTotp(id, "", Totp, true),
                         () => s.AddEntryText(id, "", "Neu", "x", false, false),
                         () => s.AddEntryText(id, "", "Neu", "x", false, true),
                         () => s.UpdateEntryText(id, "", "Code", "neu", false),
                         () => s.SetEntryFieldProtection(id, "", "Code", true),
                         () => s.RenameEntryField(id, "", "Code", "Anders"),
                         () => s.RemoveEntryExtra(id, "", "field", "Code"),
                         () => s.MoveEntryToRecycleBin(id, ""),
                         () => s.AddImageAttachment(id, "", "bild.png", Png),
                         () => s.SetHibpExcluded(id, "", true),
                         () => s.AddGroup("Neu", ""),
                         () => s.AddLogin(Login(), "", ""),
                         () => s.UpdateLogin(Login(), id, 5, "test")
                     })
            {
                Exception error = Try(call);
                Assert.IsInstanceOfType(error, typeof(DatabaseReadOnlyException));
                StringAssert.StartsWith(error.Message, DatabaseReadOnlyException.Code);
                Assert.AreEqual(before, Snapshot(db, e));
            }
        }

        [TestMethod]
        public void ReadOnlyDatabase_PasskeyIsNotCreatedRemovedOrRenamed()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db);
            string id = e.Uuid.ToHexString();
            string before = Snapshot(db, e);
            FerryService s = Service(db);
            File.SetAttributes(_file, FileAttributes.ReadOnly);

            Assert.AreEqual("readonly", s.PasskeyCreate("example.com", "Shop", "dXNlcg", "alice", "https://example.com", id, "", true, true).status);
            Assert.AreEqual("readonly", s.PasskeyCreate("example.com", "Shop", "dXNlcg", "alice", "https://example.com", "", "", false, true).status);
            Assert.AreEqual("readonly", s.PasskeyRemove(id, "", "example.com", "AAAA"));
            Assert.AreEqual("readonly", s.PasskeyUpdateUser(id, "", "example.com", "AAAA", "bob"));
            Assert.AreEqual(before, Snapshot(db, e));
        }

        /// <summary>Schreibschutz erst nach der letzten Abfrage gesetzt: gilt beim Schreiben sofort, nicht erst nach 60 s</summary>
        [TestMethod]
        public void ReadOnlySetMeanwhile_CountsAtOnce()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db);
            Assert.IsFalse(FerryService.IsDatabaseReadOnly(db));
            File.SetAttributes(_file, FileAttributes.ReadOnly);

            Assert.IsInstanceOfType(Try(() => Service(db).UpdateEntryText(e.Uuid.ToHexString(), "", "Code", "neu", false)),
                typeof(DatabaseReadOnlyException));
        }

        [TestMethod]
        public void WritableDatabase_IsChangedAsBefore()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db);
            Try(() => Service(db).UpdateEntryText(e.Uuid.ToHexString(), "", "Code", "neu", false));
            Assert.AreEqual("neu", e.Strings.ReadSafe("Code"));
            Assert.AreEqual(0L, new FileInfo(_file).Length);
        }

        [TestMethod]
        public void DeletedEntry_IsNotReachableByItsId()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db);
            string id = e.Uuid.ToHexString();
            FerryService s = Service(db);
            Assert.AreEqual("geheim", s.GetEntryFieldValue(id, "", "Code", false));
            var bin = new PwGroup(true, true, "Papierkorb", PwIcon.TrashBin);
            var sub = new PwGroup(true, true, "Alt", PwIcon.Folder);
            db.RootGroup.AddGroup(bin, true);
            bin.AddGroup(sub, true);
            db.RecycleBinUuid = bin.Uuid;
            db.RootGroup.Entries.Remove(e);
            sub.AddEntry(e, true);

            Assert.IsNull(BrowserAccess.FindEntry(db, e.Uuid));
            Assert.IsNull(s.GetEntryFieldValue(id, "", "Code", false));
            Assert.AreEqual("notfound", s.SetTotp(id, "", Totp, true).status);
            Assert.AreEqual("inrecyclebin", s.MoveEntryToRecycleBin(id, ""));

            // Wiederhergestellt: wieder wie vorher
            sub.Entries.Remove(e);
            db.RootGroup.AddEntry(e, true);
            Assert.AreSame(e, BrowserAccess.FindEntry(db, e.Uuid));
        }

        private PwDatabase Db()
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = _file }, new CompositeKey());
            db.RecycleBinEnabled = true;
            return db;
        }

        private static PwEntry Add(PwDatabase db)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "Shop"));
            e.Strings.Set("Code", new ProtectedString(false, "geheim"));
            e.Strings.Set("KPEX_PASSKEY_CREDENTIAL_ID", new ProtectedString(true, "AAAA"));
            e.Strings.Set("KPEX_PASSKEY_RELYING_PARTY", new ProtectedString(false, "example.com"));
            e.Strings.Set("KPEX_PASSKEY_USERNAME", new ProtectedString(false, "alice"));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static Entry Login()
        {
            return new Entry { Title = "Neu", URLs = new[] { "https://example.com/" }, FormFieldList = new FormField[0] };
        }

        private static string Snapshot(PwDatabase db, PwEntry e)
        {
            var text = new System.Text.StringBuilder();
            foreach (var kv in e.Strings) text.Append(kv.Key).Append('=').Append(kv.Value.ReadString()).Append(kv.Value.IsProtected).Append(';');
            return text + "|" + e.Binaries.UCount + "|" + e.History.UCount + "|" + e.LastModificationTime.Ticks + "|"
                + db.RootGroup.Entries.UCount + "|" + db.RootGroup.Groups.UCount;
        }

        private static FerryService Service(PwDatabase db)
        {
            return new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], null);
        }

        // Ohne KeePass-Fenster endet ein Aufruf, der gespeichert hat, mit einer NullReferenceException (Datenbank speichern)
        private static Exception Try(Action call)
        {
            try
            {
                call();
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }
    }
}
