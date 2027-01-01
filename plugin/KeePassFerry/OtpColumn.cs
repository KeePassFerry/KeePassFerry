using System;
using System.Collections.Generic;
using System.Windows.Forms;
using KeePass.App.Configuration;
using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;

namespace KeePassFerry
{
    /// <summary>
    /// Spalte mit dem aktuellen Einmalcode in der Eintragsliste (Ansicht, Spalten konfigurieren). Doppelklick kopiert den Code.
    /// In den letzten Sekunden steht die Restzeit in Klammern dahinter.
    /// </summary>
    internal sealed class OtpColumn : ColumnProvider, IDisposable
    {
        // KeePass merkt sich die Spalte unter diesem Namen, deshalb in jeder Sprache gleich
        internal const string Name = "KeePassFerry OTP";

        // Restzeit ab so vielen Sekunden anzeigen
        private const int CountdownSeconds = 5;

        private readonly IPluginHost _host;
        private readonly OtpClipboard _clipboard;
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private ListView _list;
        private long _lastStep;
        // beim letzten Auffrischen stand bei mindestens einem Code die Restzeit
        private bool _countdown;

        internal OtpColumn(IPluginHost host, OtpClipboard clipboard)
        {
            _host = host;
            _clipboard = clipboard;
            _timer.Tick += delegate { Refresh(); };
            _timer.Start();
        }

        public override string[] ColumnNames
        {
            get { return new[] { Name }; }
        }

        // KeePass holt hier auch den Text beim Ziehen einer Zelle: ohne Restzeit, die ergänzt Refresh
        public override string GetCellData(string strColumnName, PwEntry pe)
        {
            return strColumnName == Name && pe != null ? Text(Current(pe, DateTime.UtcNow), false) : "";
        }

        public override bool SupportsCellAction(string strColumnName)
        {
            return strColumnName == Name;
        }

        public override void PerformCellAction(string strColumnName, PwEntry pe)
        {
            if (strColumnName != Name || pe == null) return;
            PwDatabase db = _host.MainWindow.DocumentManager.FindContainerOf(pe);
            if (db != null) _clipboard.Copy(pe, db);
        }

        private static TotpResult Current(PwEntry entry, DateTime utcNow)
        {
            return Totp.HasTotp(entry) ? Totp.Compute(entry, null, utcNow) : null;
        }

        /// <summary>Text der Zelle, z. B. "123 456", kurz vor Ablauf mit countdown "123 456 (5)"</summary>
        internal static string Text(TotpResult totp, bool countdown)
        {
            if (totp == null) return "";
            string code = Grouped(totp.code);
            return countdown && IsExpiring(totp) ? code + " (" + totp.remainingSeconds + ")" : code;
        }

        private static bool IsExpiring(TotpResult totp)
        {
            return totp != null && totp.remainingSeconds <= CountdownSeconds;
        }

        /// <summary>
        /// Auffrischen nötig: alle fünf Sekunden (Codes wechseln nur zu Vielfachen davon, üblich 30 oder 60), dazu jede Sekunde,
        /// solange eine Restzeit angezeigt wird, und in den letzten Sekunden eines 30-Sekunden-Codes
        /// </summary>
        internal static bool IsDue(long seconds, long lastStep, bool countdown)
        {
            return seconds / 5 != lastStep || countdown || seconds % 30 >= 30 - CountdownSeconds;
        }

        /// <summary>Sechs Ziffern und mehr in zwei Hälften, z. B. 123 456</summary>
        internal static string Grouped(string code)
        {
            if (code == null || code.Length < 6) return code;
            int half = (code.Length + 1) / 2;
            return code.Substring(0, half) + " " + code.Substring(half);
        }

        // Nur die Zellen dieser Spalte neu schreiben, Auswahl und Bildlauf bleiben
        private void Refresh()
        {
            DateTime now = DateTime.UtcNow;
            long seconds = (long)(now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            if (!IsDue(seconds, _lastStep, _countdown)) return;
            _lastStep = seconds / 5;
            _countdown = false;
            Form main = _host.MainWindow;
            if (main == null || !main.Visible || main.WindowState == FormWindowState.Minimized) return;
            int index = VisibleIndex();
            if (index < 0) return;
            if (_list == null)
            {
                Control[] found = main.Controls.Find("m_lvEntries", true);
                _list = found.Length == 1 ? found[0] as ListView : null;
            }
            if (_list == null) return;
            foreach (ListViewItem item in _list.Items)
            {
                var row = item.Tag as PwListItem;
                if (row == null || row.Entry == null || index >= item.SubItems.Count) continue;
                TotpResult totp = Current(row.Entry, now);
                _countdown |= IsExpiring(totp);
                string text = Text(totp, true);
                if (item.SubItems[index].Text != text) item.SubItems[index].Text = text;
            }
        }

        // Stelle der Spalte in der Liste; -1, wenn sie nicht angezeigt wird oder Sternchen zeigen soll
        private static int VisibleIndex()
        {
            List<AceColumn> columns = KeePass.Program.Config.MainWindow.EntryListColumns;
            for (int i = 0; i < columns.Count; i++)
                if (columns[i].Type == AceColumnType.PluginExt && columns[i].CustomName == Name)
                    return columns[i].HideWithAsterisks ? -1 : i;
            return -1;
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
        }
    }
}
