using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class UpdateVersionTests
    {
        private static FerryUpdater.Release Parse(string text)
        {
            return FerryUpdater.ParseSums(Encoding.ASCII.GetBytes(text));
        }

        [TestMethod]
        public void ReleaseUrlFor_OnlyAcceptsPlainVersions()
        {
            Assert.AreEqual("https://github.com/KeePassFerry/KeePassFerry/releases/download/v1.0.53/", FerryUpdater.ReleaseUrlFor("1.0.53"));
            foreach (string bad in new[] { null, "", "1.0", "1.0.53.1", "v1.0.53", "1.0.53/../v1.0.1", "1.0.53\n", " 1.0.53", "../x", "1.0.٣" })
                Assert.IsNull(FerryUpdater.ReleaseUrlFor(bad), bad);
        }

        [TestMethod]
        public void SmartAppControl_OnlyCountsWhenEnabled()
        {
            Assert.IsTrue(FerryUpdater.IsSmartAppControlOn(1));
            foreach (object state in new object[] { null, 0, 2, "1" })
                Assert.IsFalse(FerryUpdater.IsSmartAppControlOn(state));
        }

        [TestMethod]
        public void RestartPending_OnlyForNewerVersionOnDisk()
        {
            Assert.AreEqual("1.0.54", FerryRestart.Pending("1.0.54", "1.0.53"));
            Assert.AreEqual("1.0.100", FerryRestart.Pending("1.0.100", "1.0.99"));
            foreach (string same in new[] { "1.0.53", "1.0.52", "", null, "x" })
                Assert.AreEqual("", FerryRestart.Pending(same, "1.0.53"), same);
            // Laufendes Plugin und Datei stammen aus demselben Build
            Assert.AreEqual("", FerryRestart.PendingVersion());
        }

        [TestMethod]
        public void ParseSums_ReadsPluginVersionAndChecksum()
        {
            FerryUpdater.Release r = Parse("AA11  KeePassFerry-Setup.exe\nAA11  KeePassFerry-Setup-1.0.53.exe\nBB  KeePassFerry-Extension-1.0.54.zip\n");
            Assert.IsNull(r.Error);
            Assert.AreEqual("1.0.53", r.Version);
            Assert.AreEqual("aa11", r.SetupHash);
            Assert.AreEqual("signature_invalid", Parse("AA  KeePassFerry-Setup.exe\nBB  KeePassFerry-Setup-1.0.53.exe\n").Error);
            Assert.AreEqual("signature_invalid", Parse("AA  KeePassFerry-Setup.exe\n").Error);
            Assert.AreEqual("signature_invalid", Parse("").Error);
        }

        [TestMethod]
        public void Reject_OnlyInstallsRequestedNewerVersion()
        {
            var r = new FerryUpdater.Release { Version = "1.0.54", SetupHash = "aa" };
            Assert.IsNull(FerryUpdater.Reject(r, "1.0.54", "1.0.53"));
            Assert.IsNull(FerryUpdater.Reject(r, null, "1.0.53"));
            Assert.AreEqual("signature_invalid", FerryUpdater.Reject(r, "1.0.55", "1.0.53"));
            Assert.AreEqual("uptodate", FerryUpdater.Reject(r, "1.0.54", "1.0.54"));
            Assert.AreEqual("uptodate", FerryUpdater.Reject(r, null, "1.0.60"));
            Assert.AreEqual("download_failed", FerryUpdater.Reject(new FerryUpdater.Release { Error = "download_failed" }, null, "1.0.53"));
        }

        [TestMethod]
        public void CheckRequested_RefusesInvalidAndOlderVersionsWithoutDownload()
        {
            Assert.AreEqual("download_failed", FerryUpdater.CheckRequested("latest"));
            Assert.AreEqual("uptodate", FerryUpdater.CheckRequested("1.0.1"));
            Assert.AreEqual("uptodate", FerryUpdater.CheckRequested(FerryUpdater.InstalledVersion));
        }
    }
}
