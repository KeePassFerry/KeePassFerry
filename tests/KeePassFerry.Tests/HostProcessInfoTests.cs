using System;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Herkunft und Browser des Native-Messaging-Hosts, vom Plugin selbst ermittelt (Hinweis aus einem Sicherheitsreview)
    /// </summary>
    [TestClass]
    public class HostProcessInfoTests
    {
        [TestMethod]
        public void Origin_FromChromiumAndFirefoxCommandLines()
        {
            // Wie Edge/Chrome den Host starten (über cmd.exe, Argumente des Hosts)
            Assert.AreEqual("chrome-extension://ghkhbdnhojpeibdjdlgojfdjhedapmhg/",
                HostProcessInfo.OriginFromArguments(new[] { "chrome-extension://ghkhbdnhojpeibdjdlgojfdjhedapmhg/", "--parent-window=0" }));
            // Firefox: Pfad des Manifests, dann die Add-on-ID
            Assert.AreEqual("keepassferry@keepassferry",
                HostProcessInfo.OriginFromArguments(new[] { @"C:\Users\x\AppData\Local\KeePassFerry\keepassferry.firefox.json", "keepassferry@keepassferry" }));
            Assert.IsNull(HostProcessInfo.OriginFromArguments(new string[0]));
            Assert.IsNull(HostProcessInfo.OriginFromArguments(new[] { "--fake" }));
        }

        [TestMethod]
        public void OnlyOurExtensionsAreAllowed()
        {
            bool testBuild;
            NativeHostRegistration.AllowDevExtension = false;
            Assert.IsTrue(NativeHostRegistration.IsAllowedOrigin("chrome-extension://ghkhbdnhojpeibdjdlgojfdjhedapmhg/", out testBuild));
            Assert.IsFalse(testBuild);
            Assert.IsTrue(NativeHostRegistration.IsAllowedOrigin("keepassferry@keepassferry", out testBuild));
            Assert.IsFalse(NativeHostRegistration.IsAllowedOrigin("chrome-extension://aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa/", out testBuild));
            Assert.IsFalse(NativeHostRegistration.IsAllowedOrigin(null, out testBuild));
            // Testversion nur mit "Testversion zulassen"
            Assert.IsFalse(NativeHostRegistration.IsAllowedOrigin("chrome-extension://pjafpdemjepcjioimoicjogcmkijighm/", out testBuild));
            NativeHostRegistration.AllowDevExtension = true;
            try
            {
                Assert.IsTrue(NativeHostRegistration.IsAllowedOrigin("chrome-extension://pjafpdemjepcjioimoicjogcmkijighm/", out testBuild));
                Assert.IsTrue(testBuild);
            }
            finally
            {
                NativeHostRegistration.AllowDevExtension = false;
            }
        }

        [TestMethod]
        public void ReplacedHost_OnlyTheNameGivenBySetup()
        {
            const string host = @"C:\KeePass\Plugins\KeePassFerry\KeePassFerryHost.exe";
            Assert.IsTrue(HostProcessInfo.IsReplacedHost(host + ".20261219152429.old", host));
            foreach (string other in new[] { host, host + ".old", host + ".2026.old", host + ".20261219152429.old.exe",
                host + @".20261219152429.old\x.exe", @"C:\Temp\KeePassFerryHost.exe.20261219152429.old", null })
                Assert.IsFalse(HostProcessInfo.IsReplacedHost(other, host), other);
        }

        // Wie beim Update aus einem anderen Windows-Konto: Programm läuft, seine Datei wird umbenannt
        [TestMethod]
        public void ReplacedHost_RunningProcessIsRecognizedAndEnded()
        {
            string dir = Path.Combine(Path.GetTempPath(), "KeePassFerryTest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string host = Path.Combine(dir, "KeePassFerryHost.exe");
            string old = host + ".20261219152429.old";
            File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), host);
            using (Process child = Process.Start(new ProcessStartInfo(host, "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }))
            {
                try
                {
                    File.Move(host, old);
                    string running = HostProcessInfo.ImagePathOf(child.Handle);
                    Assert.IsTrue(HostProcessInfo.IsReplacedHost(running, Path.Combine(Path.GetDirectoryName(running), "KeePassFerryHost.exe")), running);
                    Assert.IsTrue(HostProcessInfo.Terminate((uint)child.Id));
                    Assert.IsTrue(child.WaitForExit(5000));
                }
                finally
                {
                    if (!child.HasExited) child.Kill();
                    File.Delete(old);
                    Directory.Delete(dir);
                }
            }
        }

        [TestMethod]
        public void Inspect_ReadsArgumentsAndParentOfARealProcess()
        {
            var start = new ProcessStartInfo("cmd.exe", "/d /c ping -n 5 127.0.0.1 > nul")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process child = Process.Start(start))
            {
                try
                {
                    HostProcessInfo info = HostProcessInfo.Inspect((uint)child.Id);
                    Assert.IsNotNull(info);
                    CollectionAssert.Contains(info.Arguments, "/d");
                    // Elternprozess ist der Testlauf selbst
                    Assert.IsNotNull(info.BrowserExe);
                    Assert.IsFalse(info.BrowserKnown);
                }
                finally
                {
                    if (!child.HasExited) child.Kill();
                }
            }
        }
    }
}
