using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Persistent;
using KeePassLib;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>Server, Port und Domain einer Adresse, wie der Browser sie liest</summary>
    [TestClass]
    public class UrlAddressTests
    {
        [DataTestMethod]
        [DataRow("https://boese.example/", "boese.example", "")]
        [DataRow("https://name@boese.example/", "boese.example", "")]
        [DataRow("https://bank.example:x@boese.example/", "boese.example", "")]
        [DataRow("https://bank.example:x@boese.example:8443/", "boese.example", "8443")]
        [DataRow("https://bank.example:x@boese.example", "boese.example", "")]
        [DataRow("https://a@b@boese.example/", "boese.example", "")]
        [DataRow("http://admin:pw@192.168.1.1/", "192.168.1.1", "")]
        [DataRow("http://admin:pw@[fe80::1]:8080/", "[fe80::1]", "8080")]
        // "@" erst in Pfad, Abfrage oder Anker
        [DataRow("https://boese.example/a@bank.example", "boese.example", "")]
        [DataRow("https://boese.example/?mail=a@bank.example", "boese.example", "")]
        [DataRow("https://boese.example:8443/a:b@bank.example/", "boese.example", "8443")]
        public void HostAndPort(string url, string host, string port)
        {
            URLSummary summary = URLSummary.FromURL(url);
            Assert.AreEqual(host, summary.HostnameOnly);
            Assert.AreEqual(port, summary.Port);
            Assert.AreEqual(port == "" ? host : host + ":" + port, summary.HostnameAndPort);
        }

        /// <summary>Gespeicherte Adressen mit "@", das nicht zum Server gehört, werden keiner anderen Website zugeordnet</summary>
        [DataTestMethod]
        [DataRow("https://bank.example?mail=a@boese.example")]
        [DataRow("https://bank.example#a@boese.example")]
        [DataRow("mailto:alice@boese.example")]
        public void AtSignElsewhere_DoesNotMatchOtherSite(string entryUrl)
        {
            Assert.AreEqual(MatchAccuracy.None, Match(entryUrl, "https://boese.example/", MatchAccuracyMethod.Domain));
        }

        [DataTestMethod]
        [DataRow("https://www.bank.example/login", "https://bank.example:x@boese.example/")]
        [DataRow("https://bank.example/", "https://bank.example:x@boese.example/")]
        [DataRow("https://bank.example/", "https://bank.example:x@boese.example:8443/")]
        [DataRow("https://bank.example/", "https://bank.example@boese.example/")]
        public void EntryOfOtherSite_DoesNotMatch(string entryUrl, string page)
        {
            foreach (MatchAccuracyMethod method in new[] { MatchAccuracyMethod.Domain, MatchAccuracyMethod.Hostname, MatchAccuracyMethod.Exact })
                Assert.AreEqual(MatchAccuracy.None, Match(entryUrl, page, method), method.ToString());
        }

        [TestMethod]
        public void SiteItself_StillMatches()
        {
            Assert.AreEqual(MatchAccuracy.HostnameAndPort, Match("https://boese.example/login", "https://bank.example:x@boese.example/", MatchAccuracyMethod.Domain));
            Assert.AreEqual(MatchAccuracy.HostnameAndPort, Match("http://admin:pw@192.168.1.1/", "http://192.168.1.1/status", MatchAccuracyMethod.Hostname));
            Assert.AreEqual(MatchAccuracy.Best, Match("http://admin:pw@192.168.1.1/", "http://admin:pw@192.168.1.1/", MatchAccuracyMethod.Exact));
        }

        /// <summary>Eintrag mit Anmeldedaten in der gespeicherten Adresse: verglichen wird ohne sie, der Rest muss stimmen</summary>
        [DataTestMethod]
        [DataRow("http://admin:pw@192.168.1.1/", "http://192.168.1.1/", true)]
        [DataRow("http://admin:pw@192.168.1.1/", "http://admin:pw@192.168.1.1/", true)]
        [DataRow("http://192.168.1.1/", "http://admin:pw@192.168.1.1/", true)]
        [DataRow("http://admin:pw@192.168.1.1/", "http://192.168.1.2/", false)]
        [DataRow("http://admin:pw@192.168.1.1/", "http://192.168.1.1:8080/", false)]
        [DataRow("http://admin:pw@192.168.1.1/", "http://192.168.1.1/login", false)]
        [DataRow("http://admin:pw@192.168.1.1/", "https://192.168.1.1/", false)]
        [DataRow("https://bank.example:x@boese.example/", "https://bank.example/", false)]
        public void StoredUserInfo_Exact(string entryUrl, string page, bool found)
        {
            Assert.AreEqual(found ? MatchAccuracy.Best : MatchAccuracy.None, Match(entryUrl, page, MatchAccuracyMethod.Exact));
        }

        /// <summary>Adressmuster eines Eintrags sehen die Adresse ohne den Teil vor dem Server</summary>
        [DataTestMethod]
        [DataRow(@"^https://bank\.example", "https://bank.example:x@boese.example/", false)]
        [DataRow(@"bank\.example", "https://bank.example@boese.example/", false)]
        [DataRow(@"^https://boese\.example/", "https://bank.example:x@boese.example/", true)]
        [DataRow(@"a@bank\.example$", "https://boese.example/a@bank.example", true)]
        public void Pattern(string pattern, string page, bool expected)
        {
            Assert.AreEqual(expected, FerryService.IsPatternMatch(page, pattern, false));
        }

        private static int Match(string entryUrl, string page, MatchAccuracyMethod method)
        {
            var entry = new PwEntry(true, true);
            entry.Strings.Set(PwDefs.UrlField, new ProtectedString(false, entryUrl));
            return FerryService.BestMatchAccuracyForAnyURL(entry, new EntryConfigv2(), page, URLSummary.FromURL(page), method);
        }
    }
}
