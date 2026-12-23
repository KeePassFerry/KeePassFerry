using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class PrereleaseTests
    {
        [TestMethod]
        public void Origins_AreCompleteExtensionAddresses()
        {
            Assert.AreEqual(2, PrereleaseExtension.Origins.Length);
            foreach (string origin in PrereleaseExtension.Origins)
                StringAssert.Matches(origin, new System.Text.RegularExpressions.Regex("^chrome-extension://[a-p]{32}/$"));
        }
    }
}
