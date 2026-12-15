using System;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class PrereleaseTests
    {
        [TestMethod]
        public void VersionIn_ReadsSignedVersionFile()
        {
            byte[] file = Encoding.UTF8.GetBytes(":c2lnbmF0dXJl\nKeePassFerry:1.0.52\n:\n");
            Assert.AreEqual("1.0.52", FerryUpdater.VersionIn(file));
            Assert.IsNull(FerryUpdater.VersionIn(Encoding.UTF8.GetBytes(":x\nAnderes:1.0\n:\n")));
            Assert.IsNull(FerryUpdater.VersionIn(null));
        }

        [TestMethod]
        public void InstalledIn_FindsExtensionInAnyProfile()
        {
            string userData = Path.Combine(Path.GetTempPath(), "kpf-prerelease-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(userData, @"Profile 2\Extensions\abcdefghijklmnopabcdefghijklmnop"));
                Directory.CreateDirectory(Path.Combine(userData, @"Default\Extensions\other"));
                Assert.IsTrue(PrereleaseExtension.InstalledIn(userData, "abcdefghijklmnopabcdefghijklmnop"));
                Assert.IsFalse(PrereleaseExtension.InstalledIn(userData, "ponmlkjihgfedcbaponmlkjihgfedcba"));
                Assert.IsFalse(PrereleaseExtension.InstalledIn(Path.Combine(userData, "fehlt"), "abcdefghijklmnopabcdefghijklmnop"));
            }
            finally
            {
                Directory.Delete(userData, true);
            }
        }

        [TestMethod]
        public void NoStoreIds_NoExtraOrigins()
        {
            // Solange es die Prerelease-Store-Einträge nicht gibt, darf keine leere ID zugelassen werden
            foreach (string origin in PrereleaseExtension.Origins)
                Assert.AreNotEqual("chrome-extension:///", origin);
        }
    }
}
