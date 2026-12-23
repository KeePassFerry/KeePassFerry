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

            Text = FerryText.T("KeePassFerry – pair browser");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.75F);

            var intro = new Label
            {
                Text = FerryText.T("The browser extension \"{0}\" wants to connect to KeePass. Only connect if the browser shows exactly the same code:", display)
            };
            _code = new Label
            {
                AutoSize = false,
                Size = new Size(TextWidth, 60),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Consolas", 26F, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 73, 127),
                Text = code.Length == 6 ? code.Substring(0, 3) + " " + code.Substring(3) : code
            };
            var origin = new Label
            {
                Text = OriginText(hostInfo)
            };
            if (hostInfo == null || !hostInfo.BrowserKnown) origin.ForeColor = Color.FromArgb(180, 30, 30);
            var hint = new Label
            {
                ForeColor = SystemColors.GrayText,
                Text = FerryText.T("If you did not start this connection yourself, decline it.")
            };
            var nameLabel = new Label
            {
                Text = FerryText.T("Name of this pairing (e.g. Chrome laptop):")
            };
            _defaultName = FerryIdentity.CleanClientName(clientName);
            _name = new TextBox { Width = TextWidth, MaxLength = 80, Text = _defaultName };
            var accept = new Button
            {
                Text = FerryText.T("Connect"),
                DialogResult = DialogResult.OK,
                Location = new Point(214, 0),
                Size = new Size(100, 32)
            };
            var decline = new Button
            {
                Text = FerryText.T("Decline"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(320, 0),
                Size = new Size(100, 32)
            };
            Controls.AddRange(new Control[] { intro, _code, origin, hint, nameLabel, _name, accept, decline });
            // Von oben nach unten: jeder Text so hoch, wie er umgebrochen ist
            int y = 18;
            Place(intro, 12, ref y);
            Place(_code, 6, ref y);
            Place(origin, 14, ref y);
            Place(hint, 14, ref y);
            Place(nameLabel, 4, ref y);
            Place(_name, 22, ref y);
            accept.Top = decline.Top = y;
            FerryLayout.WidenRow(6, accept, decline);
            ClientSize = new Size(TextWidth + 2 * Side, y + accept.Height + 18);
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

        private readonly Label _code;
        private const int Side = 20;
        private const int TextWidth = 400;

        private void Place(Control control, int gap, ref int y)
        {
            var label = control as Label;
            if (label != null && label != _code)
            {
                label.AutoSize = false;
                label.Size = new Size(TextWidth, FormScaling.TextHeight(label.Text, Font, TextWidth));
            }
            control.Location = new Point(Side, y);
            y += control.Height + gap;
        }

        // "Browser: Microsoft Edge (msedge.exe) · Erweiterung aus dem Store"; Warnung, wenn kein bekannter Browser
        private static string OriginText(HostProcessInfo hostInfo)
        {
            if (hostInfo == null)
                return FerryText.T("Not a browser: a program allowed in the configuration.");
            bool testBuild;
            NativeHostRegistration.IsAllowedOrigin(hostInfo.ExtensionOrigin, out testBuild);
            string extension = testBuild
                ? FerryText.T("test build of the extension")
                : FerryText.T("extension from the store");
            if (hostInfo.BrowserExe == null)
                return FerryText.T("Warning: the browser could not be determined. {0}.", extension);
            string browser = hostInfo.BrowserName + " (" + System.IO.Path.GetFileName(hostInfo.BrowserExe) + ")";
            if (!hostInfo.BrowserKnown)
                return FerryText.T("Warning: started by {0}, which is not a known browser.", browser);
            return FerryText.T("Browser: {0} · {1}", browser, extension);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
        }
    }
}
