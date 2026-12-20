using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using KeePass.Util;

namespace KeePassFerry
{
    /// <summary>
    /// Aktualisiert das Plugin mit einem Klick: KeePassFerry-Setup.exe aus einem GitHub-Release laden (aus dem
    /// Browser genau die Version, die die Erweiterung braucht; in den Optionen die neueste) und nur starten, wenn
    /// - SHA256SUMS.txt mit dem Release-Schlüssel (FerryReleaseKey, privater Teil nur offline beim Herausgeber) signiert ist,
    /// - die Liste eine neuere Version als die installierte nennt, aus dem Browser genau die verlangte (kein Zurückspielen alter Setups), und
    /// - das geladene Setup die dort genannte Prüfsumme hat.
    /// Downloads folgen Umleitungen nur über HTTPS zu github.com bzw. *.githubusercontent.com.
    /// Das Setup läuft sichtbar mit seinem Assistenten: Es fragt, ob es KeePass schließen soll, ersetzt das Plugin und
    /// startet KeePass am Ende auf Wunsch wieder (eigener [Run]-Eintrag, nicht Restart Manager).
    /// </summary>
    internal static class FerryUpdater
    {
        private const string LatestReleaseUrl = "https://github.com/KeePassFerry/KeePassFerry/releases/latest/download/";
        private const string TaggedReleaseUrl = "https://github.com/KeePassFerry/KeePassFerry/releases/download/v";

        // KeePass-Optionen: welche Erweiterung sich verbindet, die normale oder "KeePassFerry Prerelease" (Schlüssel seit 1.0.51)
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

        internal const string SmartAppControlFeature = "KEEPASSFERRY_SMART_APP_CONTROL";

        /// <summary>Smart App Control (Windows 11) ist eingeschaltet: Windows kann nicht signierte Dateien blockieren</summary>
        internal static bool SmartAppControl
        {
            get
            {
                try
                {
                    return IsSmartAppControlOn(Microsoft.Win32.Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\CI\Policy", "VerifiedAndReputablePolicyState", null));
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        // 0 = aus, 1 = ein, 2 = Auswertung; fehlt auf älteren Windows-Versionen
        internal static bool IsSmartAppControlOn(object state)
        {
            return state is int && (int)state == 1;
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

        /// <summary>Angaben aus der signierten Prüfsummenliste eines Releases</summary>
        internal sealed class Release
        {
            // null, "download_failed" oder "signature_invalid"
            internal string Error;
            // Version des Plugins im Setup und SHA-256 des Setups
            internal string Version;
            internal string SetupHash;
        }

        /// <summary>Plugin-Version im neuesten normalen Release (Vorab-Releases zählen bei GitHub nicht)</summary>
        internal static Release LatestRelease()
        {
            return ReadRelease(LatestReleaseUrl);
        }

        /// <summary>
        /// Release mit genau dieser Plugin-Version. Version "1.2.3", sonst null (kommt von der Erweiterung und wird Teil der Adresse)
        /// </summary>
        internal static string ReleaseUrlFor(string version)
        {
            return version != null && Regex.IsMatch(version, @"\A[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ? TaggedReleaseUrl + version + "/" : null;
        }

        /// <summary>
        /// Von der Erweiterung verlangtes Release prüfen: null, wenn es installiert werden kann, sonst das Ergebnis
        /// ("uptodate", "download_failed", "signature_invalid")
        /// </summary>
        internal static string CheckRequested(string version)
        {
            string url = ReleaseUrlFor(version);
            if (url == null) return "download_failed";
            if (!IsNewer(version, InstalledVersion)) return "uptodate";
            return Reject(ReadRelease(url), version, InstalledVersion);
        }

        // Nur ein gültiges, neueres Release; mit requested nur genau diese Version
        internal static string Reject(Release release, string requested, string installed)
        {
            if (release.Error != null) return release.Error;
            if (requested != null && release.Version != requested) return "signature_invalid";
            return IsNewer(release.Version, installed) ? null : "uptodate";
        }

        private static Release ReadRelease(string url)
        {
            byte[] sums = Download(url + SumsName);
            byte[] signature = Download(url + SignatureName);
            Log("pruefsummen=" + (sums == null ? "fehlt" : sums.Length.ToString()) + " signatur=" + (signature == null ? "fehlt" : signature.Length.ToString()));
            if (sums == null || signature == null) return new Release { Error = "download_failed" };
            return SignatureValid(sums, signature) ? ParseSums(sums) : new Release { Error = "signature_invalid" };
        }

        // Signierte Liste: "<sha256>  KeePassFerry-Setup.exe" und die Versionszeile "<sha256>  KeePassFerry-Setup-1.2.3.exe"
        // (gleiche Prüfsumme; seit 1.0.48 ohne eigene Datei im Release, belegt nur die Version)
        internal static Release ParseSums(byte[] sums)
        {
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
            if (expected == null || expected != versionedHash) return new Release { Error = "signature_invalid" };
            return new Release { Version = offered, SetupHash = expected };
        }

        internal static bool IsNewer(string latest, string installed)
        {
            Version a, b;
            return Version.TryParse(latest, out a) && Version.TryParse(installed, out b) && a > b;
        }

        /// <summary>
        /// Lädt, prüft und startet das Setup: genau die verlangte Version, bei null das neueste
        /// normale Release. Ergebnis: "started", "uptodate", "download_failed", "signature_invalid", "checksum_mismatch", "cancelled" (UAC abgelehnt) oder "start_failed".
        /// </summary>
        internal static string Run(string version)
        {
            string result = RunSteps(version);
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

        private static string RunSteps(string version)
        {
            if (SetupOpen)
            {
                Log("setup ist schon offen");
                return "started";
            }
            Log("start installiert=" + InstalledVersion + " verlangt=" + (version ?? "neueste"));
            string releaseUrl = version == null ? LatestReleaseUrl : ReleaseUrlFor(version);
            if (releaseUrl == null) return "download_failed";
            Release release = ReadRelease(releaseUrl);
            string rejected = Reject(release, version, InstalledVersion);
            if (rejected != null) return rejected;
            string expected = release.SetupHash;

            byte[] setup = Download(releaseUrl + SetupName);
            Log("setup=" + (setup == null ? "fehlt" : setup.Length.ToString()) + " angeboten=" + release.Version);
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
        internal static void RunFromBrowser(string version)
        {
            ReportResult(Run(version));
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
