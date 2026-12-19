using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Gesperrte Adressen eines Eintrags: gelten für genau diesen Server, für die Adresse selbst und alles darunter
    /// </summary>
    [TestClass]
    public class BlockedUrlTests
    {
        [DataTestMethod]
        [DataRow("https://example.com/", "https://example.com/")]
        [DataRow("https://example.com/", "https://example.com/login")]
        [DataRow("https://example.com", "https://example.com/login?a=b#c")]
        [DataRow("https://example.com/forum", "https://example.com/forum")]
        [DataRow("https://example.com/forum", "https://example.com/forum/login")]
        [DataRow("https://example.com/forum", "https://example.com/forum?id=1")]
        [DataRow("https://example.com/forum/", "https://example.com/forum")]
        [DataRow("https://example.com/forum/", "https://example.com/forum/login")]
        [DataRow("https://example.com/", "http://example.com/login")]
        [DataRow("example.com", "https://example.com/login")]
        [DataRow("EXAMPLE.com/forum", "https://example.com/forum/login")]
        [DataRow("https://example.com:443/", "https://example.com/login")]
        [DataRow("example.com:8443", "https://example.com:8443/login")]
        [DataRow("https://example.com/?page=2", "https://example.com/?page=2&x=1")]
        [DataRow("https://example.com/#/admin", "https://example.com/#/admin/users")]
        [DataRow("https://xn--mller-kva.de/", "https://müller.de/login")]
        public void Gesperrt(string rule, string url)
        {
            Assert.IsTrue(FerryService.IsUrlBlockedBy(rule, url));
        }

        [DataTestMethod]
        [DataRow("https://example.com/forum", "https://example.com/")]
        [DataRow("https://example.com/forum", "https://example.com/forum2")]
        [DataRow("https://example.com/", "https://shop.example.com/")]
        [DataRow("https://example.com/", "https://example.com.boese.de/")]
        [DataRow("https://example.com/", "https://boese.de/https://example.com/")]
        [DataRow("https://example.com/", "https://example.com:8443/")]
        [DataRow("https://example.com/?page=2", "https://example.com/?page=21")]
        [DataRow("", "https://example.com/")]
        [DataRow(null, "https://example.com/")]
        [DataRow("https://", "https://example.com/")]
        public void NichtGesperrt(string rule, string url)
        {
            Assert.IsFalse(FerryService.IsUrlBlockedBy(rule, url));
        }
    }
}
