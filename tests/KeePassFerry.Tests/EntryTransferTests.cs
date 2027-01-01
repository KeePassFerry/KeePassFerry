using System;
using System.Linq;
using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Passkey und Einmalcode-Schlüssel zwischen Einträgen übertragen und entfernen (Menü am Eintrag)
    /// </summary>
    [TestClass]
    public class EntryTransferTests
    {
        private const string Uri = "otpauth://totp/Spielwiese:alice?secret=GEZDGNBVGY3TQOJQ&issuer=Spielwiese";
        private const string OtherUri = "otpauth://totp/Spielwiese:bob?secret=JBSWY3DPEHPK3PXP";

        private static PwDatabase Db()
        {
            return new PwDatabase { RootGroup = new PwGroup(true, true, "Root", PwIcon.Folder), HistoryMaxItems = 10 };
        }

        private static PwEntry Entry(PwDatabase db, string title, params string[] fields)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, title));
            for (int i = 0; i < fields.Length; i += 2) e.Strings.Set(fields[i], new ProtectedString(true, fields[i + 1]));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static string[] Names(PwEntry e)
        {
            return e.Strings.Select(kv => kv.Key).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        private static PwEntry WithPasskey(PwDatabase db, string id)
        {
            return Entry(db, "Quelle", PwDefs.UserNameField, "alice", PwDefs.UrlField, "https://example.com", "Notiz", "x",
                "KPEX_PASSKEY_CREDENTIAL_ID", id, "KPEX_PASSKEY_PRIVATE_KEY_PEM", "pem-" + id,
                "KPEX_PASSKEY_RELYING_PARTY", "example.com", "KPEX_PASSKEY_PRF", "prf-" + id, "KPEX_PASSKEY_FUTURE", "neu");
        }

        [TestMethod]
        public void Passkey_CopiesOnlyPasskeyFields_AcrossDatabases()
        {
            PwDatabase from = Db(), to = Db();
            PwEntry source = WithPasskey(from, "A");
            PwEntry target = Entry(to, "Ziel");
            string[] sourceBefore = Names(source);
            Assert.IsFalse(EntryTransfer.WouldReplace(target, EntrySecret.Passkey));

            EntryTransfer.Write(source, target, to, EntrySecret.Passkey);

            CollectionAssert.AreEqual(new[] { "KPEX_PASSKEY_CREDENTIAL_ID", "KPEX_PASSKEY_FUTURE", "KPEX_PASSKEY_PRF",
                "KPEX_PASSKEY_PRIVATE_KEY_PEM", "KPEX_PASSKEY_RELYING_PARTY", PwDefs.TitleField }, Names(target));
            Assert.AreEqual("Ziel", target.Strings.ReadSafe(PwDefs.TitleField));
            Assert.AreEqual("pem-A", target.Strings.ReadSafe("KPEX_PASSKEY_PRIVATE_KEY_PEM"));
            Assert.IsTrue(target.Strings.Get("KPEX_PASSKEY_PRIVATE_KEY_PEM").IsProtected);
            Assert.AreEqual(1u, target.History.UCount);
            CollectionAssert.AreEqual(sourceBefore, Names(source));
            Assert.AreEqual(0u, source.History.UCount);
        }

        [TestMethod]
        public void Passkey_Replace_LeavesNothingOfTheOldOne()
        {
            PwDatabase db = Db();
            PwEntry source = Entry(db, "Quelle", "KPEX_PASSKEY_CREDENTIAL_ID", "B", "KPEX_PASSKEY_PRIVATE_KEY_PEM", "pem-B");
            PwEntry target = WithPasskey(db, "A");
            Assert.IsTrue(EntryTransfer.WouldReplace(target, EntrySecret.Passkey));

            EntryTransfer.Write(source, target, db, EntrySecret.Passkey);

            Assert.AreEqual("B", target.Strings.ReadSafe("KPEX_PASSKEY_CREDENTIAL_ID"));
            Assert.IsFalse(target.Strings.Exists("KPEX_PASSKEY_PRF"), "PRF-Geheimnis des alten Passkeys");
            Assert.AreEqual("prf-A", target.History.GetAt(0).Strings.ReadSafe("KPEX_PASSKEY_PRF"));
        }

        [TestMethod]
        public void Passkey_Remove_KeepsTheRestAndTheHistory()
        {
            PwDatabase db = Db();
            PwEntry e = WithPasskey(db, "A");
            EntryTransfer.Remove(e, db, EntrySecret.Passkey);
            Assert.IsFalse(EntryTransfer.Has(e, EntrySecret.Passkey));
            CollectionAssert.AreEqual(new[] { "Notiz", PwDefs.TitleField, PwDefs.UrlField, PwDefs.UserNameField }.OrderBy(n => n, StringComparer.Ordinal).ToArray(), Names(e));
            Assert.AreEqual("pem-A", e.History.GetAt(0).Strings.ReadSafe("KPEX_PASSKEY_PRIVATE_KEY_PEM"));
        }

        [TestMethod]
        public void Otp_CopiesBothFormats_AndStaysInSync()
        {
            PwDatabase from = Db(), to = Db();
            PwEntry source = Entry(from, "Quelle", Totp.OtpField, Uri, "Notiz", "x");
            OtpSync.Sync(source, from);
            PwEntry target = Entry(to, "Ziel", Totp.OtpField, OtherUri);
            OtpSync.Sync(target, to);
            Assert.IsTrue(EntryTransfer.WouldReplace(target, EntrySecret.Otp));

            EntryTransfer.Write(source, target, to, EntrySecret.Otp);

            Assert.AreEqual(Uri, target.Strings.ReadSafe(Totp.OtpField));
            Assert.IsTrue(OtpSync.FromNative(target.Strings).SameKeyAs(OtpSync.FromUri(Uri)));
            Assert.IsFalse(target.Strings.Exists("Notiz"));
            Assert.AreEqual(OtpSync.Change.None, OtpSync.Sync(target, to), "Abgleich ändert nichts mehr");
        }

        [TestMethod]
        public void Otp_SingleFormat_IsCompletedByTheSync()
        {
            PwDatabase db = Db();
            PwEntry source = Entry(db, "Quelle", Totp.OtpField, Uri);
            PwEntry target = Entry(db, "Ziel");
            EntryTransfer.Write(source, target, db, EntrySecret.Otp);
            Assert.AreEqual(OtpSync.Change.AddedNative, OtpSync.Sync(target, db));
            EntryTransfer.Remove(target, db, EntrySecret.Otp);
            Assert.IsFalse(EntryTransfer.WouldReplace(target, EntrySecret.Otp));
            Assert.AreEqual(OtpSync.Change.None, OtpSync.Sync(target, db), "Abgleich holt nichts zurück");
        }

        [TestMethod]
        public void Otp_OtherFormats_AreIgnored()
        {
            PwDatabase db = Db();
            PwEntry keeOtp = Entry(db, "KeeOtp", Totp.OtpField, "key=GEZDGNBVGY3TQOJQ&size=6");
            PwEntry tray = Entry(db, "Tray", OtpSync.TraySeed, "GEZDGNBVGY3TQOJQ");
            PwEntry counter = Entry(db, "HOTP", "HmacOtp-Secret-Base32", "GEZDGNBVGY3TQOJQ");
            foreach (PwEntry e in new[] { keeOtp, tray, counter }) Assert.IsFalse(EntryTransfer.Has(e, EntrySecret.Otp), e.Strings.ReadSafe(PwDefs.TitleField));
            Assert.IsTrue(EntryTransfer.WouldReplace(keeOtp, EntrySecret.Otp), "Feld otp würde überschrieben");

            PwEntry both = Entry(db, "Beide", Totp.OtpField, "key=GEZDGNBVGY3TQOJQ&size=6");
            OtpSync.WriteNative(both.Strings, OtpSync.FromUri(OtherUri));
            PwEntry target = Entry(db, "Ziel");
            EntryTransfer.Write(both, target, db, EntrySecret.Otp);
            Assert.IsFalse(target.Strings.Exists(Totp.OtpField));
            Assert.IsTrue(OtpSync.FromNative(target.Strings).SameKeyAs(OtpSync.FromUri(OtherUri)));
        }

        [TestMethod]
        public void PasskeyAlgorithm_IsReadFromTheKey()
        {
            Assert.AreEqual("ES256", PasskeyAlgorithm.Name(Ec("nistP256")));
            Assert.AreEqual("ES384", PasskeyAlgorithm.Name(Ec("nistP384")));
            Assert.AreEqual("ES512", PasskeyAlgorithm.Name(Ec("nistP521")));
            Assert.AreEqual("RS256", PasskeyAlgorithm.Name("-----BEGIN PRIVATE KEY-----\n" + Convert.ToBase64String(Hex.Bytes("30820276020100300D06092A864886F70D0101010500")) + "\n-----END PRIVATE KEY-----"));
            Assert.AreEqual("ML-DSA-87", PasskeyAlgorithm.Name("-----BEGIN PRIVATE KEY-----\r\n" + Convert.ToBase64String(Hex.Bytes("3034020100300B0609608648016503040313")) + "\r\n-----END PRIVATE KEY-----"));
            Assert.IsNull(PasskeyAlgorithm.Name("kein Schlüssel"));
            Assert.IsNull(PasskeyAlgorithm.Name(""));
        }

        private static string Ec(string curve)
        {
            using (var key = System.Security.Cryptography.CngKey.Create(
                curve == "nistP256" ? System.Security.Cryptography.CngAlgorithm.ECDsaP256
                : curve == "nistP384" ? System.Security.Cryptography.CngAlgorithm.ECDsaP384
                : System.Security.Cryptography.CngAlgorithm.ECDsaP521, null,
                new System.Security.Cryptography.CngKeyCreationParameters { ExportPolicy = System.Security.Cryptography.CngExportPolicies.AllowPlaintextExport }))
                return PasskeyCrypto.ToPem(key.Export(System.Security.Cryptography.CngKeyBlobFormat.Pkcs8PrivateBlob));
        }

        [TestMethod]
        public void QrCodeUri_ShowsResolvedReferences()
        {
            var db = new PwDatabase();
            db.New(new KeePassLib.Serialization.IOConnectionInfo { Path = "qr.kdbx" }, new KeePassLib.Keys.CompositeKey());
            Func<string, string, string, PwEntry> add = (title, user, otp) =>
            {
                var e = new PwEntry(true, true);
                e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, title));
                e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, user));
                if (otp != null) e.Strings.Set("otp", new ProtectedString(true, otp));
                db.RootGroup.AddEntry(e, true);
                return e;
            };
            PwEntry original = add("Original", "alice@example.com", null);
            string reference = "{REF:U@I:" + original.Uuid.ToHexString() + "}";

            // Nur die KeePass-Felder
            PwEntry native = add("Kopie", reference, null);
            native.Strings.Set("TimeOtp-Secret-Base32", new ProtectedString(true, "JBSWY3DPEHPK3PXP"));
            StringAssert.Contains(OtpSync.UriForOtherDevice(native, db), "otpauth://totp/Kopie%3Aalice%40example.com?secret=JBSWY3DPEHPK3PXP&");

            // Referenz in der gespeicherten URI: ersetzt, Schlüssel und Einstellungen bleiben
            PwEntry stored = add("Kopie", reference, "otpauth://totp/" + System.Uri.EscapeDataString("Kopie:" + reference) + "?secret=JBSWY3DPEHPK3PXP&issuer=Kopie&period=60&digits=8&algorithm=SHA256");
            Assert.AreEqual("otpauth://totp/Kopie%3Aalice%40example.com?secret=JBSWY3DPEHPK3PXP&issuer=Kopie&period=60&digits=8&algorithm=SHA256", OtpSync.UriForOtherDevice(stored, db));

            // Sonst unverändert; ohne Schlüssel nichts
            const string own = "otpauth://totp/ACME:bob?secret=JBSWY3DPEHPK3PXP&issuer=ACME&image=x";
            Assert.AreEqual(own, OtpSync.UriForOtherDevice(add("Kopie", reference, own), db));
            Assert.IsNull(OtpSync.UriForOtherDevice(original, db));
        }

        [TestMethod]
        public void OtpColumn_ShowsTheLastSeconds()
        {
            Func<int, TotpResult> left = n => new TotpResult { code = "123456", period = 30, remainingSeconds = n };
            Assert.AreEqual("123 456", OtpColumn.Text(left(6), true));
            Assert.AreEqual("123 456 (5)", OtpColumn.Text(left(5), true));
            Assert.AreEqual("123 456 (1)", OtpColumn.Text(left(1), true));
            Assert.AreEqual("123 456", OtpColumn.Text(left(1), false), "Dragging a cell takes only the code");
            Assert.AreEqual("", OtpColumn.Text(null, true));
        }

        [TestMethod]
        public void OtpColumn_RefreshesEverySecondOnlyBeforeACodeExpires()
        {
            Assert.IsFalse(OtpColumn.IsDue(301, 60, false));
            Assert.IsTrue(OtpColumn.IsDue(305, 60, false), "Every five seconds");
            for (int s = 325; s < 330; s++) Assert.IsTrue(OtpColumn.IsDue(s, 65, false), "Second " + s);
            Assert.IsFalse(OtpColumn.IsDue(331, 66, false));
            Assert.IsTrue(OtpColumn.IsDue(331, 66, true), "While a countdown is shown");
        }

        [TestMethod]
        public void OtpColumn_GroupsDigits()
        {
            Assert.AreEqual("123 456", OtpColumn.Grouped("123456"));
            Assert.AreEqual("1234 5678", OtpColumn.Grouped("12345678"));
            Assert.AreEqual("2B3C4", OtpColumn.Grouped("2B3C4"));
        }
    }
}
