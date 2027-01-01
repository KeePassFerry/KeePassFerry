// KeePassFerry-Installer.exe: lädt das Setup der neuesten Version von GitHub, prüft es und startet es.
// Diese Datei bleibt über alle Versionen unverändert (Prüfsumme in installer/starter/KeePassFerry-Installer.sha256).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;


namespace KeePassFerry.Installer
{
    internal static class Starter
    {
        internal const string ReleaseUrl = "https://github.com/KeePassFerry/KeePassFerry/releases/latest/download/";
        internal const string ReleasePage = "https://github.com/KeePassFerry/KeePassFerry/releases/latest";
        internal const string SetupName = "KeePassFerry-Setup.exe";
        internal const string VersionedSetupPrefix = "KeePassFerry-Setup-";
        private const string SumsName = "SHA256SUMS.txt";
        private const string SignatureName = "SHA256SUMS.txt.sig";
        private const int MaxRedirects = 5;
        internal const string NotSigned = "The release files are not correctly signed. Please do not download the setup for now and report the problem on GitHub.";

        // Öffentlicher Teil des Release-Signaturschlüssels (wie plugin/KeePassFerry/FerryReleaseKey.cs)
        internal const string PublicKeyXml = "<RSAKeyValue><Modulus>xVGoCJay6OXCxkNvWAosfgsGJifnFGJfdFU/LBm2T01F6UFtbCAO8e5kEAGNK8GLlXik2XYwBfzxV2siqPbjsIX5NI7elSOK/rPJTitP0RMKjdYye7nUekK3U4hlb+yDyXp0ZRnNbfzz/dZnvrGoHtOILq56kUZHBgLmEZ5hZk1FQfO0SpYXNOn5ADppqjsOWZkJbdXtCgxt0tGbrO7+Djj96TJgDyrCfjJu+YjHbaIUoMdKsUa4jCseF3+XtglXvfnYihzWIi2fIHg4DPBjWWx4eqm4sfVkOLG/fWAQL1W58LA2/V1AnY//68cH0wsfYmYzSnC+H45NcuUwcDRkK0qo+Gz6Oe8g0O5xcuxevBPL/52ZmN6CppX/Ak+zbM//oOS2Nx5hmbv9+F+3RONv6wVzEs4EAfOyBfTaF5t9bry/OMJzkDX8/8UYpAMW59ovU65RnIgag374RLksrs1CpYZ535mEIwDKvvVN5RmVOAVTKw7pDRcRQc8cMfDBAg5N</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

        private static readonly Dictionary<string, string> Texts = LoadTexts();

        // Übersetzung eines englischen Textes (Languages\*.txt, Zeilen "Englisch = Übersetzung"); ohne Eintrag Englisch
        internal static string T(string english)
        {
            string text;
            return Texts.TryGetValue(english, out text) ? text : english;
        }

        // Windows-Sprache vom Genauen zum Allgemeinen: zh-CN, zh-Hans, zh; die erste vorhandene Datei gilt
        private static Dictionary<string, string> LoadTexts()
        {
            var texts = new Dictionary<string, string>();
            for (CultureInfo c = CultureInfo.CurrentUICulture; c.Name.Length > 0; c = c.Parent)
            {
                Stream file = typeof(Starter).Assembly.GetManifestResourceStream("Languages." + c.Name + ".txt");
                if (file == null) continue;
                using (var reader = new StreamReader(file, Encoding.UTF8))
                    for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
                    {
                        int i = line.IndexOf(" = ", StringComparison.Ordinal);
                        if (i > 0) texts[line.Substring(0, i)] = line.Substring(i + 3);
                    }
                break;
            }
            return texts;
        }

        // Ergebnis eines Ladevorgangs: Pfad der geprüften Datei oder Fehlertext
        internal sealed class Result
        {
            public string Version;
            public string Path;
            public FileStream Lock;
            public string Error;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            // /check: alles laden und prüfen, nichts starten (für Tests); Rückgabe 0 = in Ordnung
            if (args.Length == 1 && args[0] == "/check")
            {
                Result check = Fetch();
                Console.WriteLine(check.Error ?? ("ok " + check.Version));
                Cleanup(check);
                return check.Error == null ? 0 : 1;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new StarterForm();
            Application.Run(form);
            return form.ExitCode;
        }

        internal static Result Fetch()
        {
            byte[] sums = Download(ReleaseUrl + SumsName);
            byte[] signature = Download(ReleaseUrl + SignatureName);
            if (sums == null || signature == null) return Fail(T("The release files could not be downloaded. Check your internet connection."));
            if (!SignatureValid(sums, signature)) return Fail(T(NotSigned));
            string version, expected;
            if (!ParseSums(sums, out version, out expected)) return Fail(T("The checksum list is incomplete."));

            byte[] setup = Download(ReleaseUrl + SetupName);
            if (setup == null || setup.Length == 0) return Fail(T("The setup could not be downloaded. Check your internet connection."));
            if (Sha256(setup) != expected) return Fail(T("The downloaded setup does not match the signed checksum."));

            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KeePassFerry-Setup-" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    file.Write(setup, 0, setup.Length);
                // Nur lesend geöffnet halten und die Datei auf der Platte erneut prüfen
                var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (Sha256(locked) != expected)
                {
                    locked.Dispose();
                    TryDelete(path);
                    return Fail(T("The saved setup was modified."));
                }
                return new Result { Version = version, Path = path, Lock = locked };
            }
            catch (Exception ex)
            {
                TryDelete(path);
                return Fail(T("The setup could not be saved: ") + ex.Message);
            }
        }

        private static Result Fail(string error)
        {
            return new Result { Error = error };
        }

        internal static void Cleanup(Result result)
        {
            if (result.Lock != null) result.Lock.Dispose();
            if (result.Path != null) TryDelete(result.Path);
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (Exception) { }
        }

        // Signierte Liste: "<sha256>  KeePassFerry-Setup.exe" und die Versionszeile "<sha256>  KeePassFerry-Setup-1.2.3.exe" (gleiche Prüfsumme)
        internal static bool ParseSums(byte[] sums, out string version, out string hash)
        {
            string expected = null, versionedHash = null;
            version = null;
            hash = null;
            foreach (string line in Encoding.ASCII.GetString(sums).Split('\n'))
            {
                string[] parts = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2) continue;
                string name = parts[1];
                if (name == SetupName) expected = parts[0].ToLowerInvariant();
                else if (name.StartsWith(VersionedSetupPrefix, StringComparison.Ordinal) && name.EndsWith(".exe", StringComparison.Ordinal))
                {
                    version = name.Substring(VersionedSetupPrefix.Length, name.Length - VersionedSetupPrefix.Length - 4);
                    versionedHash = parts[0].ToLowerInvariant();
                }
            }
            if (expected == null || expected != versionedHash || expected.Length != 64) return false;
            hash = expected;
            return true;
        }

        // RSA (PKCS#1 v1.5, SHA-256) gegen den eingebauten öffentlichen Release-Schlüssel
        internal static bool SignatureValid(byte[] data, byte[] signature)
        {
            try
            {
                using (var rsa = new RSACng())
                {
                    rsa.FromXmlString(PublicKeyXml);
                    return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string Sha256(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private static string Sha256(Stream data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        internal static bool AllowedHost(Uri uri)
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
                    request.Timeout = 30000;
                    request.ReadWriteTimeout = 30000;
                    request.UserAgent = "KeePassFerry-Installer/1";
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
            catch (Exception)
            {
                return null;
            }
        }
    }

    internal sealed class StarterForm : Form
    {
        private const int Side = 20;
        private readonly PictureBox _logo;
        private readonly Label _heading;
        private readonly Panel _stripe;
        private readonly Panel _footer;
        private readonly Label _status;
        private readonly ProgressBar _progress;
        private readonly Button _cancel;
        private readonly LinkLabel _link;
        private volatile bool _cancelled;
        private bool _textOnly;
        public int ExitCode = 1;

        public StarterForm()
        {
            Text = "KeePassFerry";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(440, 234);
            Font = SystemFonts.MessageBoxFont;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { }

            // Aussehen wie die Fenster des Plugins (FerryDialogStyle): Kopf mit Logo, Streifen, helle Fläche, Leiste mit Knopf
            BackColor = SystemColors.Window;
            ForeColor = SystemColors.WindowText;
            _logo = new PictureBox { Left = Side, Top = 18, Width = 40, Height = 40, SizeMode = PictureBoxSizeMode.Zoom };
            Stream logo = typeof(Starter).Assembly.GetManifestResourceStream("Logo.png");
            if (logo != null) _logo.Image = Image.FromStream(logo);
            _heading = new Label { Left = Side + 54, Top = 18, AutoSize = true, Text = "KeePassFerry", Font = new Font(Font.FontFamily, Font.Size * 1.4F) };
            if (!SystemInformation.HighContrast) _heading.ForeColor = Color.FromArgb(21, 73, 127);
            _stripe = new Panel { Left = 0, Top = 72, Width = 440, Height = 3 };
            _stripe.Paint += delegate (object sender, PaintEventArgs e)
            {
                using (var brush = new LinearGradientBrush(_stripe.ClientRectangle, Color.FromArgb(21, 73, 127), Color.FromArgb(34, 197, 94), 0F))
                    e.Graphics.FillRectangle(brush, _stripe.ClientRectangle);
            };

            _status = new Label { Left = Side, Top = 93, AutoSize = true, Text = Starter.T("Downloading KeePassFerry…") };
            _progress = new ProgressBar { Left = Side, Top = 140, Width = 400, Height = 18, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30 };
            _link = new LinkLabel { Left = Side, Top = 140, AutoSize = true, Visible = false, Text = Starter.T("Download the setup from GitHub") };
            _link.LinkClicked += delegate { Process.Start(Starter.ReleasePage); };
            _footer = new Panel { Left = 0, Top = 178, Width = 440, Height = 56, BackColor = SystemColors.Control };
            _cancel = new Button { Left = 320, Top = 12, Width = 100, Height = 32, UseVisualStyleBackColor = true, Text = Starter.T("Cancel") };
            _cancel.Click += delegate { _cancelled = true; Close(); };
            CancelButton = _cancel;
            _footer.Controls.Add(_cancel);
            Controls.AddRange(new Control[] { _logo, _heading, _stripe, _status, _progress, _link, _footer });
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Arrange();
        }

        // Fensterhöhe und Lage der übrigen Teile richten sich nach dem umgebrochenen Text
        private void Arrange()
        {
            int margin = _status.Left;
            int width = ClientSize.Width;
            _heading.Top = _logo.Top + (_logo.Height - _heading.Height) / 2;
            _stripe.Width = _footer.Width = width;
            _status.MaximumSize = new Size(width - 2 * margin, 0);
            _progress.Width = width - 2 * margin;
            int below = Math.Max(_status.Bottom, _status.Top + 2 * Font.Height) + margin / 2;
            _progress.Top = _link.Top = below;
            _footer.Top = _textOnly ? _status.Bottom + margin : below + _progress.Height + margin;
            _cancel.Width = Math.Max(_cancel.Width, _cancel.GetPreferredSize(Size.Empty).Width + margin / 2);
            _cancel.Location = new Point(width - margin - _cancel.Width, (_footer.Height - _cancel.Height) / 2);
            ClientSize = new Size(width, _footer.Bottom);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            var worker = new Thread(Work) { IsBackground = true };
            worker.Start();
        }

        private void Work()
        {
            Starter.Result result = Starter.Fetch();
            if (_cancelled)
            {
                Starter.Cleanup(result);
                return;
            }
            BeginInvoke((MethodInvoker)delegate { Finish(result); });
        }

        private void Finish(Starter.Result result)
        {
            if (result.Error != null)
            {
                ShowError(result.Error);
                return;
            }
            _status.Text = Starter.T("Starting KeePassFerry {0}…").Replace("{0}", result.Version);
            Arrange();
            Process setup;
            try
            {
                setup = Process.Start(new ProcessStartInfo(result.Path) { UseShellExecute = true });
            }
            catch (Win32Exception ex)
            {
                Starter.Cleanup(result);
                // 1223: Windows-Abfrage (UAC) abgelehnt
                if (ex.NativeErrorCode == 1223) { Close(); return; }
                ShowError(Starter.T("The setup could not be started: ") + ex.Message);
                return;
            }
            ExitCode = 0;
            Hide();
            // Datei gesperrt halten, bis das Setup beendet ist, dann aufräumen
            var waiter = new Thread(delegate ()
            {
                try { if (setup != null) setup.WaitForExit(); }
                catch (Exception) { }
                Starter.Cleanup(result);
                BeginInvoke((MethodInvoker)Close);
            }) { IsBackground = true };
            waiter.Start();
        }

        private void ShowError(string message)
        {
            _status.Text = message;
            _progress.Visible = false;
            // Ungültige Signatur: kein Link zum Setup, von dem der Text gerade abrät
            _textOnly = message == Starter.T(Starter.NotSigned);
            _link.Visible = !_textOnly;
            _cancel.Text = Starter.T("Close");
            Arrange();
        }
    }
}
