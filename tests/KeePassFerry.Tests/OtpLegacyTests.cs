using System;
using System.IO;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Zwei-Faktor-Schlüssel von KeeOtp/KeeOtp2 (key=... im Feld "otp") und KeeTrayTOTP (TOTP Seed, TOTP Settings; #84):
    /// lesen ohne Änderung am Eintrag, Umwandlung erst beim Speichern
    /// </summary>
    [TestClass]
    public class OtpLegacyTests
    {
        // RFC-6238-Testschlüssel "12345678901234567890"; Codes für Sekunde 59
        private const string Secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";
        private static readonly DateTime At59 = new DateTime(1970, 1, 1, 0, 0, 59, DateTimeKind.Utc);

        private string _file;

        [TestInitialize]
        public void CreateFile()
        {
            _file = Path.GetTempFileName();
        }

        [TestCleanup]
        public void DeleteFile()
        {
            File.Delete(_file);
        }

        private PwDatabase Db()
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = _file }, new CompositeKey());
            return db;
        }

        private static PwEntry Entry(PwDatabase db, params string[] fields)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "Spielwiese"));
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "alice"));
            for (int i = 0; i < fields.Length; i += 2) e.Strings.Set(fields[i], new ProtectedString(true, fields[i + 1]));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private string Code(params string[] fields)
        {
            PwDatabase db = Db();
            TotpResult r = Totp.Compute(Entry(db, fields), db, At59);
            return r == null ? null : r.code;
        }

        [DataTestMethod]
        [DataRow("key=" + Secret, "287082")]
        [DataRow("key=gezd gnbv gy3t qojq gezd gnbv gy3t qojq", "287082")]
        [DataRow("key=" + Secret + "&step=60", "755224")]
        [DataRow("key=" + Secret + "&size=8", "94287082")]
        [DataRow("key=" + Secret + "&size=8&otpHashMode=Sha256", "32247374")]
        [DataRow("key=" + Secret + "&size=8&otpHashMode=Sha512", "69342147")]
        [DataRow("key=12345678901234567890&encoding=UTF8", "287082")]
        [DataRow("key=3132333435363738393031323334353637383930&encoding=Hex", "287082")]
        [DataRow("key=MTIzNDU2Nzg5MDEyMzQ1Njc4OTA=&encoding=Base64", "287082")]
        [DataRow("key=MTIzNDU2Nzg5MDEyMzQ1Njc4OTA%3d&encoding=Base64", "287082")]
        [DataRow("key=" + Secret + "&type=Steam", "PV9M4")]
        [DataRow("key=" + Secret + "&encoder=steam", "PV9M4")]
        public void KeeOtp_Codes(string otp, string code)
        {
            Assert.AreEqual(code, Code("otp", otp));
        }

        [DataTestMethod]
        [DataRow("key=" + Secret + "&type=Hotp&counter=3")]
        [DataRow("key=" + Secret + "&otpHashMode=Md5")]
        [DataRow("key=" + Secret + "&size=3")]
        [DataRow("key=" + Secret + "&step=0")]
        [DataRow("key=" + Secret + "&encoding=Base85")]
        [DataRow("key=")]
        [DataRow("key=1890")]
        [DataRow("step=30")]
        [DataRow("irgendwas")]
        public void KeeOtp_Unknown_NoCodeInsteadOfWrongOne(string otp)
        {
            Assert.IsNull(Code("otp", otp));
        }

        [TestMethod]
        public void KeeOtp_Base64WithPlus_IsNotDecodedAsUrl()
        {
            PwEntry e = Entry(Db(), "otp", "key=+/+++/+++/+++/++AQ==&encoding=Base64");
            CollectionAssert.AreEqual(Convert.FromBase64String("+/+++/+++/+++/++AQ=="), OtpSync.FromLegacy(e.Strings).Key);
        }

        [DataTestMethod]
        [DataRow(null, "287082")]
        [DataRow("30;6", "287082")]
        [DataRow("60;6", "755224")]
        [DataRow("30;8", "94287082")]
        [DataRow("30;8;https://example.com", "94287082")]
        [DataRow("30;S", "PV9M4")]
        [DataRow("30;4", null)]
        [DataRow("0;6", null)]
        [DataRow("30", null)]
        public void KeeTray_Codes(string settings, string code)
        {
            Assert.AreEqual(code, settings == null
                ? Code("TOTP Seed", Secret)
                : Code("TOTP Seed", Secret, "TOTP Settings", settings));
        }

        [TestMethod]
        public void KnownFormats_ComeFirst()
        {
            Assert.AreEqual("287082", Code("otp", "otpauth://totp/x?secret=" + Secret, "TOTP Seed", "JBSWY3DPEHPK3PXP"));
        }

        [DataTestMethod]
        [DataRow("otp", "key=" + Secret)]
        [DataRow("TOTP Seed", Secret)]
        public void Sync_LeavesEntryAlone(string field, string value)
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db, field, value);
            Assert.AreEqual(OtpSync.Change.None, OtpSync.Sync(e, db));
            Assert.AreEqual(0u, e.History.UCount);
            Assert.AreEqual(3u, e.Strings.UCount);
            Assert.IsTrue(Totp.HasTotp(e));
            Assert.IsTrue(OtpSync.IsLegacyOnly(e.Strings));
        }

        [DataTestMethod]
        [DataRow("otp", "key=" + Secret + "&step=60&size=8&otpHashMode=Sha256", null)]
        [DataRow("TOTP Seed", Secret, "60;8")]
        [DataRow("TOTP Seed", Secret, "30;S")]
        [DataRow("otp", "key=" + Secret + "&type=Steam", null)]
        public void Save_ConvertsUnchangedKey(string field, string value, string settings)
        {
            PwDatabase db = Db();
            PwEntry e = settings == null ? Entry(db, field, value) : Entry(db, field, value, "TOTP Settings", settings);
            string id = e.Uuid.ToHexString();
            string before = Totp.Compute(e, db, At59).code;
            bool steam = before.Length == 5;
            var service = new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], null);
            string uri = service.GetEntryOtpUri(id, "");
            StringAssert.StartsWith(uri, "otpauth://totp/");
            // Ohne KeePass-Fenster endet das Speichern der Datenbank mit einer NullReferenceException
            try { service.SetTotp(id, "", uri, true); }
            catch (NullReferenceException) { }

            Assert.AreEqual(uri, e.Strings.ReadSafe("otp"));
            Assert.IsFalse(e.Strings.Exists("TOTP Seed"));
            Assert.IsFalse(e.Strings.Exists("TOTP Settings"));
            Assert.AreEqual(!steam, e.Strings.Exists("TimeOtp-Secret-Base32"));
            Assert.AreEqual(before, Totp.ComputeFromUri(e.Strings.ReadSafe("otp"), At59).code);
            Assert.IsFalse(OtpSync.IsLegacyOnly(e.Strings));
            Assert.AreEqual(value, e.History.GetAt(0).Strings.ReadSafe(field), "Alter Stand in der Chronik");
            Assert.AreEqual(OtpSync.Change.None, OtpSync.Sync(e, db));
        }

        [TestMethod]
        public void TraySeed_IsNotShownAsNormalField()
        {
            PwDatabase db = Db();
            PwEntry e = Entry(db, "TOTP Seed", Secret, "TOTP Settings", "30;6", "PIN", "1");
            var service = new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], null);
            EntryExtras x = service.GetEntryExtras(e.Uuid.ToHexString(), "");
            Assert.AreEqual(1, x.fields.Length);
            Assert.AreEqual("PIN", x.fields[0].name);
            Assert.IsTrue(x.hasOtp);
            Assert.IsTrue(x.otpLegacy);
            Assert.IsNull(service.GetEntryFieldValue(e.Uuid.ToHexString(), "", "TOTP Seed", false));
        }
    }
}
