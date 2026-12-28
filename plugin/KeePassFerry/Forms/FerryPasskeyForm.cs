using System;
using System.Drawing;
using System.Windows.Forms;
using KeePass.UI;
using KeePassLib;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Angaben zu einem Passkey, ohne den privaten Schlüssel. KeePass darf das Fenster beim Sperren schließen.
    /// </summary>
    internal sealed class FerryPasskeyForm : Form, IGwmWindow
    {
        private const int Side = 20;
        private const int ValueWidth = 340;

        public bool CanCloseWithoutDataLoss
        {
            get { return true; }
        }

        internal FerryPasskeyForm(PwEntry entry)
        {
            Text = FerryText.T("Passkey details");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9.75F);

            string algorithm = PasskeyAlgorithm.Name(entry.Strings.ReadSafe("KPEX_PASSKEY_PRIVATE_KEY_PEM"));
            string[] rows =
            {
                FerryText.T("Website:"), entry.Strings.ReadSafe("KPEX_PASSKEY_RELYING_PARTY"),
                FerryText.T("User name:"), entry.Strings.ReadSafe("KPEX_PASSKEY_USERNAME"),
                FerryText.T("Algorithm:"), algorithm ?? FerryText.T("Unknown"),
                FerryText.T("Passkey ID:"), entry.Strings.ReadSafe("KPEX_PASSKEY_CREDENTIAL_ID"),
                FerryText.T("Account ID:"), entry.Strings.ReadSafe("KPEX_PASSKEY_USER_HANDLE"),
                FerryText.T("Backup allowed (BE):"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_FLAG_BE") != "0"),
                FerryText.T("Backed up (BS):"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_FLAG_BS") != "0"),
                FerryText.T("PRF extension:"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_PRF").Length > 0)
            };
            int labelWidth = 0;
            for (int i = 0; i < rows.Length; i += 2)
                labelWidth = Math.Max(labelWidth, FormScaling.TextWidth(rows[i], Font));
            int valueLeft = Side + labelWidth + 12;
            int y = 18;
            for (int i = 0; i < rows.Length; i += 2)
            {
                string value = rows[i + 1].Length > 0 ? rows[i + 1] : "–";
                var box = new TextBox
                {
                    Text = value,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    BackColor = SystemColors.Control,
                    Multiline = true,
                    TabStop = false,
                    Location = new Point(valueLeft, y),
                    Size = new Size(ValueWidth, ValueHeight(value))
                };
                Controls.Add(new Label { Text = rows[i], Location = new Point(Side, y), Size = new Size(labelWidth + 4, FormScaling.TextHeight(rows[i], Font, labelWidth + 4)) });
                Controls.Add(box);
                y += box.Height + 8;
                if (i == 4 && algorithm != PasskeyAlgorithm.Supported)
                {
                    string text = FerryText.T("KeePassFerry does not support this algorithm and cannot sign in with this passkey.");
                    var note = new Label
                    {
                        Text = text,
                        ForeColor = Color.FromArgb(180, 30, 30),
                        Location = new Point(valueLeft, y - 4),
                        Size = new Size(ValueWidth, FormScaling.TextHeight(text, Font, ValueWidth))
                    };
                    Controls.Add(note);
                    y = note.Bottom + 8;
                }
            }
            string closeText = FerryText.T("Close");
            int closeWidth = Math.Max(100, FormScaling.TextWidth(closeText, Font) + 24);
            int width = valueLeft + ValueWidth + Side;
            var close = new Button
            {
                Text = closeText,
                DialogResult = DialogResult.Cancel,
                Size = new Size(closeWidth, 32),
                Location = new Point(width - Side - closeWidth, y + 10)
            };
            Controls.Add(close);
            ClientSize = new Size(width, close.Bottom + 18);
            AcceptButton = CancelButton = close;
            ActiveControl = close;
            FormScaling.Apply(this);
        }

        // Kennungen haben keine Leerzeichen und brechen im Textfeld an beliebiger Stelle um
        private int ValueHeight(string value)
        {
            int lines = 1 + (FormScaling.TextWidth(value, Font) - 1) / (ValueWidth - 12);
            return FormScaling.TextHeight("Ag", Font, ValueWidth) * lines + 1;
        }

        private static string YesNo(bool value)
        {
            return value ? FerryText.T("Yes") : FerryText.T("No");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            GlobalWindowManager.AddWindow(this, this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            GlobalWindowManager.RemoveWindow(this);
            base.OnFormClosed(e);
        }
    }
}
