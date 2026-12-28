using System;
using System.Windows.Forms;
using KeePass.Plugins;
using KeePass.Util;
using KeePassLib;

namespace KeePassFerry
{
    /// <summary>
    /// Kopiert den Einmalcode eines Eintrags wie KeePass ein Passwort (Zwischenablage wird nach der eingestellten Zeit
    /// geleert). Läuft der Code gleich ab, kommt einmalig der nächste in die Zwischenablage, falls der alte noch darin steht.
    /// </summary>
    internal sealed class OtpClipboard : IDisposable
    {
        private const int ShortSeconds = 10;

        private readonly IPluginHost _host;
        private readonly Timer _timer = new Timer();
        private PwEntry _entry;
        private PwDatabase _db;
        private string _code;

        internal OtpClipboard(IPluginHost host)
        {
            _host = host;
            _timer.Tick += delegate { Renew(); };
        }

        internal void Copy(PwEntry entry, PwDatabase db)
        {
            Forget();
            TotpResult totp = Totp.Compute(entry, db, DateTime.UtcNow);
            if (totp == null) return;
            if (!ClipboardUtil.CopyAndMinimize(totp.code, true, _host.MainWindow, entry, db)) return;
            _host.MainWindow.StartClipboardCountdown();
            if (totp.remainingSeconds > ShortSeconds) return;
            _entry = entry;
            _db = db;
            _code = totp.code;
            _timer.Interval = totp.remainingSeconds * 1000 + 300;
            _timer.Start();
        }

        private void Renew()
        {
            PwEntry entry = _entry;
            PwDatabase db = _db;
            string old = _code;
            Forget();
            if (!db.IsOpen || ClipboardUtil.GetText() != old) return;
            TotpResult totp = Totp.Compute(entry, db, DateTime.UtcNow);
            if (totp != null) ClipboardUtil.Copy(totp.code, false, false, null, null, _host.MainWindow.Handle);
        }

        private void Forget()
        {
            _timer.Stop();
            _entry = null;
            _db = null;
            _code = null;
        }

        public void Dispose()
        {
            Forget();
            _timer.Dispose();
        }
    }
}
