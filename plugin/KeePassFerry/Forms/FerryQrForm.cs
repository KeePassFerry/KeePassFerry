using System;
using System.Drawing;
using System.Windows.Forms;
using KeePass.UI;
using KeePassLib;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Einmalcode-Schlüssel als QR-Code zum Einrichten eines zweiten Geräts. Schließt sich nach einer Minute und beim
    /// Sperren von KeePass. Immer dunkel auf hell, sonst lesen ihn manche Apps nicht.
    /// </summary>
    internal sealed class FerryQrForm : Form, IGwmWindow
    {
        private const int Side = FerryDialogStyle.Side;
        private const int TextWidth = 340;
        private const int FormWidth = TextWidth + 2 * Side;
        private const int Quiet = 4; // vorgeschriebener heller Rand in Modulen
        private const int OpenSeconds = 60;

        private readonly QrCode _qr;
        private readonly Font _titleFont;
        private readonly Panel _picture;
        private readonly Label _countdown;
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private readonly DateTime _until = DateTime.UtcNow.AddSeconds(OpenSeconds);

        public bool CanCloseWithoutDataLoss
        {
            get { return true; }
        }

        internal FerryQrForm(PwEntry entry, PwDatabase db, QrCode qr)
        {
            _qr = qr;
            Text = FerryText.T("QR code for one-time codes");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.75F);

            BackColor = SystemColors.Window;
            _titleFont = new Font("Segoe UI Semibold", 13F);

            string user = DisplayText(entry, PwDefs.UserNameField, db);
            string title = DisplayText(entry, PwDefs.TitleField, db);
            int y = 12 + FerryDialogStyle.AddHeader(this, _titleFont, title.Length > 0 ? title : user, title.Length > 0 && user != title ? user : "", FormWidth);
            AddLabel(FerryText.T("Scan the QR code with the authenticator app on your other device."), ref y);
            _picture = new Panel { Location = new Point(Side, y), Size = new Size(TextWidth, TextWidth), BackColor = Color.White };
            _picture.Paint += DrawQrCode;
            Controls.Add(_picture);
            y = _picture.Bottom + 10;
            AddLabel(FerryText.T("Anyone who scans this QR code can permanently generate codes for this account."), ref y);
            _countdown = new Label { Text = CountdownText(OpenSeconds), ForeColor = SystemColors.GrayText };
            FerryDialogStyle.AddFooter(this, y + 4, FormWidth, _countdown);
            FormScaling.Apply(this);
            _timer.Tick += delegate { CountDown(); };
        }

        // Referenzen ({REF:…}) aufgelöst, mit dem Titel des Eintrags, aus dem der Wert stammt
        private static string DisplayText(PwEntry entry, string field, PwDatabase db)
        {
            string value = (References.Resolve(entry, entry.Strings.ReadSafe(field), db) ?? "").Trim();
            string source = FerryService.ReferenceSourceTitle(entry, field, db);
            return source == null || value.Length == 0 ? value : FerryText.T("{0} (from \"{1}\")", value, source);
        }

        private Label AddLabel(string text, ref int y)
        {
            var label = new Label
            {
                Text = text,
                Location = new Point(Side, y),
                Size = new Size(TextWidth, FormScaling.TextHeight(text, Font, TextWidth))
            };
            Controls.Add(label);
            y = label.Bottom + 10;
            return label;
        }

        private static string CountdownText(int seconds)
        {
            return FerryText.T("This window closes in {0} seconds.", seconds);
        }

        private void CountDown()
        {
            int left = (int)Math.Ceiling((_until - DateTime.UtcNow).TotalSeconds);
            if (left <= 0) Close();
            else _countdown.Text = CountdownText(left);
        }

        // Module in ganzen Pixeln, sonst werden die Kanten unscharf
        private void DrawQrCode(object sender, PaintEventArgs e)
        {
            int modules = _qr.Size + 2 * Quiet;
            int scale = Math.Max(1, _picture.ClientSize.Width / modules);
            int left = (_picture.ClientSize.Width - _qr.Size * scale) / 2;
            int top = (_picture.ClientSize.Height - _qr.Size * scale) / 2;
            for (int row = 0; row < _qr.Size; row++)
                for (int column = 0; column < _qr.Size; column++)
                    if (_qr.IsDark(row, column))
                        e.Graphics.FillRectangle(Brushes.Black, left + column * scale, top + row * scale, scale, scale);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            GlobalWindowManager.AddWindow(this, this);
            _timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            GlobalWindowManager.RemoveWindow(this);
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
            if (disposing) _titleFont.Dispose();
        }
    }
}
