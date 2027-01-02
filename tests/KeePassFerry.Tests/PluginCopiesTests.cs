using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class PluginCopiesTests
    {
        private string _dir;

        [TestInitialize]
        public void Create()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kpf-copies-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_dir, "Plugins", "KeePassFerry"));
        }

        [TestCleanup]
        public void Delete()
        {
            Directory.Delete(_dir, true);
        }

        private string Add(DateTime written, params string[] path)
        {
            string file = Path.Combine(new[] { _dir }.Concat(path).ToArray());
            File.WriteAllText(file, "");
            File.SetLastWriteTimeUtc(file, written);
            return file;
        }

        private static readonly DateTime Old = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime New = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private string Message()
        {
            return PluginCopies.Message(PluginCopies.Find(_dir), PluginCopies.ExpectedPath(_dir));
        }

        [TestMethod]
        public void OneCopy_MeansAnotherKeePassIsRunning()
        {
            Add(New, "Plugins", "KeePassFerry", "KeePassFerry.dll");
            // Reste eines Updates, Host und andere Plugins zählen nicht
            Add(Old, "Plugins", "KeePassFerry", "KeePassFerry.dll.20261221210637.old");
            Add(Old, "Plugins", "KeePassFerry", "KeePassFerryHost.exe");
            Add(Old, "Plugins", "KeeLiveSync.dll");
            Assert.AreEqual(1, PluginCopies.Find(_dir).Length);
            StringAssert.Contains(Message(), "another KeePass");
        }

        [TestMethod]
        public void TwoCopies_AreNamedAndTheOneFromTheSetupStays()
        {
            string expected = Add(Old, "Plugins", "KeePassFerry", "KeePassFerry.dll");
            string second = Add(New, "Plugins", "KeePassFerry (1).dll");
            string message = Message();
            StringAssert.Contains(message, second);
            Assert.IsTrue(message.EndsWith("\n\n" + expected), message);
            Assert.IsFalse(message.Contains("another KeePass"));
        }

        [TestMethod]
        public void TwoCopiesElsewhere_TheNewestStays()
        {
            Add(Old, "Plugins", "KeePassFerry.dll");
            string newest = Add(New, "KeePassFerry.dll");
            Assert.IsTrue(Message().EndsWith("\n\n" + newest));
        }

        [TestMethod]
        public void MissingFolder_CountsAsNoCopy()
        {
            Assert.AreEqual(0, PluginCopies.Find(Path.Combine(_dir, "missing")).Length);
        }
    }
}
