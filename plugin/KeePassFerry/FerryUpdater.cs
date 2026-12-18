using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;
using KeePass.Util;

namespace KeePassFerry
{
    /// <summary>
    /// Aktualisiert das Plugin mit einem Klick: neueste Version aus version.txt prüfen, KeePassFerry-Setup.exe
    /// aus dem neuesten GitHub-Release laden und nur starten, wenn
    /// - SHA256SUMS.txt mit dem Release-Schlüssel (FerryReleaseKey, privater Teil nur offline beim Herausgeber) signiert ist,
    /// - die Liste eine neuere Version als die installierte nennt (kein Zurückspielen alter Setups) und
    /// - das geladene Setup die dort genannte Prüfsumme hat.
    /// Downloads folgen Umleitungen nur über HTTPS zu github.com bzw. *.githubusercontent.com.
    /// Das Setup läuft sichtbar mit seinem Assistenten: Es fragt, ob es KeePass schließen soll, ersetzt das Plugin und
    /// startet KeePass am Ende auf Wunsch wieder (eigener [Run]-Eintrag, nicht Restart Manager).
    /// </summary>
    internal static class FerryUpdater
    {
        internal const string StableVersionUrl = "https://raw.githubusercontent.com/KeePassFerry/KeePassFerry/main/version.txt";
        // Vorabversionen: neueste Vorab- oder normale Version (signing/sign-version.ps1 hält sie mindestens auf version.txt)
        internal const string PrereleaseVersionUrl = "https://raw.githubusercontent.com/KeePassFerry/KeePassFerry/main/version-prerelease.txt";
        private const string LatestReleaseUrl = "https://github.com/KeePassFerry/KeePassFerry/releases/latest/download/";
        private const string TaggedReleaseUrl = "https://github.com/KeePassFerry/KeePassFerry/releases/download/v";

        // KeePass-Optionen: "Auch Vorabversionen anbieten" (wie KeePassXC: "Include beta releases when checking for updates")
        internal const string PrereleaseConfigKey = "KeePassFerry.Prerelease";

        internal static bool Prerelease
        {
            get
            {
                try
                {
                    return KeePass.Program.Config.CustomConfig.GetBool(PrereleaseConfigKey, false);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        internal static string VersionUrl
        {
            get { return Prerelease ? PrereleaseVersionUrl : StableVersionUrl; }
        }
        internal const string ReleasesPage = "https://github.com/KeePassFerry/KeePassFerry/releases/latest";
        private const string SetupName = "KeePassFerry-Setup.exe";
        private const string SumsName = "SHA256SUMS.txt";
        private const string SignatureName = "SHA256SUMS.txt.sig";
        private const string VersionedSetupPrefix = "KeePassFerry-Setup-";
        private const int MaxRedirects = 5;

        // Bleibt bis zum Ende von KeePass offen: solange kann niemand das geprüfte Setup ändern, ersetzen oder löschen
        private static FileStream _lockedSetup;

        internal static string InstalledVersion
        {
            get
            {
                var a = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                    Assembly.GetExecutingAssembly(), typeof(AssemblyInformationalVersionAttribute));
                return a != null ? a.InformationalVersion : "0.0.0";
            }
        }

        /// <summary>
        /// Neueste veröffentlichte Version (Zeile "KeePassFerry:1.2.3" in version.txt) oder null; mit Vorabversionen die
        /// höhere aus version-prerelease.txt und version.txt
        /// </summary>
        internal static string LatestVersion()
        {
            string stable = VersionIn(Download(StableVersionUrl));
            if (!Prerelease) return stable;
            string pre = VersionIn(Download(PrereleaseVersionUrl));
            if (pre == null) return stable;
            return stable != null && IsNewer(stable, pre) ? stable : pre;
        }

        internal static string VersionIn(byte[] data)
        {
            if (data == null) return null;
            foreach (string line in System.Text.Encoding.UTF8.GetString(data).Split('\n'))
            {
                string l = line.Trim();
                if (l.StartsWith("KeePassFerry:", StringComparison.Ordinal)) return l.Substring("KeePassFerry:".Length).Trim();
            }
            return null;
        }

        internal static bool IsNewer(string latest, string installed)
        {
            Version a, b;
            return Version.TryParse(latest, out a) && Version.TryParse(installed, out b) && a > b;
        }

        /// <summary>
        /// Lädt, prüft und startet das Setup. Ergebnis: "started", "uptodate", "download_failed",
        /// "signature_invalid", "checksum_mismatch", "cancelled" (UAC abgelehnt) oder "start_failed".
        /// </summary>
        internal static string Run(bool onlyIfNewer)
        {
            string result = RunSteps(onlyIfNewer);
            Log("ergebnis " + result);
            return result;
        }

        // Nach dem Neustart durch das Setup meldet das Plugin einmalig, ob das Update geklappt hat (KeePassFerryExt)
        internal const string UpdatedFromConfigKey = "KeePassFerry.UpdatedFrom";

        private static void RememberUpdateStart()
        {
            try
            {
                KeePass.Program.Config.CustomConfig.SetString(UpdatedFromConfigKey, InstalledVersion);
                KeePass.Program.MainForm.SaveConfig();
            }
            catch (Exception ex)
            {
                Log("merken fehler " + ex.Message);
            }
        }

        private static void ForgetUpdateStart()
        {
            try
            {
                KeePass.Program.Config.CustomConfig.SetString(UpdatedFromConfigKey, null);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Gleicher Ablauf wie beim Start des Setups von Hand, nur mit dem Ordner dieses KeePass vorausgewählt
        /// </summary>
        internal static string SetupArguments(string keepassDir)
        {
            return "/DIR=\"" + keepassDir + "\"";
        }

        private static Process _setup;

        private static bool SetupOpen
        {
            get
            {
                try
                {
                    return _setup != null && !_setup.HasExited;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        // Setup abgebrochen, KeePass läuft weiter: beim nächsten Start kein Hinweis auf ein unvollständiges Update
        private static void WatchSetup(Process setup)
        {
            _setup = setup;
            if (setup == null) return;
            try
            {
                setup.Exited += delegate
                {
                    try
                    {
                        int code = setup.ExitCode;
                        Log("setup beendet code=" + code);
                        if (code == 0) return;
                        KeePass.Program.MainForm.BeginInvoke(new MethodInvoker(delegate
                        {
                            ForgetUpdateStart();
                            KeePass.Program.MainForm.SaveConfig();
                        }));
                    }
                    catch (Exception ex)
                    {
                        Log("setup ende fehler " + ex.Message);
                    }
                };
                setup.EnableRaisingEvents = true;
            }
            catch (Exception ex)
            {
                Log("setup beobachten fehler " + ex.Message);
            }
        }

        private static string RunSteps(bool onlyIfNewer)
        {
            if (SetupOpen)
            {
                Log("setup ist schon offen");
                return "started";
            }
            Log("start installiert=" + InstalledVersion + (Prerelease ? " vorabversionen" : ""));
            string releaseUrl = LatestReleaseUrl;
            if (onlyIfNewer || Prerelease)
            {
                string latest = LatestVersion();
                Log("neueste=" + (latest ?? "nicht abrufbar"));
                if (latest == null) return "download_failed";
                if (!IsNewer(latest, InstalledVersion)) return "uptodate";
                // Vorab-Releases zählen bei GitHub nie als "latest": Release über die Version ansprechen
                Version parsed;
                if (Prerelease)
                {
                    if (!Version.TryParse(latest, out parsed)) return "download_failed";
                    releaseUrl = TaggedReleaseUrl + parsed + "/";
                }
            }

            byte[] sums = Download(releaseUrl + SumsName);
            byte[] signature = Download(releaseUrl + SignatureName);
            Log("pruefsummen=" + (sums == null ? "fehlt" : sums.Length.ToString()) + " signatur=" + (signature == null ? "fehlt" : signature.Length.ToString()));
            if (sums == null || signature == null) return "download_failed";
            if (!SignatureValid(sums, signature)) return "signature_invalid";

            // Signierte Liste: "<sha256>  KeePassFerry-Setup.exe" und die Versionszeile "<sha256>  KeePassFerry-Setup-1.2.3.exe"
            // (gleiche Prüfsumme; seit 1.0.48 ohne eigene Datei im Release, belegt nur die Version)
            string expected = null, versionedHash = null, offered = null;
            foreach (string line in System.Text.Encoding.ASCII.GetString(sums).Split('\n'))
            {
                string[] parts = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2) continue;
                string name = parts[1];
                if (name == SetupName) expected = parts[0].ToLowerInvariant();
                else if (name.StartsWith(VersionedSetupPrefix, StringComparison.Ordinal) && name.EndsWith(".exe", StringComparison.Ordinal))
                {
                    offered = name.Substring(VersionedSetupPrefix.Length, name.Length - VersionedSetupPrefix.Length - 4);
                    versionedHash = parts[0].ToLowerInvariant();
                }
            }
            if (expected == null || expected != versionedHash) return "signature_invalid";
            if (!IsNewer(offered, InstalledVersion)) return "uptodate";

            byte[] setup = Download(releaseUrl + SetupName);
            Log("setup=" + (setup == null ? "fehlt" : setup.Length.ToString()) + " angeboten=" + offered);
            if (setup == null || setup.Length == 0) return "download_failed";
            string actual;
            using (var sha = SHA256.Create())
                actual = BitConverter.ToString(sha.ComputeHash(setup)).Replace("-", "").ToLowerInvariant();
            if (expected != actual) return "checksum_mismatch";

            string path = Path.Combine(Path.GetTempPath(), "KeePassFerry-Setup-" + Guid.NewGuid().ToString("N") + ".exe");
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                file.Write(setup, 0, setup.Length);
            // Nur noch lesend geöffnet halten (andere dürfen lesen und ausführen, aber nicht schreiben oder löschen)
            // und die Datei auf der Platte erneut prüfen, denn gestartet wird diese, nicht der Speicherinhalt
            var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            string onDisk;
            using (var sha = SHA256.Create())
                onDisk = BitConverter.ToString(sha.ComputeHash(locked)).Replace("-", "").ToLowerInvariant();
            if (onDisk != expected)
            {
                locked.Dispose();
                Log("setup auf der platte verändert");
                return "checksum_mismatch";
            }
            if (_lockedSetup != null) _lockedSetup.Dispose();
            _lockedSetup = locked;

            string keepassDir = Path.GetDirectoryName(WinUtil.GetExecutable());
            var start = new ProcessStartInfo(path, SetupArguments(keepassDir)) { UseShellExecute = true };
            // Aus dem Browser gestartet ist KeePass nicht im Vordergrund: die Windows-Abfrage (UAC) erschiene dann nur
            // blinkend in der Taskleiste. Deshalb KeePass nach vorne holen und die Abfrage an sein Fenster hängen.
            IntPtr owner = BringMainWindowForward();
            if (owner != IntPtr.Zero)
            {
                start.ErrorDialog = true;
                start.ErrorDialogParentHandle = owner;
            }
            Log("setup starten fenster=" + (owner != IntPtr.Zero));
            RememberUpdateStart();
            try
            {
                WatchSetup(Process.Start(start));
                return "started";
            }
            catch (Win32Exception ex)
            {
                // 1223: Benutzer hat die Windows-Abfrage (UAC) abgelehnt
                Log("start fehler " + ex.NativeErrorCode + " " + ex.Message);
                ForgetUpdateStart();
                return ex.NativeErrorCode == 1223 ? "cancelled" : "start_failed";
            }
            catch (Exception ex)
            {
                Log("start fehler " + ex.GetType().Name + " " + ex.Message);
                ForgetUpdateStart();
                return "start_failed";
            }
        }

        /// <summary>
        /// "Jetzt aktualisieren" aus dem Browser: läuft in KeePass (UI-Thread), nicht auf dem Kanal zum Browser –
        /// sonst blockiert ein langer Download oder die Windows-Abfrage alle weiteren Anfragen der Erweiterung.
        /// Ergebnis meldet KeePass selbst (wie „Jetzt suchen“ in den Optionen).
        /// </summary>
        internal static void RunFromBrowser()
        {
            ReportResult(Run(true));
        }

        /// <summary>Meldung zum Ergebnis von Run (nur bei Fehlern; "started"/"uptodate"/"cancelled" ohne Meldung)</summary>
        internal static void ReportResult(string result)
        {
            if (result == "signature_invalid" || result == "checksum_mismatch")
            {
                MessageBox.Show(FerryText.T("Das Update wurde nicht installiert: Die Dateien im Release sind nicht korrekt signiert (" + result + ").\r\n\r\nBitte lade das Setup jetzt nicht herunter und melde das Problem auf GitHub.",
                    "The update was not installed: the release files are not correctly signed (" + result + ").\r\n\r\nPlease do not download the setup for now and report the problem on GitHub."), "KeePassFerry",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else if (result != "started" && result != "cancelled" && result != "uptodate")
            {
                MessageBox.Show(FerryText.T("Das Update konnte nicht gestartet werden (" + result + "). Lade das Setup bitte von GitHub herunter.",
                    "The update could not be started (" + result + "). Please download the setup from GitHub."), "KeePassFerry",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Update-Schritte ins Diagnoseprotokoll der Erweiterung – nur wenn es existiert (Diagnose wurde eingeschaltet)
        private static readonly object LogLock = new object();
        internal static void Log(string message)
        {
            try
            {
                string path = FerryService.DefaultDiagnosticLogPath();
                if (!File.Exists(path)) return;
                lock (LogLock)
                    File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " plugin update " + message + "\r\n",
                        new System.Text.UTF8Encoding(false));
            }
            catch (Exception)
            {
                // Protokoll ist nur Hilfe
            }
        }

        // Hauptfenster von KeePass in den Vordergrund (auf dem UI-Thread); liefert sein Handle oder IntPtr.Zero
        private static IntPtr BringMainWindowForward()
        {
            var main = KeePass.Program.MainForm;
            if (main == null || main.IsDisposed || !main.IsHandleCreated) return IntPtr.Zero;
            IntPtr handle = IntPtr.Zero;
            try
            {
                main.Invoke(new System.Windows.Forms.MethodInvoker(delegate
                {
                    if (main.Visible) FerryForeground.Bring(main);
                    handle = main.Handle;
                }));
            }
            catch (Exception)
            {
                return IntPtr.Zero;
            }
            return handle;
        }

        // RSA (PKCS#1 v1.5, SHA-256) gegen den eingebauten öffentlichen Release-Schlüssel
        internal static bool SignatureValid(byte[] data, byte[] signature)
        {
            try
            {
                using (var rsa = new RSACng())
                {
                    rsa.FromXmlString(FerryReleaseKey.PublicKeyXml);
                    return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool AllowedHost(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttps) return false;
            string host = uri.Host.ToLowerInvariant();
            return host == "github.com" || host.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
        }

        // Inhalt einer HTTPS-Adresse; Umleitungen werden einzeln geprüft. null bei Fehlern oder fremdem Ziel
        private static byte[] Download(string url)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var uri = new Uri(url);
                for (int hop = 0; hop <= MaxRedirects; hop++)
                {
                    if (!AllowedHost(uri)) return null;
                    var request = (HttpWebRequest)WebRequest.Create(uri);
                    request.AllowAutoRedirect = false;
                    // Klare Grenzen statt der .NET-Vorgaben (100 s bzw. 300 s je Lesevorgang)
                    request.Timeout = 30000;
                    request.ReadWriteTimeout = 30000;
                    request.UserAgent = "KeePassFerry/" + InstalledVersion;
                    request.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                    using (var response = (HttpWebResponse)request.GetResponse())
                    {
                        int status = (int)response.StatusCode;
                        if (status >= 300 && status < 400)
                        {
                            string location = response.Headers[HttpResponseHeader.Location];
                            if (string.IsNullOrEmpty(location)) return null;
                            uri = new Uri(uri, location);
                            continue;
                        }
                        if (status != 200) return null;
                        using (var stream = response.GetResponseStream())
                        using (var buffer = new MemoryStream())
                        {
                            stream.CopyTo(buffer);
                            return buffer.ToArray();
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                Log("download fehler " + new Uri(url).AbsolutePath + ": " + ex.GetType().Name + " " + ex.Message);
                return null;
            }
        }
    }
}
