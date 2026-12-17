using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace KeePassFerry
{
    /// <summary>
    /// Erweiterung "KeePassFerry Prerelease": eigene, versteckte Einträge in Edge Add-ons und Chrome Web Store für
    /// Vorabversionen. Mit "Auch Vorabversionen anbieten" öffnet KeePassFerry deren Store-Seite in jedem installierten
    /// Browser, in dem sie noch fehlt.
    /// </summary>
    internal static class PrereleaseExtension
    {
        // Erweiterungs-IDs der Store-Einträge (leer, solange es den Eintrag noch nicht gibt)
        internal const string EdgeId = "angolndegdelnjcpligocioppklcocni";
        internal const string ChromeId = "lmkmlkpfplbclknbeicmhdfgklkhlbnf";

        private sealed class Browser
        {
            internal string Exe;
            internal string UserData;
            internal string Id;
            internal string StoreUrl;
        }

        private static Browser[] Browsers
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return new[]
                {
                    new Browser
                    {
                        Exe = "msedge.exe", UserData = Path.Combine(local, @"Microsoft\Edge\User Data"), Id = EdgeId,
                        StoreUrl = "https://microsoftedge.microsoft.com/addons/detail/" + EdgeId
                    },
                    new Browser
                    {
                        Exe = "chrome.exe", UserData = Path.Combine(local, @"Google\Chrome\User Data"), Id = ChromeId,
                        StoreUrl = "https://chromewebstore.google.com/detail/" + ChromeId
                    }
                };
            }
        }

        /// <summary>Herkunft ("chrome-extension://ID/") der Store-Einträge, die es schon gibt</summary>
        internal static string[] Origins
        {
            get
            {
                var list = new System.Collections.Generic.List<string>();
                foreach (Browser b in Browsers)
                    if (b.Id != "") list.Add("chrome-extension://" + b.Id + "/");
                return list.ToArray();
            }
        }

        /// <summary>Öffnet die Store-Seite in jedem installierten Browser ohne die Erweiterung; Anzahl der geöffneten Seiten</summary>
        internal static int OpenMissingStorePages()
        {
            int opened = 0;
            foreach (Browser b in Browsers)
            {
                if (b.Id == "") continue;
                string exe = BrowserExe(b.Exe);
                if (exe == null || InstalledIn(b.UserData, b.Id)) continue;
                try
                {
                    Process.Start(new ProcessStartInfo(exe, "\"" + b.StoreUrl + "\"") { UseShellExecute = false });
                    opened++;
                }
                catch (Exception ex)
                {
                    FerryUpdater.Log("Store-Seite " + b.Exe + " fehler " + ex.Message);
                }
            }
            return opened;
        }

        // In irgendeinem Profil installiert: Ordner "<Profil>\Extensions\<ID>"
        internal static bool InstalledIn(string userData, string id)
        {
            try
            {
                if (!Directory.Exists(userData)) return false;
                foreach (string profile in Directory.GetDirectories(userData))
                    if (Directory.Exists(Path.Combine(Path.Combine(profile, "Extensions"), id))) return true;
            }
            catch (Exception)
            {
            }
            return false;
        }

        // Pfad laut "App Paths" (wie das Setup), sonst null
        private static string BrowserExe(string exe)
        {
            foreach (RegistryKey root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using (RegistryKey key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                    {
                        string path = key == null ? null : key.GetValue(null) as string;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path.Trim('"'))) return path.Trim('"');
                    }
                }
                catch (Exception)
                {
                }
            }
            return null;
        }
    }
}
