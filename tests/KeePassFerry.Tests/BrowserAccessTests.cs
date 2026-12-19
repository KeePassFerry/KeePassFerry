using System.Linq;
using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Utility;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Freigabe für den Browser je Gruppe und Eintrag (#71): vererbt nach unten, eigene Einstellungen bleiben erhalten;
    /// frühere Freigabe genau einer Gruppe wird einmalig mit gleicher Sichtbarkeit umgestellt
    /// </summary>
    [TestClass]
    public class BrowserAccessTests
    {
        private static PwDatabase Db()
        {
            return new PwDatabase { RootGroup = new PwGroup(true, true, "Root", PwIcon.Folder) };
        }

        private static PwGroup Group(PwGroup parent, string name)
        {
            var g = new PwGroup(true, true, name, PwIcon.Folder);
            parent.AddGroup(g, true);
            return g;
        }

        private static PwEntry Entry(PwGroup parent)
        {
            var e = new PwEntry(true, true);
            parent.AddEntry(e, true);
            return e;
        }

        private static bool Offered(PwDatabase db, PwEntry e)
        {
            return BrowserAccess.FindEntry(db, e.Uuid) != null && !BrowserAccess.IsEntryHiddenItself(e);
        }

        [TestMethod]
        public void GesperrteGruppe_SperrtUntergruppenUndEintraege()
        {
            PwDatabase db = Db();
            PwGroup bank = Group(db.RootGroup, "Bank");
            PwGroup sub = Group(bank, "Konten");
            PwEntry inSub = Entry(sub);
            PwEntry outside = Entry(db.RootGroup);

            BrowserAccess.SetGroupHidden(bank, true);

            Assert.IsNull(BrowserAccess.FindEntry(db, inSub.Uuid));
            Assert.IsNull(BrowserAccess.FindGroup(db, sub.Uuid));
            Assert.AreSame(bank, BrowserAccess.BlockingGroup(sub));
            Assert.IsTrue(Offered(db, outside));
        }

        [TestMethod]
        public void GruppeWiederFrei_GiltDieEigeneEinstellungDerEintraegeWieder()
        {
            PwDatabase db = Db();
            PwGroup g = Group(db.RootGroup, "Zehn");
            var entries = new PwEntry[10];
            for (int i = 0; i < 10; i++) entries[i] = Entry(g);
            BrowserAccess.SetEntryHidden(entries[3], true);
            BrowserAccess.SetEntryHidden(entries[7], true);

            BrowserAccess.SetGroupHidden(g, true);
            int offeredWhileBlocked = 0;
            foreach (PwEntry e in entries) if (Offered(db, e)) offeredWhileBlocked++;
            Assert.AreEqual(0, offeredWhileBlocked);
            Assert.IsTrue(BrowserAccess.IsEntryHiddenItself(entries[3]));

            BrowserAccess.SetGroupHidden(g, false);
            int offered = 0;
            foreach (PwEntry e in entries) if (Offered(db, e)) offered++;
            Assert.AreEqual(8, offered);
        }

        [TestMethod]
        public void AusgeblendeterEintrag_WirdAuchUeberSeineKennungNichtGefunden()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db.RootGroup);

            BrowserAccess.SetEntryHidden(e, true);
            Assert.IsNull(BrowserAccess.FindEntry(db, e.Uuid));

            BrowserAccess.SetEntryHidden(e, false);
            Assert.AreSame(e, BrowserAccess.FindEntry(db, e.Uuid));
        }

        [TestMethod]
        public void AusgeblendeterEintrag_StehtNichtInDenPasskeyListen()
        {
            PwDatabase db = Db();
            PwEntry visible = PasskeyEntry(db.RootGroup);
            PwEntry hidden = PasskeyEntry(db.RootGroup);
            PwGroup blocked = Group(db.RootGroup, "Bank");
            PasskeyEntry(blocked);
            BrowserAccess.SetEntryHidden(hidden, true);
            BrowserAccess.SetGroupHidden(blocked, true);

            CollectionAssert.AreEqual(new[] { visible }, FerryService.OfferedEntries(db, e => true).ToArray());
        }

        private static PwEntry PasskeyEntry(PwGroup parent)
        {
            PwEntry e = Entry(parent);
            e.Strings.Set("KPEX_PASSKEY_RELYING_PARTY", new ProtectedString(false, "example.com"));
            return e;
        }

        [TestMethod]
        public void Umstellung_FreigegebeneGruppe_GleicheSichtbarkeit()
        {
            PwDatabase db = Db();
            PwGroup privat = Group(db.RootGroup, "Privat");
            PwGroup web = Group(privat, "Web");
            PwGroup shop = Group(web, "Shops");
            PwGroup arbeit = Group(db.RootGroup, "Arbeit");
            PwGroup banken = Group(privat, "Banken");
            PwEntry inRoot = Entry(db.RootGroup);
            PwEntry inPrivat = Entry(privat);
            PwEntry inWeb = Entry(web);
            PwEntry inShop = Entry(shop);
            PwEntry inArbeit = Entry(arbeit);
            PwEntry inBanken = Entry(banken);
            db.SetFerryConfig(new DatabaseConfig { RootUUID = MemUtil.ByteArrayToHexString(web.Uuid.UuidBytes) });

            int changed = BrowserAccess.MigrateSharedGroup(db);

            Assert.IsTrue(Offered(db, inWeb));
            Assert.IsTrue(Offered(db, inShop));
            Assert.IsFalse(Offered(db, inRoot));
            Assert.IsFalse(Offered(db, inPrivat));
            Assert.IsFalse(Offered(db, inArbeit));
            Assert.IsFalse(Offered(db, inBanken));
            Assert.AreEqual(4, changed); // Arbeit, Banken, Eintrag in Root, Eintrag in Privat
            Assert.IsNull(db.GetFerryConfig().RootUUID);
            Assert.AreEqual(-1, BrowserAccess.MigrateSharedGroup(db));
        }

        [TestMethod]
        public void Umstellung_GanzeDatenbankFreigegeben_AendertNichts()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(Group(db.RootGroup, "A"));
            db.SetFerryConfig(new DatabaseConfig { RootUUID = MemUtil.ByteArrayToHexString(db.RootGroup.Uuid.UuidBytes) });

            Assert.AreEqual(0, BrowserAccess.MigrateSharedGroup(db));
            Assert.IsTrue(Offered(db, e));
        }

        [TestMethod]
        public void Umstellung_FreigegebeneGruppeGeloescht_SperrtAlles()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(Group(db.RootGroup, "A"));
            PwEntry r = Entry(db.RootGroup);
            db.SetFerryConfig(new DatabaseConfig { RootUUID = MemUtil.ByteArrayToHexString(new PwUuid(true).UuidBytes) });

            BrowserAccess.MigrateSharedGroup(db);
            Assert.IsFalse(Offered(db, e));
            Assert.IsFalse(Offered(db, r));
        }
    }
}
