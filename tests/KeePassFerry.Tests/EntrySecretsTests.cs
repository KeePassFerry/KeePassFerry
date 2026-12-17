using KeePassLib;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Zwei-Faktor-Schlüssel und Passkey im Bearbeiten-Fenster entfernen: welche Felder dazugehören und wann die Datenbank
    /// den alten Stand behält
    /// </summary>
    [TestClass]
    public class EntrySecretsTests
    {
        [TestMethod]
        public void OtpFields_AreRecognised()
        {
            Assert.IsTrue(FerryService.IsOtpStringName("otp"));
            Assert.IsTrue(FerryService.IsOtpStringName("TimeOtp-Secret-Base32"));
            Assert.IsTrue(FerryService.IsOtpStringName("HmacOtp-Counter"));
            Assert.IsFalse(FerryService.IsOtpStringName("Otp-Hinweis"));
            Assert.IsFalse(FerryService.IsOtpStringName("KPEX_PASSKEY_USERNAME"));
        }

        [TestMethod]
        public void History_IsKeptOnlyWithoutZeroLimits()
        {
            var db = new PwDatabase();
            db.HistoryMaxItems = 10;
            db.HistoryMaxSize = 6 * 1024 * 1024;
            Assert.IsTrue(FerryService.KeepsHistory(db));
            db.HistoryMaxItems = -1;
            db.HistoryMaxSize = -1;
            Assert.IsTrue(FerryService.KeepsHistory(db), "unbegrenzt");
            db.HistoryMaxItems = 0;
            Assert.IsFalse(FerryService.KeepsHistory(db));
            db.HistoryMaxItems = 10;
            db.HistoryMaxSize = 0;
            Assert.IsFalse(FerryService.KeepsHistory(db));
        }
    }
}
