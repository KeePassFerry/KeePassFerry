using System;
using System.Security.Cryptography;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Kennzeichen UV ("Nutzer geprüft") in den authenticatorData der Anmeldung: gesetzt nur, wenn die Erweiterung es
    /// verlangt (Website ohne userVerification "discouraged"); UP immer
    /// </summary>
    [TestClass]
    public class PasskeyUserVerificationTests
    {
        [TestMethod]
        public void GetAssertion_SetsUvOnlyWhenAsked()
        {
            PwDatabase db = Db();
            PwEntry e = PasskeyEntry(db, "example.com");
            var service = new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], null);
            string hash = B64Url(new byte[32]);

            byte withUv = FlagsOf(service.PasskeyGetAssertion(e.Uuid.ToHexString(), "", "example.com", hash, true));
            byte withoutUv = FlagsOf(service.PasskeyGetAssertion(e.Uuid.ToHexString(), "", "example.com", hash, false));

            Assert.AreEqual(0x04, withUv & 0x04, "UV");
            Assert.AreEqual(0, withoutUv & 0x04, "kein UV");
            Assert.AreEqual(0x01, withUv & 0x01, "UP");
            Assert.AreEqual(0x01, withoutUv & 0x01, "UP");
        }

        private static byte FlagsOf(PasskeyAssertionResult r)
        {
            Assert.AreEqual("ok", r.status);
            string s = r.authenticatorData.Replace('-', '+').Replace('_', '/');
            s += new string('=', (4 - s.Length % 4) % 4);
            return Convert.FromBase64String(s)[32];
        }

        private static PwEntry PasskeyEntry(PwDatabase db, string rpId)
        {
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "Shop"));
            using (CngKey key = CngKey.Create(CngAlgorithm.ECDsaP256, null,
                       new CngKeyCreationParameters { ExportPolicy = CngExportPolicies.AllowPlaintextExport }))
            {
                e.Strings.Set("KPEX_PASSKEY_PRIVATE_KEY_PEM", new ProtectedString(true, PasskeyCrypto.ToPem(key.Export(CngKeyBlobFormat.Pkcs8PrivateBlob))));
            }
            e.Strings.Set("KPEX_PASSKEY_CREDENTIAL_ID", new ProtectedString(true, B64Url(new byte[32])));
            e.Strings.Set("KPEX_PASSKEY_RELYING_PARTY", new ProtectedString(false, rpId));
            db.RootGroup.AddEntry(e, true);
            return e;
        }

        private static PwDatabase Db()
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = "test.kdbx" }, new CompositeKey());
            db.RecycleBinEnabled = false;
            return db;
        }

        private static string B64Url(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
