using System;
using System.Linq;
using System.Windows.Forms;
using Jayrock.JsonRpc;
using KeePass.Forms;
using KeePass.Resources;

namespace KeePassFerry
{
    /// <summary>
    /// Zeile „KeePassFerry“ im Fenster „Update-Überprüfung“ von KeePass. KeePass selbst kennt keine Adresse für Updates des
    /// Plugins (kein UpdateUrl) und öffnet das Fenster deshalb nie wegen KeePassFerry; ist es offen, füllt das Plugin die Zeile:
    /// - Version genügt allen Erweiterungen, die sich seit dem Start von KeePass gemeldet haben: „Auf dem neuesten Stand“
    /// - neueres Plugin nötig oder noch keine Erweiterung verbunden: Verweis auf die Browser-Erweiterung
    /// Unter „Verfügbar“ steht die Version, die „Jetzt aktualisieren“ im Browser installiert, sonst „–“.
    /// </summary>
    internal static class UpdateWindow
    {
        private const string ListName = "m_lvInfo";
        private const int StatusColumn = 1;
        private const int AvailableColumn = 3;

        // Reihenfolge der Symbole in KeePass wie UpdateComponentStatus: 0 = Unbekannt, 1 = Auf dem neuesten Stand
        private const int UpToDateIcon = 1;

        private static readonly object Lock = new object();
        private static string _needed;

        /// <summary>Höchste Plugin-Version, die eine verbundene Erweiterung seit dem Start von KeePass genannt hat, sonst null</summary>
        internal static string Needed
        {
            get { lock (Lock) return _needed; }
        }

        internal static bool Report(string version)
        {
            if (FerryUpdater.ReleaseUrlFor(version) == null) return false;
            lock (Lock) _needed = Higher(_needed, version);
            return true;
        }

        internal static string Higher(string a, string b)
        {
            return a == null || FerryUpdater.IsNewer(b, a) ? b : a;
        }

        internal static bool UpToDate(string needed, string installed)
        {
            return needed != null && !FerryUpdater.IsNewer(needed, installed);
        }

        /// <summary>Text für „Verfügbar“: nie älter als die installierte Version</summary>
        internal static string Available(string needed, string installed)
        {
            return needed == null ? "–" : Higher(installed, needed);
        }

        internal static void Attach(UpdateCheckForm form)
        {
            form.Shown += delegate { Fill(form, Needed, FerryUpdater.InstalledVersion); };
        }

        /// <summary>Füllt nur die eigene Zeile. Ist das Fenster anders aufgebaut als erwartet, bleibt es, wie KeePass es zeigt</summary>
        internal static void Fill(Form form, string needed, string installed)
        {
            try
            {
                var list = form.Controls.Find(ListName, true).FirstOrDefault() as ListView;
                if (list == null || list.Columns.Count <= AvailableColumn) return;
                ListViewItem row = list.Items.Cast<ListViewItem>().FirstOrDefault(i => i.Text == "KeePassFerry");
                if (row == null || row.SubItems.Count <= AvailableColumn) return;

                bool upToDate = UpToDate(needed, installed);
                row.SubItems[StatusColumn].Text = upToDate ? KPRes.UpToDate + "." : FerryText.T("See browser extension.");
                row.SubItems[AvailableColumn].Text = Available(needed, installed);
                if (upToDate && list.SmallImageList != null && list.SmallImageList.Images.Count > UpToDateIcon)
                    row.ImageIndex = UpToDateIcon;
            }
            catch (Exception ex)
            {
                FerryUpdater.Log("update-fenster " + ex.GetType().Name);
            }
        }
    }

    public partial class FerryService
    {
        /// <summary>
        /// Die Erweiterung nennt nach dem Verbinden die Plugin-Version, die sie braucht (nur für die Anzeige in der
        /// Update-Überprüfung von KeePass). false, wenn der Wert keine Version ist
        /// </summary>
        [JsonRpcMethod]
        public bool ReportNeededPluginVersion(string version)
        {
            return UpdateWindow.Report(version);
        }
    }
}
