using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.DataExchange.V2;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Eintragsliste für die Suche im Popup (GetAllDatabases): auch Einträge ohne Adresse (#86), aber nichts, was für den
    /// Browser gesperrt, ausgeblendet oder gelöscht ist, und kein Passwort
    /// </summary>
    [TestClass]
    public class EntryListTests
    {
        [TestMethod]
        public void Liste_EnthaeltEintraegeOhneAdresse_ImStammUndInUntergruppen()
        {
            PwDatabase db = Db();
            Add(db.RootGroup, "Website", "https://example.com/");
            Add(db.RootGroup, "WLAN", "");
            PwGroup sub = Group(Group(db.RootGroup, "Privat"), "Geräte");
            Add(sub, "Router", "");

            CollectionAssert.AreEquivalent(new[] { "Website", "WLAN", "Router" }, Titles(List(db)));
        }

        [TestMethod]
        public void Liste_LaesstGesperrtesAusgeblendetesUndGeloeschtesWeg()
        {
            PwDatabase db = Db();
            Add(db.RootGroup, "Sichtbar", "");
            BrowserAccess.SetEntryHidden(Add(db.RootGroup, "Ausgeblendet", ""), true);
            PwGroup blocked = Group(db.RootGroup, "Gesperrt");
            Add(blocked, "In gesperrter Gruppe", "");
            Add(Group(blocked, "Unter"), "Darunter", "");
            BrowserAccess.SetGroupHidden(blocked, true);
            PwGroup bin = Group(db.RootGroup, "Papierkorb");
            Add(bin, "Gelöscht", "");
            db.RecycleBinEnabled = true;
            db.RecycleBinUuid = bin.Uuid;

            CollectionAssert.AreEqual(new[] { "Sichtbar" }, Titles(List(db)));
        }

        [TestMethod]
        public void Liste_EnthaeltKeinPasswort()
        {
            PwDatabase db = Db();
            Add(db.RootGroup, "WLAN", "");

            string json = Jayrock.Json.Conversion.JsonConvert.ExportToString(List(db));

            StringAssert.Contains(json, "WLAN");
            StringAssert.Contains(json, "benutzer");
            Assert.IsFalse(json.Contains("geheimes-passwort"));
            Assert.IsFalse(json.Contains("geheime-notiz"));
            Assert.IsFalse(json.Contains("geheimes-feld"));
        }

        /// <summary>Liste im zweiten Format (AllDatabases): derselbe Filter, mit und ohne Details</summary>
        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ListeV2_LaesstGesperrtesAusgeblendetesUndGeloeschtesWeg(bool fullDetails)
        {
            PwDatabase db = Db();
            PwGroup sub = Group(db.RootGroup, "Privat");
            foreach (PwGroup g in new[] { db.RootGroup, sub })
            {
                Add(g, "Sichtbar", "https://example.com/");
                BrowserAccess.SetEntryHidden(Add(g, "Ausgeblendet", "https://example.com/"), true);
            }
            PwGroup blocked = Group(db.RootGroup, "Gesperrt");
            Add(blocked, "In gesperrter Gruppe", "https://example.com/");
            BrowserAccess.SetGroupHidden(blocked, true);
            PwGroup bin = Group(db.RootGroup, "Papierkorb");
            Add(bin, "Gelöscht", "https://example.com/");
            db.RecycleBinEnabled = true;
            db.RecycleBinUuid = bin.Uuid;

            MethodInfo read = typeof(FerryService).GetMethod("GetDatabase2FromPwDatabase", BindingFlags.Instance | BindingFlags.NonPublic);
            var list = (Database2)read.Invoke(Service(db), new object[] { db, fullDetails, false, true });

            CollectionAssert.AreEqual(new[] { "Sichtbar", "Sichtbar" }, Entries2(list.Root).Select(e => e.Title).ToArray());
        }

        private static IEnumerable<LightEntry2> Entries2(Group2 group)
        {
            return (group.ChildLightEntries ?? group.ChildEntries).Concat((group.ChildGroups ?? new Group2[0]).SelectMany(Entries2));
        }

        private static FerryService Service(PwDatabase db)
        {
            // Symbole liefert sonst das KeePass-Fenster
            foreach (byte icon in new[] { (byte)PwIcon.Key, (byte)PwIcon.Folder, (byte)PwIcon.FolderOpen })
                IconCache<PwUuid>.AddIcon(new PwUuid(new[] { icon, icon, icon, icon }.Concat(new byte[12]).ToArray()), "icon");
            return new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], new KeePassFerryExt());
        }

        private static Database List(PwDatabase db)
        {
            MethodInfo read = typeof(FerryService).GetMethod("ReadDatabase", BindingFlags.Instance | BindingFlags.NonPublic);
            return (Database)read.Invoke(Service(db), new object[] { db, false, false });
        }

        private static string[] Titles(Database db)
        {
            return Entries(db.Root).Select(e => e.Title).ToArray();
        }

        private static IEnumerable<LightEntry> Entries(Group group)
        {
            return group.ChildLightEntries.Concat((group.ChildGroups ?? new Group[0]).SelectMany(Entries));
        }

        private static PwDatabase Db()
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = "test.kdbx" }, new CompositeKey());
            db.RecycleBinEnabled = false;
            return db;
        }

        private static PwGroup Group(PwGroup parent, string name)
        {
            var g = new PwGroup(true, true, name, PwIcon.Folder);
            parent.AddGroup(g, true);
            return g;
        }

        private static PwEntry Add(PwGroup group, string title, string url)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, title));
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "benutzer"));
            e.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, "geheimes-passwort"));
            e.Strings.Set(PwDefs.NotesField, new ProtectedString(false, "geheime-notiz"));
            e.Strings.Set("PIN", new ProtectedString(true, "geheimes-feld"));
            if (url.Length > 0) e.Strings.Set(PwDefs.UrlField, new ProtectedString(false, url));
            group.AddEntry(e, true);
            return e;
        }
    }
}
