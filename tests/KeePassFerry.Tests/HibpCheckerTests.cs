using System;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Datenleck-Prüfung ohne Spuren in der Datenbank: alte Stempel einmalig entfernen, Ausnahme wie HIBP Offline Check
    /// </summary>
    [TestClass]
    public class HibpCheckerTests
    {
        private static PwDatabase OpenDb()
        {
            var db = new PwDatabase();
            db.New(IOConnectionInfo.FromPath(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kpf-hibp-test.kdbx")), new CompositeKey());
            db.HistoryMaxItems = 10;
            db.Modified = false;
            return db;
        }

        private static PwEntry Entry(PwDatabase db, string password, string status = null)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, password));
            if (status != null) e.Strings.Set(HibpStatus.ColumnName, new ProtectedString(false, status));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        [TestMethod]
        public void LeakedForBrowser_LeavesOutHiddenEntriesAndBlockedGroups()
        {
            PwDatabase db = OpenDb();
            string leaked = HibpStatus.LeakedText(3);
            PwEntry visible = Entry(db, "a", leaked);
            PwEntry hidden = Entry(db, "b", leaked);
            BrowserAccess.SetEntryHidden(hidden, true);
            var group = new PwGroup(true, true, "Gesperrt", PwIcon.Folder);
            db.RootGroup.AddGroup(group, true);
            BrowserAccess.SetGroupHidden(group, true);
            var inBlocked = new PwEntry(true, true);
            inBlocked.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, "c"));
            inBlocked.Strings.Set(HibpStatus.ColumnName, new ProtectedString(false, leaked));
            group.AddEntry(inBlocked, true);
            Entry(db, "d", HibpStatus.SecureText);

            CollectionAssert.AreEqual(new[] { visible }, new System.Collections.Generic.List<PwEntry>(HibpChecker.LeakedForBrowser(db)));
        }

        [TestMethod]
        public void LegacyStamps_AreRemoved_FromEntriesAndHistory_WithoutDateOrNewHistory()
        {
            PwDatabase db = OpenDb();
            PwEntry e = Entry(db, "geheim", "Pwned (password count: 3)");
            e.CustomData.Set("KeePassFerry.HibpChecked", "2026-11-20T10:00:00.0000000Z");
            e.CustomData.Set("KeePassFerry.HibpLeakedAt", "2026-11-01T10:00:00.0000000Z");
            e.CreateBackup(db);
            e.CustomData.Set("KeePassFerry.HibpChecked", "2026-12-03T18:13:48.0000000Z");
            e.CustomData.Set("KeePassFerry.OtpSynced", "abc");
            DateTime modified = e.LastModificationTime;
            uint history = e.History.UCount;

            var checker = new HibpChecker(new FakePluginHost());
            Assert.AreEqual(1, checker.RemoveLegacyStamps(db));

            Assert.IsNull(e.CustomData.Get("KeePassFerry.HibpChecked"));
            Assert.IsNull(e.CustomData.Get("KeePassFerry.HibpLeakedAt"));
            Assert.IsNull(e.History.GetAt(0).CustomData.Get("KeePassFerry.HibpChecked"), "Also in history versions");
            Assert.AreEqual("abc", e.CustomData.Get("KeePassFerry.OtpSynced"), "Other data stays");
            Assert.AreEqual("Pwned (password count: 3)", e.Strings.ReadSafe(HibpStatus.ColumnName), "Shared status field stays");
            Assert.AreEqual(modified, e.LastModificationTime, "No new modification date");
            Assert.AreEqual(history, e.History.UCount, "No new history version");
            Assert.IsTrue(db.Modified);

            Assert.AreEqual(0, checker.RemoveLegacyStamps(db), "Nothing left: no change");

            // Über eine unbereinigte Fassung zurückgekommen (Zusammenführen vereinigt die Chronik): wieder entfernt
            PwEntry back = e.CloneDeep();
            back.CustomData.Set("KeePassFerry.HibpChecked", "2026-11-20T10:00:00.0000000Z");
            e.History.Add(back);
            db.Modified = false;
            Assert.AreEqual(1, checker.RemoveLegacyStamps(db));
            Assert.IsNull(e.History.GetAt(e.History.UCount - 1).CustomData.Get("KeePassFerry.HibpChecked"));
        }

        [TestMethod]
        public void EntryState_ChangesWithModificationDate_NotWithStatusField()
        {
            PwDatabase db = OpenDb();
            PwEntry e = Entry(db, "geheim");
            ulong before = HibpChecker.StateOf(e);
            // Status schreiben (wie die Prüfung): Stand bleibt, Eintrag gilt weiter als geprüft
            e.Strings.Set(HibpStatus.ColumnName, new ProtectedString(false, "Secure"));
            Assert.AreEqual(before, HibpChecker.StateOf(e));
            // Von außen zusammengeführt, mit älterem Datum als die letzte Prüfung: anderer Stand, also wieder fällig
            e.LastModificationTime = e.LastModificationTime.AddMinutes(-30);
            Assert.AreNotEqual(before, HibpChecker.StateOf(e));
            Assert.AreNotEqual(HibpChecker.StateOf(e), HibpChecker.StateOf(Entry(db, "geheim")), "Per entry");
        }

        [TestMethod]
        public void BeforeSave_StampsAreStripped_WithoutMarkingTheDatabaseModified()
        {
            PwDatabase db = OpenDb();
            PwEntry e = Entry(db, "geheim", "Secure");
            e.CreateBackup(db);
            e.History.GetAt(0).CustomData.Set("KeePassFerry.HibpChecked", "2026-11-20T10:00:00.0000000Z");
            db.Modified = false;

            new HibpChecker(new FakePluginHost()).OnDatabaseSaving(db);

            Assert.IsNull(e.History.GetAt(0).CustomData.Get("KeePassFerry.HibpChecked"));
            Assert.IsFalse(db.Modified, "Goes into the save already running, no extra save");
        }

        [TestMethod]
        public void NothingToRemove_LeavesDatabaseUnmodified()
        {
            PwDatabase db = OpenDb();
            Entry(db, "geheim", "Secure");
            Assert.AreEqual(0, new HibpChecker(new FakePluginHost()).RemoveLegacyStamps(db));
            Assert.IsFalse(db.Modified);
        }

        [TestMethod]
        public void Excluded_AsInHibpOfflineCheck_IsKeptAndNotTreatedAsLeaked()
        {
            PwDatabase db = OpenDb();
            PwEntry e = Entry(db, "1234", "Excluded");
            int count;
            Assert.IsTrue(HibpStatus.IsExcluded(e));
            Assert.IsFalse(HibpStatus.IsLeaked(e, out count));

            HibpChecker.Invalidate(e);
            Assert.AreEqual("Excluded", e.Strings.ReadSafe(HibpStatus.ColumnName), "Password change keeps the exclusion");

            PwEntry leaked = Entry(db, "x", "Pwned");
            HibpChecker.Invalidate(leaked);
            Assert.AreEqual("", leaked.Strings.ReadSafe(HibpStatus.ColumnName), "Old status of a changed password goes");
        }

        [TestMethod]
        public void SetExcluded_WritesOnlyTheStatusField_DateStays()
        {
            PwDatabase db = OpenDb();
            PwEntry e = Entry(db, "1234", "Pwned (password count: 9)");
            DateTime modified = e.LastModificationTime;
            var checker = new HibpChecker(new FakePluginHost());

            checker.SetExcluded(db, e, true);
            Assert.AreEqual("Excluded", e.Strings.ReadSafe(HibpStatus.ColumnName));
            Assert.AreEqual(modified, e.LastModificationTime);
            Assert.AreEqual(0u, e.History.UCount);

            checker.SetExcluded(db, e, false);
            Assert.AreEqual("", e.Strings.ReadSafe(HibpStatus.ColumnName), "Check again: exclusion removed");
        }
    }
}
