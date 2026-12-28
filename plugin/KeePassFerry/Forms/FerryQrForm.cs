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
        private const int Side = 20;
        private const int TextWidth = 340;
        private const int Quiet = 4; // vorgeschriebener heller Rand in Modulen
        private const int OpenSeconds = 60;

        private readonly QrCode _qr;
        private readonly Panel _picture;
        private readonly Label _countdown;
        private readonly Timer _timer = new Timer { Interval = 1000 };
        private readonly DateTime _until = DateTime.UtcNow.AddSeconds(OpenSeconds);

        public bool CanCloseWithoutDataLoss
        {
            get { return true; }
        }

        internal FerryQrForm(PwEntry entry, QrCode qr)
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

            string user = entry.Strings.ReadSafe(PwDefs.UserNameField).Trim();
            string title = entry.Strings.ReadSafe(PwDefs.TitleField).Trim();
            int y = 18;
            Label name = AddLabel(title.Length == 0 || title == user ? user : user.Length == 0 ? title : title + "\n" + user, ref y);
            name.UseMnemonic = false;
            AddLabel(FerryText.T("Scan the QR code with the authenticator app on your other device."), ref y);
            _picture = new Panel { Location = new Point(Side, y), Size = new Size(TextWidth, TextWidth), BackColor = Color.White };
            _picture.Paint += DrawQrCode;
            Controls.Add(_picture);
            y = _picture.Bottom + 12;
            AddLabel(FerryText.T("Anyone who scans this QR code can permanently generate codes for this account."), ref y);
            _countdown = AddLabel(CountdownText(OpenSeconds), ref y);
            _countdown.ForeColor = SystemColors.GrayText;

            string closeText = FerryText.T("Close");
            int closeWidth = Math.Max(100, FormScaling.TextWidth(closeText, Font) + 24);
            var close = new Button
            {
                Text = closeText,
                DialogResult = DialogResult.Cancel,
                Size = new Size(closeWidth, 32),
                Location = new Point(Side + TextWidth - closeWidth, y + 4)
            };
            Controls.Add(close);
            ClientSize = new Size(TextWidth + 2 * Side, close.Bottom + 18);
            AcceptButton = CancelButton = close;
            ActiveControl = close;
            FormScaling.Apply(this);
            _timer.Tick += delegate { CountDown(); };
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
        }
    }
}
