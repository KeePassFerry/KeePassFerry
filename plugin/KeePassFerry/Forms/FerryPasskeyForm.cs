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
        private const int Side = FerryDialogStyle.Side;
        private const int FormWidth = 520;
        private const int LabelWidth = 148;
        private const int ValueLeft = Side + LabelWidth + 10;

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

            BackColor = SystemColors.Window;
            _idFont = new Font("Consolas", 9.75F);
            _titleFont = new Font("Segoe UI Semibold", 13F);

            int y = 4 + FerryDialogStyle.AddHeader(this, _titleFont, entry.Strings.ReadSafe("KPEX_PASSKEY_RELYING_PARTY"),
                entry.Strings.ReadSafe("KPEX_PASSKEY_USERNAME"), FormWidth);
            string algorithm = PasskeyAlgorithm.Name(entry.Strings.ReadSafe("KPEX_PASSKEY_PRIVATE_KEY_PEM"));
            string note = algorithm == PasskeyAlgorithm.Supported ? null
                : FerryText.T("KeePassFerry does not support this algorithm and cannot sign in with this passkey.");
            AddRow(FerryText.T("Algorithm:"), algorithm ?? FerryText.T("Unknown"), Font, note, ref y);
            AddRow(FerryText.T("Passkey ID:"), entry.Strings.ReadSafe("KPEX_PASSKEY_CREDENTIAL_ID"), _idFont, null, ref y);
            AddRow(FerryText.T("Account ID:"), entry.Strings.ReadSafe("KPEX_PASSKEY_USER_HANDLE"), _idFont, null, ref y);
            AddRow(FerryText.T("Backup allowed (BE):"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_FLAG_BE") != "0"), Font, null, ref y);
            AddRow(FerryText.T("Backed up (BS):"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_FLAG_BS") != "0"), Font, null, ref y);
            AddRow(FerryText.T("PRF extension:"), YesNo(entry.Strings.ReadSafe("KPEX_PASSKEY_PRF").Length > 0), Font, null, ref y);

            FerryDialogStyle.AddFooter(this, y + 8, FormWidth, null);
            FormScaling.Apply(this);
        }

        private readonly Font _idFont;
        private readonly Font _titleFont;

        // Bezeichnung links, Wert rechts zum Markieren und Kopieren, feine Linie zwischen den Zeilen
        private void AddRow(string label, string value, Font font, string note, ref int y)
        {
            if (y > _firstRow && _firstRow > 0)
                Controls.Add(new Panel { BackColor = SystemColors.ControlLight, Location = new Point(Side, y), Size = new Size(FormWidth - 2 * Side, 1) });
            else _firstRow = y;
            int top = y + 9;
            var name = new Label
            {
                Text = label,
                ForeColor = SystemColors.GrayText,
                Location = new Point(Side - 3, top),
                Size = new Size(LabelWidth, FormScaling.TextHeight(label, Font, LabelWidth))
            };
            Controls.Add(name);
            TextBox box = FerryDialogStyle.AddValue(this, value, font, new Point(ValueLeft, top), FormWidth - ValueLeft - Side);
            int bottom = Math.Max(name.Bottom, box.Bottom);
            if (note != null)
            {
                var warning = new Label
                {
                    Text = note,
                    ForeColor = Color.FromArgb(180, 30, 30),
                    Location = new Point(ValueLeft - 3, bottom + 2),
                    Size = new Size(FormWidth - ValueLeft - Side + 3, FormScaling.TextHeight(note, Font, FormWidth - ValueLeft - Side + 3))
                };
                Controls.Add(warning);
                bottom = warning.Bottom;
            }
            y = bottom + 8;
        }

        private int _firstRow;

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

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            _idFont.Dispose();
            _titleFont.Dispose();
        }
    }
}
