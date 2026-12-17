using System;
using System.Drawing;
using System.Windows.Forms;
using KeePassLib;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Reiter "KeePassFerry" im Gruppendialog: ob der Browser die Einträge dieser Gruppe (samt Untergruppen) angeboten
    /// bekommt. Eigene Einstellung der Gruppe (<see cref="BrowserAccess"/>); eine gesperrte übergeordnete Gruppe geht vor,
    /// ohne die Einstellung hier zu ändern. Gespeichert wird mit OK im Gruppendialog.
    /// </summary>
    public sealed class FerryGroupUserControl : UserControl
    {
        private readonly KeePassFerryExt _plugin;
        private readonly PwGroup _group;
        private readonly CheckBox _offer;
        private readonly Label _status;
        private readonly PwGroup _blocking;
        private readonly bool _inRecycleBin;

        public FerryGroupUserControl(KeePassFerryExt plugin, PwGroup group)
        {
            _plugin = plugin;
            _group = group;
            Padding = new Padding(12);
            BackColor = Color.Transparent;

            PwDatabase db = _plugin._host.Database;
            _blocking = BrowserAccess.BlockingGroup(group.ParentGroup);
            PwGroup recycleBin = db.RecycleBinEnabled ? db.RootGroup.FindGroup(db.RecycleBinUuid, true) : null;
            _inRecycleBin = recycleBin != null && group.IsOrIsContainedIn(recycleBin);

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            var explanation = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12),
                Text = FerryText.T(
                    "Gilt für diese Gruppe sowie alle untergeordneten Gruppen und Einträge.",
                    "Applies to this group and all its subgroups and entries.")
            };
            _offer = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8),
                Text = FerryText.T("Zugriff durch KeePassFerry zulassen", "Allow access by KeePassFerry"),
                Checked = !BrowserAccess.IsGroupHiddenItself(group),
                Enabled = _blocking == null && !_inRecycleBin
            };
            _offer.CheckedChanged += delegate { UpdateStatus(); };
            _status = new Label { AutoSize = true, Margin = new Padding(0, 0, 0, 12), ForeColor = SystemColors.GrayText };

            layout.Controls.Add(explanation);
            layout.Controls.Add(_offer);
            layout.Controls.Add(_status);
            Controls.Add(layout);

            // Zeilenumbruch der Texte an die Breite des Reiters anpassen
            layout.Resize += delegate
            {
                int width = Math.Max(200, layout.ClientSize.Width - 8);
                explanation.MaximumSize = new Size(width, 0);
                _status.MaximumSize = new Size(width, 0);
            };
            HandleCreated += delegate
            {
                Form form = FindForm();
                if (form != null) form.FormClosed += OnDialogClosed;
            };
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_inRecycleBin)
                _status.Text = FerryText.T("Einträge im Papierkorb sind für KeePassFerry grundsätzlich nicht zugänglich.",
                    "Entries in the recycle bin are never accessible to KeePassFerry.");
            else if (_blocking != null)
                _status.Text = FerryText.T(
                    "Zugriff verweigert durch übergeordnete Gruppe „" + _blocking.Name + "“. Die Einstellung dieser Gruppe bleibt erhalten und wird wieder wirksam, sobald der Zugriff für „" + _blocking.Name + "“ zugelassen ist.",
                    "Access denied by parent group \"" + _blocking.Name + "\". The setting of this group is kept and takes effect again once access is allowed for \"" + _blocking.Name + "\".");
            else if (_offer.Checked)
                _status.Text = FerryText.T("Zugriff zugelassen. Untergeordnete Gruppen und Einträge können einzeln ausgeschlossen werden.",
                    "Access allowed. Subgroups and entries can be excluded individually.");
            else
                _status.Text = FerryText.T("Zugriff verweigert für diese Gruppe sowie alle untergeordneten Gruppen und Einträge. Deren eigene Einstellungen bleiben erhalten.",
                    "Access denied for this group and all its subgroups and entries. Their own settings are kept.");
        }

        private void OnDialogClosed(object sender, FormClosedEventArgs e)
        {
            Form form = (Form)sender;
            form.FormClosed -= OnDialogClosed;
            if (form.DialogResult != DialogResult.OK) return;
            bool hidden = !_offer.Checked;
            if (hidden == BrowserAccess.IsGroupHiddenItself(_group)) return;
            BrowserAccess.SetGroupHidden(_group, hidden);
            _group.Touch(true, false);
            PwDatabase db = _plugin._host.Database;
            if (db != null && db.IsOpen) db.Modified = true;
            _plugin._host.MainWindow.UpdateUI(false, null, true, null, true, null, true);
        }
    }
}
