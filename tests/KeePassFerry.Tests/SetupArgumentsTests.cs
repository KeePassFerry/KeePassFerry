using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>Update aus KeePass und Browser: Setup läuft wie von Hand gestartet, nur der KeePass-Ordner ist gesetzt</summary>
    [TestClass]
    public class SetupArgumentsTests
    {
        [TestMethod]
        public void OnlyTheKeePassFolderIsPassed()
        {
            Assert.AreEqual("/DIR=\"C:\\Program Files\\KeePass\"", FerryUpdater.SetupArguments(@"C:\Program Files\KeePass"));
        }
    }
}
