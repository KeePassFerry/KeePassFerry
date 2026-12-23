using System;
using System.Diagnostics;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Persistent;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Adressmuster (regulärer Ausdruck) eines Eintrags: Ein Muster, das bei einer Adresse zu lange rechnet, hält die Suche
    /// nicht auf. Zum Zuordnen gilt es dann als nicht passend, zum Sperren als passend.
    /// </summary>
    [TestClass]
    public class UrlPatternTests
    {
        private const string Slow = @"^https?://([a-z0-9-]+\.?)+example\.com/";
        private static readonly string LongUrl = "https://" + new string('a', 30) + ".net/";

        [DataTestMethod]
        [DataRow(@"^https://.*\.example\.com/", "https://shop.example.com/login", true)]
        [DataRow(@"^https://.*\.example\.com/", "https://example.net/", false)]
        [DataRow(Slow, "https://shop.example.com/", true)]
        [DataRow("", "https://example.com/", false)]
        [DataRow(null, "https://example.com/", false)]
        public void NormalPattern_MatchesAsBefore(string pattern, string url, bool expected)
        {
            Assert.AreEqual(expected, FerryService.IsPatternMatch(url, pattern, false));
            Assert.AreEqual(expected, FerryService.IsPatternMatch(url, pattern, true));
        }

        [TestMethod]
        public void InvalidPattern_IsStillReported()
        {
            Exception error = null;
            try { FerryService.IsPatternMatch("https://example.com/", "(", false); }
            catch (ArgumentException ex) { error = ex; }
            Assert.IsNotNull(error);
        }

        [TestMethod]
        [Timeout(20000)]
        public void SlowPattern_IsStopped()
        {
            var watch = Stopwatch.StartNew();
            Assert.IsFalse(FerryService.IsPatternMatch(LongUrl, Slow, false));
            Assert.IsTrue(FerryService.IsPatternMatch(LongUrl, Slow, true));
            Assert.IsTrue(watch.ElapsedMilliseconds < 5000, watch.ElapsedMilliseconds + " ms");
        }

        /// <summary>Über die Suche der Erweiterung: zugeordnet wird weiter über die Adresse, gesperrt wird vorsichtshalber</summary>
        [TestMethod]
        [Timeout(20000)]
        public void SlowPattern_InSearch()
        {
            Assert.IsTrue(Found(conf => conf.RegExUrls = new[] { Slow }));
            Assert.IsFalse(Found(conf => conf.RegExBlockedUrls = new[] { Slow }));
            Assert.IsTrue(Found(conf => conf.RegExBlockedUrls = new[] { @"^https://example\.net/" }));
            Assert.IsFalse(Found(conf => conf.RegExBlockedUrls = new[] { @"^https://a+\.net/" }));
        }

        // Ohne KeePass-Fenster endet die Suche bei einem Treffer mit einer NullReferenceException (Symbol des Eintrags)
        private static bool Found(Action<EntryConfigv2> change)
        {
            var db = new PwDatabase();
            db.New(new IOConnectionInfo { Path = "test.kdbx" }, new CompositeKey());
            var e = new PwEntry(true, true);
            e.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "Shop"));
            e.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "alice"));
            e.Strings.Set(PwDefs.PasswordField, new ProtectedString(true, "pw"));
            e.Strings.Set(PwDefs.UrlField, new ProtectedString(false, LongUrl));
            db.RootGroup.AddEntry(e, true);
            var conf = e.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            change(conf);
            e.SetFerryConfig(conf);
            var service = new FerryService(new BrowserPlaceholderTests.DatabaseHost(db), new string[0], null);
            try
            {
                return service.FindLogins(new[] { LongUrl }, null, null, LoginSearchType.LSTall, false, null, "test.kdbx", null, null).Length > 0;
            }
            catch (NullReferenceException)
            {
                return true;
            }
        }
    }
}
