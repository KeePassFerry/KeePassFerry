using System;
using System.Diagnostics;
using System.IO;
using KeePass.Util;
using Microsoft.Win32;

namespace KeePassFerry
{
    /// <summary>
    /// Erweiterung "KeePassFerry Prerelease": eigene, versteckte Einträge in Edge Add-ons und Chrome Web Store für
    /// Vorabversionen. Die KeePass-Optionen (Reiter "Updates") verlinken sie.
    /// </summary>
    internal static class PrereleaseExtension
    {
        // Erweiterungs-IDs der Store-Einträge
        internal const string EdgeId = "angolndegdelnjcpligocioppklcocni";
        internal const string ChromeId = "lmkmlkpfplbclknbeicmhdfgklkhlbnf";

        /// <summary>Herkunft ("chrome-extension://ID/") der Store-Einträge</summary>
        internal static string[] Origins
        {
            get { return new[] { "chrome-extension://" + EdgeId + "/", "chrome-extension://" + ChromeId + "/" }; }
        }

        internal static void OpenEdgeStore()
        {
            Open("msedge.exe", "https://microsoftedge.microsoft.com/addons/detail/" + EdgeId);
        }

        internal static void OpenChromeStore()
        {
            Open("chrome.exe", "https://chromewebstore.google.com/detail/" + ChromeId);
        }

        // Store-Seite im passenden Browser, sonst im Standardbrowser
        private static void Open(string browser, string url)
        {
            string exe = BrowserExe(browser);
            if (exe != null)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(exe, "\"" + url + "\"") { UseShellExecute = false });
                    return;
                }
                catch (Exception ex)
                {
                    FerryUpdater.Log("Store-Seite " + browser + " fehler " + ex.Message);
                }
            }
            WinUtil.OpenUrl(url, null);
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
