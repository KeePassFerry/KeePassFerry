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
    /// </summary>
    internal sealed class OtpColumn : ColumnProvider, IDisposable
    {
        // KeePass merkt sich die Spalte unter diesem Namen, deshalb in jeder Sprache gleich
        internal const string Name = "KeePassFerry OTP";

        private readonly IPluginHost _host;
        private readonly OtpClipboard _clipboard;
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private ListView _list;
        private long _lastStep;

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

        public override string GetCellData(string strColumnName, PwEntry pe)
        {
            return strColumnName == Name && pe != null ? Text(pe) : "";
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

        private static string Text(PwEntry entry)
        {
            if (!Totp.HasTotp(entry)) return "";
            TotpResult totp = Totp.Compute(entry, null, DateTime.UtcNow);
            return totp == null ? "" : Grouped(totp.code);
        }

        /// <summary>Sechs Ziffern und mehr in zwei Hälften, z. B. 123 456</summary>
        internal static string Grouped(string code)
        {
            if (code == null || code.Length < 6) return code;
            int half = (code.Length + 1) / 2;
            return code.Substring(0, half) + " " + code.Substring(half);
        }

        // Codes wechseln nur zu Vielfachen von fünf Sekunden (üblich 30 oder 60): dann nur die Zellen dieser Spalte
        // neu schreiben, Auswahl und Bildlauf bleiben
        private void Refresh()
        {
            long step = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds / 5;
            if (step == _lastStep) return;
            _lastStep = step;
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
                string text = Text(row.Entry);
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
