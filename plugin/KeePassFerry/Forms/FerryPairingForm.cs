using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Bestätigung einer neuen Browser-Kopplung: zeigt den Prüfcode, der auch im Browser angezeigt wird.
    /// Texte auf Deutsch oder Englisch je nach KeePass-Sprache (FerryText).
    /// </summary>
    public sealed class FerryPairingForm : Form
    {
        private readonly TextBox _name;
        private readonly string _defaultName;

        /// <summary>Name der Kopplung: die Eingabe, ohne Eingabe der vom Browser gemeldete Name</summary>
        public string ChosenName
        {
            get
            {
                string clean = FerryIdentity.CleanClientName(_name.Text);
                return clean.Length > 0 ? clean : _defaultName;
            }
        }

        // hostInfo: vom Plugin ermittelter Browser und Erweiterung (null bei ausdrücklich erlaubten Testprogrammen)
        internal FerryPairingForm(string clientName, string code, HostProcessInfo hostInfo)
        {
            string display = string.IsNullOrWhiteSpace(clientName) ? "KeePassFerry" : clientName;

            Text = FerryText.T("KeePassFerry – Browser koppeln", "KeePassFerry – pair browser");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(440, 354);
            Font = new Font("Segoe UI", 9.75F);

            var intro = new Label
            {
                AutoSize = false,
                Location = new Point(20, 18),
                Size = new Size(400, 60),
                Text = FerryText.F("Die Browser-Erweiterung „{0}“ möchte sich mit KeePass verbinden. Verbinde nur, wenn im Browser genau derselbe Code angezeigt wird:",
                    "The browser extension \"{0}\" wants to connect to KeePass. Only connect if the browser shows exactly the same code:", display)
            };
            var codeLabel = new Label
            {
                AutoSize = false,
                Location = new Point(20, 82),
                Size = new Size(400, 60),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Consolas", 26F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 73, 127),
                Text = code.Length == 6 ? code.Substring(0, 3) + " " + code.Substring(3) : code
            };
            var origin = new Label
            {
                AutoSize = false,
                Location = new Point(20, 146),
                Size = new Size(400, 44),
                Text = OriginText(hostInfo)
            };
            if (hostInfo == null || !hostInfo.BrowserKnown) origin.ForeColor = Color.FromArgb(180, 30, 30);
            var hint = new Label
            {
                AutoSize = false,
                Location = new Point(20, 194),
                Size = new Size(400, 36),
                ForeColor = SystemColors.GrayText,
                Text = FerryText.T("Wenn du die Verbindung nicht selbst gestartet hast, lehne sie ab.",
                    "If you did not start this connection yourself, decline it.")
            };
            var nameLabel = new Label
            {
                AutoSize = false,
                Location = new Point(20, 234),
                Size = new Size(400, 22),
                Text = FerryText.T("Name dieser Kopplung (z. B. Chrome Laptop):", "Name of this pairing (e.g. Chrome laptop):")
            };
            _defaultName = FerryIdentity.CleanClientName(clientName);
            _name = new TextBox { Location = new Point(20, 258), Width = 400, MaxLength = 80, Text = _defaultName };
            var accept = new Button
            {
                Text = FerryText.T("Verbinden", "Connect"),
                DialogResult = DialogResult.OK,
                Location = new Point(214, 304),
                Size = new Size(100, 32)
            };
            var decline = new Button
            {
                Text = FerryText.T("Ablehnen", "Decline"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(320, 304),
                Size = new Size(100, 32)
            };
            Controls.AddRange(new Control[] { intro, codeLabel, origin, hint, nameLabel, _name, accept, decline });
            // Sicherer Standard: Enter/Esc lehnen ab, Verbinden nur per bewusstem Klick
            AcceptButton = decline;
            CancelButton = decline;
            ActiveControl = decline;
            // Enter im Namensfeld lehnt nicht ab und verbindet nicht
            _name.Enter += delegate { AcceptButton = null; };
            _name.Leave += delegate { AcceptButton = decline; };
            _name.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) e.SuppressKeyPress = true; };
            FormScaling.Apply(this);
        }

        // "Browser: Microsoft Edge (msedge.exe) · Erweiterung aus dem Store"; Warnung, wenn kein bekannter Browser
        private static string OriginText(HostProcessInfo hostInfo)
        {
            if (hostInfo == null)
                return FerryText.T("Kein Browser: ein in der Konfiguration erlaubtes Programm.", "Not a browser: a program allowed in the configuration.");
            bool testBuild;
            NativeHostRegistration.IsAllowedOrigin(hostInfo.ExtensionOrigin, out testBuild);
            string extension = testBuild
                ? FerryText.T("Testversion der Erweiterung", "test build of the extension")
                : FerryText.T("Erweiterung aus dem Store", "extension from the store");
            if (hostInfo.BrowserExe == null)
                return FerryText.T("Achtung: Der Browser ließ sich nicht ermitteln. ", "Warning: the browser could not be determined. ") + extension + ".";
            string browser = hostInfo.BrowserName + " (" + System.IO.Path.GetFileName(hostInfo.BrowserExe) + ")";
            if (!hostInfo.BrowserKnown)
                return FerryText.F("Achtung: Gestartet von {0}, das ist kein bekannter Browser.",
                    "Warning: started by {0}, which is not a known browser.", browser);
            return FerryText.F("Browser: {0} · {1}", "Browser: {0} · {1}", browser, extension);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
        }
    }
}
