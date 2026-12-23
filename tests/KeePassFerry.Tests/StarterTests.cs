using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using KeePassFerry.Installer;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    // Starter KeePassFerry-Installer.exe (installer/starter)
    [TestClass]
    public class StarterTests
    {
        private const string Hash = "aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11";

        private static bool Parse(string text, out string version, out string hash)
        {
            return Starter.ParseSums(Encoding.ASCII.GetBytes(text), out version, out hash);
        }

        [TestMethod]
        public void ParseSums_ReadsVersionAndChecksum()
        {
            string version, hash;
            Assert.IsTrue(Parse(Hash.ToUpper() + "  KeePassFerry-Setup.exe\n" + Hash + "  KeePassFerry-Setup-1.0.57.exe\nBB  KeePassFerry-Installer.exe\n", out version, out hash));
            Assert.AreEqual("1.0.57", version);
            Assert.AreEqual(Hash, hash);
        }

        [TestMethod]
        public void ParseSums_RejectsIncompleteLists()
        {
            string version, hash;
            Assert.IsFalse(Parse(Hash + "  KeePassFerry-Setup.exe\n", out version, out hash));
            Assert.IsFalse(Parse(Hash + "  KeePassFerry-Setup.exe\nbb11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11aa11  KeePassFerry-Setup-1.0.57.exe\n", out version, out hash));
            Assert.IsFalse(Parse("AA  KeePassFerry-Setup.exe\nAA  KeePassFerry-Setup-1.0.57.exe\n", out version, out hash));
            Assert.IsFalse(Parse("", out version, out hash));
        }

        // Ältere Plugins lesen dieselbe Liste: die Zeile des Starters darf ihr Update nicht stören
        [TestMethod]
        public void InstallerLine_IsIgnoredByPluginUpdater()
        {
            FerryUpdater.Release r = FerryUpdater.ParseSums(Encoding.ASCII.GetBytes(
                Hash + "  KeePassFerry-Setup.exe\n" + Hash + "  KeePassFerry-Setup-1.0.57.exe\nbb  KeePassFerry-Installer.exe\n"));
            Assert.IsNull(r.Error);
            Assert.AreEqual("1.0.57", r.Version);
        }

        [TestMethod]
        public void PublicKey_IsTheReleaseKey()
        {
            Assert.AreEqual(FerryReleaseKey.PublicKeyXml, Starter.PublicKeyXml);
        }

        [TestMethod]
        public void SignatureValid_RejectsForeignSignature()
        {
            byte[] data = Encoding.ASCII.GetBytes(Hash + "  KeePassFerry-Setup.exe\n");
            using (var rsa = new RSACng(3072))
            {
                byte[] signature = rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                Assert.IsFalse(Starter.SignatureValid(data, signature));
            }
            Assert.IsFalse(Starter.SignatureValid(data, new byte[0]));
        }

        [TestMethod]
        public void AllowedHost_OnlyGitHubOverHttps()
        {
            Assert.IsTrue(Starter.AllowedHost(new Uri("https://github.com/KeePassFerry/KeePassFerry/releases/latest/download/x")));
            Assert.IsTrue(Starter.AllowedHost(new Uri("https://release-assets.githubusercontent.com/x")));
            Assert.IsFalse(Starter.AllowedHost(new Uri("http://github.com/x")));
            Assert.IsFalse(Starter.AllowedHost(new Uri("https://github.com.example.org/x")));
            Assert.IsFalse(Starter.AllowedHost(new Uri("https://example.org/githubusercontent.com")));
        }

        // Die eingecheckte Datei ist genau die, deren Prüfsumme festgehalten ist (sie darf sich nicht unbemerkt ändern)
        [TestMethod]
        public void InstallerBinary_MatchesRecordedChecksum()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "starter");
            string recorded = File.ReadAllText(Path.Combine(dir, "KeePassFerry-Installer.sha256")).Trim().Split(' ')[0];
            string actual;
            using (var sha = SHA256.Create())
            using (var file = File.OpenRead(Path.Combine(dir, "KeePassFerry-Installer.exe")))
                actual = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(recorded, actual);
        }
    }
}
