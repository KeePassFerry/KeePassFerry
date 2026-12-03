using System.Text.RegularExpressions;
using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Platzhalter in Werten für den Browser (#66): derselbe Satz wie KeePassXC, nichts mit Dialog, Änderung am Eintrag,
    /// Programmstart oder lokalen Pfaden; berechnete Werte werden beim Aktualisieren nicht überschrieben
    /// </summary>
    [TestClass]
    public class PlaceholderTests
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
            e.Strings.Set("TimeOtp-Secret-Base32", new ProtectedString(true, "JBSWY3DPEHPK3PXP"));
            e.Strings.Set("HmacOtp-Secret", new ProtectedString(true, "12345678901234567890"));
            e.Strings.Set("HmacOtp-Counter", new ProtectedString(false, "5"));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        [TestMethod]
        public void TimeOtpAndTextTransforms_AreResolved()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db, "alice", "x");
            StringAssert.Matches(References.Resolve(e, "{TIMEOTP}", db), new Regex(@"^\d{6}$"));
            // Wie bei CennoxX (#66): eine Ziffer des Codes für ein einzelnes Eingabefeld
            StringAssert.Matches(References.Resolve(e, "{T-REPLACE-RX:/{TIMEOTP}/(.).*/$1/}", db), new Regex(@"^\d$"));
            Assert.AreEqual("ABC", References.Resolve(e, "{T-CONV:/abc/U/}", db));
            StringAssert.Matches(References.Resolve(e, "geheim{TIMEOTP}", db), new Regex(@"^geheim\d{6}$"));
            Assert.AreEqual("alice", References.Resolve(e, "{USERNAME}", db));
        }

        [TestMethod]
        public void DialogsEntryChangesProgramsAndLocalPaths_AreNotResolved()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db, "alice", "x");
            foreach (string value in new[]
                     {
                         "{PICKCHARS}", "{NEWPASSWORD}", "{HMACOTP}", "{CMD:/calc.exe/}", "{DB_PATH}", "{DB_DIR}", "{APPDIR}",
                         "{ENV_DIRSEP}", "{CLIPBOARD}"
                     })
                Assert.AreEqual(value, References.Resolve(e, value, db), value);
            // {HMACOTP} wird nicht berechnet: der Zähler bleibt
            Assert.AreEqual("5", e.Strings.ReadSafe("HmacOtp-Counter"));
            Assert.AreEqual(0u, e.History.UCount);
        }

        [TestMethod]
        public void IsComputed_OnlyForResolvablePlaceholders_NotForUuidReferences()
        {
            PwDatabase db = Db();
            PwEntry original = Entry(db, "alice", "geheim");
            PwEntry e = Entry(db, "bob", "x");
            string uuidRef = "{REF:P@I:" + KeePassLib.Utility.MemUtil.ByteArrayToHexString(original.Uuid.UuidBytes) + "}";
            Assert.IsTrue(References.IsComputed(e, "geheim{TIMEOTP}", db));
            Assert.IsFalse(References.IsComputed(e, uuidRef, db));
            Assert.IsFalse(References.IsComputed(e, "pa{ss}word", db));
            Assert.IsFalse(References.IsComputed(e, "plain", db));
            Assert.IsFalse(References.IsComputed(e, "{PICKCHARS}", db));
        }

        // Die Erweiterung schickt zum Speichern den gespeicherten Wert (StoredValue) zurück: übernommen wird, was ankommt.
        // Unverändert bleibt der Platzhalter, eine bewusste Änderung im Bearbeiten-Fenster wird gespeichert
        [TestMethod]
        public void Update_StoredPlaceholderStays_ExplicitChangeIsSaved()
        {
            PwDatabase db = Db();
            PwEntry vpn = Entry(db, "alice", "geheim{TIMEOTP}");

            FerryService.MergeCredentials(vpn, Submitted("alice", "geheim{TIMEOTP}"), db, false, true);
            Assert.AreEqual("geheim{TIMEOTP}", vpn.Strings.ReadSafe(PwDefs.PasswordField));

            FerryService.MergeCredentials(vpn, Submitted("alice", "neu{TIMEOTP}"), db, false, true);
            Assert.AreEqual("neu{TIMEOTP}", vpn.Strings.ReadSafe(PwDefs.PasswordField));
        }

        [TestMethod]
        public void Update_ExtraField_StoredPlaceholderStays_ExplicitChangeIsSaved()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db, "alice", "x");
            e.Strings.Set("Code", new ProtectedString(false, "{T-CONV:/abc/U/}"));
            var previous = new[] { CodeField("Code", null) };

            var unchanged = new[] { CodeField(".", "{T-CONV:/abc/U/}") };
            FerryService.MoveExtraFieldsToStrings(e, unchanged, previous, db);
            Assert.AreEqual("{T-CONV:/abc/U/}", e.Strings.ReadSafe("Code"));
            Assert.AreEqual(0u, e.History.UCount);

            var changed = new[] { CodeField(".", "{PICKCHARS}") };
            FerryService.MoveExtraFieldsToStrings(e, changed, previous, db);
            Assert.AreEqual("{PICKCHARS}", e.Strings.ReadSafe("Code"));
        }

        [TestMethod]
        public void OmitSecrets_AlsoDropsTheStoredPlaceholder()
        {
            var entry = new Models.DataExchange.Entry();
            var password = new Models.Shared.FormField { Name = "pw", Value = "geheim123456", StoredValue = "geheim{TIMEOTP}",
                Type = Models.Shared.FormFieldType.FFTpassword };
            var open = new Models.Shared.FormField { Name = "kdnr", Value = "ABC", StoredValue = "{T-CONV:/abc/U/}",
                Type = Models.Shared.FormFieldType.FFTtext };
            entry.FormFieldList = new[] { password, open };
            FerryService.OmitSecrets(entry);
            Assert.AreEqual("", password.Value);
            Assert.IsNull(password.StoredValue);
            Assert.AreEqual("{T-CONV:/abc/U/}", open.StoredValue);
        }

        private static PwEntry Submitted(string user, string password)
        {
            var submitted = new PwEntry(true, true);
            submitted.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, user));
            submitted.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, password));
            return submitted;
        }

        private static Models.Shared.Field CodeField(string valuePath, string value)
        {
            return new Models.Shared.Field
            {
                Name = "otp",
                ValuePath = valuePath,
                Value = value,
                Type = Models.Shared.FieldType.Text,
                MatcherConfigs = new[] { Models.Shared.FieldMatcherConfig.ForSingleClientMatch("otp", "otp", "text", null) }
            };
        }
    }
}
