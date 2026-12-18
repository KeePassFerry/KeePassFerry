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
        public void Origins_AreCompleteExtensionAddresses()
        {
            Assert.AreEqual(2, PrereleaseExtension.Origins.Length);
            foreach (string origin in PrereleaseExtension.Origins)
                StringAssert.Matches(origin, new System.Text.RegularExpressions.Regex("^chrome-extension://[a-p]{32}/$"));
        }
    }
}
