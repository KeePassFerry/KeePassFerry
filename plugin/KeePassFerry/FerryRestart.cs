using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Jayrock.JsonRpc;
using KeePass.Forms;
using KeePass.UI;

namespace KeePassFerry
{
    /// <summary>
    /// Das Plugin wurde in einem anderen Windows-Konto aktualisiert: Auf der Platte liegt schon die neue Version, dieses
    /// KeePass arbeitet bis zum Neustart mit der alten (das Setup benennt Dateien in Gebrauch um). Erkennt das und startet
    /// KeePass auf Wunsch des Nutzers neu (Knopf "KeePass neu starten" in der Erweiterung).
    /// </summary>
    internal static class FerryRestart
    {
        /// <summary>Neuere Version auf der Platte, sonst ""</summary>
        internal static string PendingVersion()
        {
            try
            {
                return Pending(FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).ProductVersion,
                    FerryUpdater.InstalledVersion);
            }
            catch (Exception)
            {
                // Datei gerade nicht lesbar, z. B. während das Setup sie ersetzt
                return "";
            }
        }

        internal static string Pending(string onDisk, string running)
        {
            return FerryUpdater.IsNewer(onDisk, running) ? onDisk : "";
        }

        /// <summary>
        /// "started", "uptodate" (nichts zu tun), "busy" (in KeePass ist ein Fenster mit möglichen Eingaben offen) oder "failed".
        /// Antwortet sofort; beendet und gestartet wird danach auf dem UI-Thread.
        /// </summary>
        internal static string Request(MainForm main)
        {
            string result = Check(main);
            FerryUpdater.Log("neustart " + result);
            if (result == "started") main.BeginInvoke(new MethodInvoker(delegate { Restart(main); }));
            return result;
        }

        private static string Check(MainForm main)
        {
            if (PendingVersion() == "") return "uptodate";
            if (RestartField == null) return "failed";
            bool busy = false;
            main.Invoke(new MethodInvoker(delegate
            {
                busy = GlobalWindowManager.WindowCount > 0 && !GlobalWindowManager.CanCloseAllWindows;
            }));
            return busy ? "busy" : "started";
        }

        // Merker, mit dem KeePass sich nach dem Beenden selbst neu startet (Sprachwechsel: OnMenuChangeLanguage, OnFormClosed)
        private static readonly FieldInfo RestartField =
            typeof(MainForm).GetField("m_bRestart", BindingFlags.Instance | BindingFlags.NonPublic);

        // Datei → Beenden als KeePass-eigene Nachricht (Program.AppMessage.Exit), auch wenn "Schließen" nur minimiert.
        // KeePass fragt bei ungespeicherten Änderungen; bricht der Nutzer ab, bleibt es offen und der Merker geht zurück
        private static void Restart(MainForm main)
        {
            try
            {
                if (main.Visible) FerryForeground.Bring(main);
                RestartField.SetValue(main, true);
                SendMessage(main.Handle, KeePass.Program.ApplicationMessage, (IntPtr)(int)KeePass.Program.AppMessage.Exit, IntPtr.Zero);
                if (main.IsDisposed || main.Disposing) return;
                RestartField.SetValue(main, false);
                FerryUpdater.Log("neustart abgebrochen");
            }
            catch (Exception ex)
            {
                FerryUpdater.Log("neustart fehler " + ex.GetType().Name + " " + ex.Message);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }

    public partial class FerryService
    {
        /// <summary>Plugin-Version, die nach einem Neustart von KeePass läuft (schon installiert), sonst ""</summary>
        [JsonRpcMethod]
        public string GetRestartPendingVersion()
        {
            return FerryRestart.PendingVersion();
        }

        /// <summary>KeePass neu starten, damit es das schon installierte neue Plugin lädt. Ergebnis wie FerryRestart.Request</summary>
        [JsonRpcMethod]
        public string RestartKeePass()
        {
            return FerryRestart.Request(_host.MainWindow);
        }
    }
}
