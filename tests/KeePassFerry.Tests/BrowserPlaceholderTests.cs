using System;
using System.Linq;
using KeePass.App.Configuration;
using KeePass.DataExchange;
using KeePass.Ecas;
using KeePass.Forms;
using KeePass.Plugins;
using KeePass.UI;
using KeePass.Util;
using KeePassLib;
using KeePassLib.Cryptography.Cipher;
using KeePassLib.Cryptography.PasswordGenerator;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Platzhalter kommen nur über KeePass selbst in einen Eintrag: Werte aus dem Browser mit neuen Platzhaltern werden an allen
    /// Schreibwegen abgelehnt, bevor sich am Eintrag etwas ändert. Unverändert zurückgeschickte bleiben erlaubt.
    /// </summary>
    [TestClass]
    public class BrowserPlaceholderTests
    {
        private const string Ref = "{REF:P@T:Anderer}";

        private static readonly string[] Blocked =
        {
            Ref, "{ref:p@t:Anderer}", "x{REF:U@I:0123}y", "{REF:P@T:GibtEsNicht}",
            "{T-CONV:/%7BREF:P@T:Anderer%7D/uri-dec/}", "{T-CONV:/{TITLE}/raw/}", "{t-conv:/x/U/}", "{T-REPLACE-RX:/x/x/y/}",
            "{S:a}", "{s:fehlt}", "{S:a}{S:b}", "{{S:c}REF:P@T:Anderer}", "{S:KPEX_PASSKEY_USERNAME}",
            "{TITLE}", "{title}", "{USERNAME}", "{PASSWORD}", "{PASSWORD_ENC}", "{URL}", "{URL:HOST}", "{NOTES}",
            "{TIMEOTP}", "{HMACOTP}", "{DT_SIMPLE}", "{DT_UTC_YEAR}", "{C:Text}", "{CMD:/calc.exe/}", "{NEWPASSWORD}", "{NEWPASSWORD:/Profil/}",
            "{PICKCHARS}", "{PICKCHARS:Password:C=3}", "{PICKFIELD}", "{CLIPBOARD}", "{DB_PATH}", "{ENV_DIRSEP}", "{APPDIR}", "{GROUP}", "{GROUP_NOTES}",
            "{UUID}", "{BASE}", "{BASE:HOST}"
        };

        private static readonly string[] Allowed =
        {
            null, "", "alice", "a{b}c", "pa{ss}word", "{}", "{{}}", "{", "}", "{ref}", "{ REF:P@T:Anderer}", "{REF:P@T:offen", "{S:offen",
            "titel {titel}", "{TITLES}", "{\"json\":1}", "{0}", "%TEMP%", "{user.name}", "{{ vorname }}", "{5A0B9C1D-0000}"
        };

        [TestMethod]
        public void ContainsPlaceholder_AllKindsKeePassKnows_NotOrdinaryBraces()
        {
            foreach (string value in Blocked) Assert.IsTrue(References.ContainsPlaceholder(value), value);
            foreach (string value in Allowed) Assert.IsFalse(References.ContainsPlaceholder(value), value);
        }

        // Was KeePassFerry beim Ausfüllen ersetzt, muss auch als Platzhalter gelten
        [TestMethod]
        public void ContainsPlaceholder_CoversEverythingThatIsResolved()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db, "Titel", "nutzer", "geheim");
            e.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "https://user:pw@example.com:81/pfad?a=b"));
            e.Strings.Set(PwDefs.NotesField, new ProtectedString(false, "notiz"));
            e.Strings.Set("TimeOtp-Secret-Base32", new ProtectedString(true, "JBSWY3DPEHPK3PXP"));
            string[] names =
            {
                "TITLE", "USERNAME", "PASSWORD", "PASSWORD_ENC", "URL", "NOTES", "BASE", "GROUP", "GROUP_PATH", "GROUPPATH", "GROUP_NOTES", "GROUP_SEL",
                "UUID", "TIMEOTP", "HMACOTP", "TOTP", "DT_SIMPLE", "DT_YEAR", "DT_UTC_SIMPLE", "DT_UTC_SECOND", "DB_PATH", "DB_NAME", "ENV_DIRSEP",
                "ENV_PROGRAMFILES_X86", "APPDIR", "DOCDIR", "INTERNETEXPLORER", "FIREFOX", "GOOGLECHROME", "EDGE", "SAFARI", "OPERA", "SPACE", "ENTER",
                "URL:RMVSCM", "URL:SCM", "URL:HOST", "URL:PORT", "URL:PATH", "URL:QUERY", "URL:USERINFO", "URL:USERNAME", "URL:PASSWORD",
                "BASE:HOST", "S:Title", "C:x", "C:", "EXPIRYTIME", "EXPIRYTIME_UTC", "CREATIONTIME", "LASTMODIFICATIONTIME", "TAGS",
                "T-CONV:/x/U/", "T-CONV:/x/L/", "T-REPLACE-RX:/x/x/y/", "T-FOO:/x/"
            };
            foreach (string name in names)
            {
                string value = "{" + name + "}";
                if (References.Resolve(e, value, db) != value) Assert.IsTrue(References.ContainsPlaceholder(value), value);
            }
        }

        [TestMethod]
        public void NewEntry_WithPlaceholder_IsRejected()
        {
            foreach (Action<Entry> put in new Action<Entry>[]
                     {
                         l => l.FormFieldList[0].Value = Ref, l => l.FormFieldList[1].Value = Ref, l => l.FormFieldList[2].Value = Ref,
                         l => l.Title = Ref, l => l.URLs = new[] { "https://example.com/" + Ref }, l => l.URLs = new[] { "https://example.com/", "https://x/{S:a}" },
                         l => l.HTTPRealm = "{NOTES}", l => l.FormFieldList[1].Value = "{T-CONV:/%7BREF:P@T:Anderer%7D/uri-dec/}"
                     })
            {
                PwDatabase db = Db();
                Entry login = Login("alice", "pw");
                put(login);
                Assert.IsTrue(Rejected(() => Service(db).AddLogin(login, "", "")));
                Assert.AreEqual(0u, db.RootGroup.Entries.UCount);
            }
        }

        [TestMethod]
        public void NewEntry_OrdinaryBraces_IsSaved()
        {
            PwDatabase db = Db();
            Assert.IsFalse(Rejected(() => Service(db).AddLogin(Login("a{b}", "a{b}c"), "", "")));
            PwEntry saved = db.RootGroup.Entries.Single();
            Assert.AreEqual("a{b}c", saved.Strings.ReadSafe(PwDefs.PasswordField));
        }

        [TestMethod]
        public void Update_NewPlaceholder_IsRejected_AndTheEntryStaysAsItWas()
        {
            foreach (Action<Entry> put in new Action<Entry>[]
                     {
                         l => l.FormFieldList[0].Value = "{S:a}", l => l.FormFieldList[1].Value = Ref, l => l.FormFieldList[2].Value = Ref, l => l.Title = Ref,
                         l => l.URLs = new[] { "https://x/{TITLE}" }
                     })
            {
                PwDatabase db = Db();
                PwEntry e = Add(db, "Shop", "alice", "alt");
                Entry login = Login("alice", "neu");
                put(login);
                Assert.IsTrue(Rejected(() => Service(db).UpdateLogin(login, e.Uuid.ToHexString(), 5, "test.kdbx")));
                Assert.AreEqual("Shop", e.Strings.ReadSafe(PwDefs.TitleField));
                Assert.AreEqual("alice", e.Strings.ReadSafe(PwDefs.UserNameField));
                Assert.AreEqual("alt", e.Strings.ReadSafe(PwDefs.PasswordField));
                Assert.AreEqual(0u, e.History.UCount);
            }
        }

        [TestMethod]
        public void Update_StoredPlaceholdersComeBackUnchanged_AreAllowed()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db, "{USERNAME} Shop", "{REF:U@T:Anderer}", "geheim{TIMEOTP}");
            e.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "https://example.com/{S:pfad}"));
            e.Strings.Set("KP2A_URL_1", new ProtectedString(false, "https://example.org/{S:pfad}"));
            e.Strings.Set("Kundennummer", new ProtectedString(false, "{T-CONV:/abc/U/}"));
            LinkField(e, "Kundennummer", "kdnr");

            Entry login = Login("{REF:U@T:Anderer}", "geheim{TIMEOTP}");
            login.Title = "{USERNAME} Shop";
            login.URLs = new[] { "https://example.com/{S:pfad}", "https://example.org/{S:pfad}" };
            login.FormFieldList[2].Value = "{T-CONV:/abc/U/}";
            Assert.IsFalse(Rejected(() => Service(db).UpdateLogin(login, e.Uuid.ToHexString(), 5, "test.kdbx")));
            Assert.AreEqual("geheim{TIMEOTP}", e.Strings.ReadSafe(PwDefs.PasswordField));
            Assert.AreEqual("{T-CONV:/abc/U/}", e.Strings.ReadSafe("Kundennummer"));

            // Neues Passwort statt des Platzhalters
            login.FormFieldList[1].Value = "neu";
            Assert.IsFalse(Rejected(() => Service(db).UpdateLogin(login, e.Uuid.ToHexString(), 5, "test.kdbx")));
            Assert.AreEqual("neu", e.Strings.ReadSafe(PwDefs.PasswordField));

            // Platzhalter eines Felds nicht in ein anderes übernehmen
            login.FormFieldList[0].Value = "{T-CONV:/abc/U/}";
            Assert.IsTrue(Rejected(() => Service(db).UpdateLogin(login, e.Uuid.ToHexString(), 5, "test.kdbx")));
        }

        [TestMethod]
        public void ExtraTexts_NewPlaceholder_IsRejected()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db, "Shop", "alice", "pw");
            e.Strings.Set("Code", new ProtectedString(false, "alt"));
            e.Strings.Set("Platzhalter", new ProtectedString(false, "{TIMEOTP}"));
            string id = e.Uuid.ToHexString();
            FerryService s = Service(db);

            Try(() => s.AddEntryText(id, "", "Neu", "{S:Code}", false, false));
            Try(() => s.AddEntryText(id, "", "{TITLE}", "x", false, true));
            Try(() => s.AddEntryText(id, "", "", "{T-CONV:/x/U/}", false, true));
            Try(() => s.UpdateEntryText(id, "", "Code", "{PASSWORD}", false));
            Try(() => s.UpdateEntryText(id, "", "", "{PASSWORD}", true));
            Try(() => s.UpdateEntryText(id, "", "Platzhalter", "{PASSWORD}", false));
            Try(() => s.SetTotp(id, "", "otpauth://totp/{PASSWORD}?secret=JBSWY3DPEHPK3PXP", true));
            Assert.IsFalse(e.Strings.Exists("Neu"));
            Assert.AreEqual("", e.Strings.ReadSafe(PwDefs.NotesField));
            Assert.AreEqual("alt", e.Strings.ReadSafe("Code"));
            Assert.AreEqual("{TIMEOTP}", e.Strings.ReadSafe("Platzhalter"));
            Assert.AreEqual("", e.Strings.ReadSafe("otp"));
            Assert.AreEqual(0u, e.History.UCount);

            Try(() => s.UpdateEntryText(id, "", "Code", "a{b}c", false));
            Assert.AreEqual("a{b}c", e.Strings.ReadSafe("Code"));
        }

        [TestMethod]
        public void Passkey_NamesWithPlaceholder_AreRejectedBeforeAnythingIsWritten()
        {
            foreach (string[] v in new[]
                     {
                         new[] { "Shop", Ref, "https://example.com" }, new[] { "{TITLE}", "alice", "https://example.com" },
                         new[] { "Shop", "alice", "https://example.com/{S:a}" }, new[] { "Shop", "{T-REPLACE-RX:/x/x/y/}", "https://example.com" }
                     })
            {
                PwDatabase db = Db();
                PwEntry e = Add(db, "Shop", "", "");
                string status = null;
                Try(() => status = Service(db).PasskeyCreate("example.com", v[0], "dXNlcg", v[1], v[2], "", "", false, true).status);
                Assert.AreEqual("placeholder", status);
                status = null;
                Try(() => status = Service(db).PasskeyCreate("example.com", v[0], "dXNlcg", v[1], v[2], e.Uuid.ToHexString(), "", false, true).status);
                Assert.AreEqual("placeholder", status);
                Assert.AreEqual(1u, db.RootGroup.Entries.UCount);
                Assert.AreEqual(0u, db.RootGroup.Groups.UCount);
                Assert.AreEqual("", e.Strings.ReadSafe(PwDefs.UserNameField));
                Assert.AreEqual(0u, e.History.UCount);
            }
        }

        [TestMethod]
        public void Passkey_NewAccountNameWithPlaceholder_IsDropped()
        {
            PwDatabase db = Db();
            PwEntry e = Add(db, "Shop", "alice", "");
            e.Strings.Set("KPEX_PASSKEY_CREDENTIAL_ID", new ProtectedString(true, "AAAA"));
            e.Strings.Set("KPEX_PASSKEY_RELYING_PARTY", new ProtectedString(false, "example.com"));
            e.Strings.Set("KPEX_PASSKEY_USERNAME", new ProtectedString(false, "alice"));
            string id = e.Uuid.ToHexString();

            Try(() => Service(db).PasskeyUpdateUser(id, "", "example.com", "AAAA", Ref));
            Assert.AreEqual("alice", e.Strings.ReadSafe("KPEX_PASSKEY_USERNAME"));
            Assert.AreEqual("alice", e.Strings.ReadSafe(PwDefs.UserNameField));
            Try(() => Service(db).PasskeyUpdateUser(id, "", "example.com", "AAAA", "bob"));
            Assert.AreEqual("bob", e.Strings.ReadSafe(PwDefs.UserNameField));
        }

        private static PwDatabase Db()
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = "test.kdbx" }, new CompositeKey());
            db.RecycleBinEnabled = false;
            return db;
        }

        private static PwEntry Add(PwDatabase db, string title, string user, string password)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, title));
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, user));
            e.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, password));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static void LinkField(PwEntry e, string stringName, string id)
        {
            var conf = e.GetFerryConfigNormalised(MatchAccuracySettings());
            conf.Fields = (conf.Fields ?? new Field[0]).Concat(new[]
            {
                new Field
                {
                    Name = stringName, ValuePath = stringName, Type = FieldType.Text, Page = 1, Uuid = "kdnr",
                    MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch(id, id, "text", null) }
                }
            }).ToArray();
            e.SetFerryConfig(conf);
        }

        private static MatchAccuracyMethod MatchAccuracySettings()
        {
            return KeePassFerry.MatchAccuracySettings.Default;
        }

        private static Entry Login(string user, string password)
        {
            return new Entry
            {
                Title = "Shop",
                URLs = new[] { "https://example.com/" },
                FormFieldList = new[]
                {
                    new FormField { Name = "", Id = "", DisplayName = "KeePass username", Type = FormFieldType.FFTusername, Value = user },
                    new FormField { Name = "", Id = "", DisplayName = "KeePass password", Type = FormFieldType.FFTpassword, Value = password },
                    new FormField { Name = "kdnr", Id = "kdnr", DisplayName = "Kundennummer", Type = FormFieldType.FFTtext, Value = "4711" }
                }
            };
        }

        private static FerryService Service(PwDatabase db)
        {
            return new FerryService(new DatabaseHost(db), new string[0], null);
        }

        private static bool Rejected(Action call)
        {
            return Try(call) is PlaceholderRejectedException;
        }

        // Ohne KeePass-Fenster endet ein Aufruf, der gespeichert hat, mit einer NullReferenceException (Datenbank speichern)
        private static Exception Try(Action call)
        {
            try
            {
                call();
                return null;
            }
            catch (PlaceholderRejectedException ex)
            {
                return ex;
            }
            catch (NullReferenceException ex)
            {
                return ex;
            }
        }

        /// <summary>KeePass ohne Fenster mit einer offenen Testdatenbank im Speicher</summary>
        internal sealed class DatabaseHost : IPluginHost
        {
            public DatabaseHost(PwDatabase db) { Database = db; }
            public PwDatabase Database { get; }
            public AceCustomConfig CustomConfig { get; } = new AceCustomConfig();
            public MainForm MainWindow => null;
            public CommandLineArgs CommandLineArgs => null;
            public CipherPool CipherPool => null;
            public KeyProviderPool KeyProviderPool => null;
            public KeyValidatorPool KeyValidatorPool => null;
            public FileFormatPool FileFormatPool => null;
            public TempFilesPool TempFilesPool => null;
            public EcasPool EcasPool => null;
            public EcasTriggerSystem TriggerSystem => null;
            public CustomPwGeneratorPool PwGeneratorPool => null;
            public ColumnProviderPool ColumnProviderPool => null;
            public System.Resources.ResourceManager Resources => null;
        }
    }
}
