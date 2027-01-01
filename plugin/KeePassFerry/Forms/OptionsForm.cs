using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;
using KeePassFerry.Properties;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Optionen des Plugins (Extras → KeePassFerry-Optionen, auch per Knopf aus der Erweiterung): alles, was in KeePass
    /// wirkt und für alle Browser gilt – Speichern, gemeinsames Entsperren mit Windows Hello, Datenlecks-Prüfung, abgelaufene Einträge, Adressabgleich, gekoppelte
    /// Browser, Update.
    /// Was nur auf Webseiten wirkt (Ausfüllen, Feldsymbole …), liegt in der Browser-Erweiterung.
    /// </summary>
    public sealed class OptionsForm : Form
    {
        internal const string KeyEditNewEntries = "KeePassFerry.EditNewEntries";

        private readonly IPluginHost _host;
        private readonly KeePassFerryExt _plugin;
        private readonly CheckBox _editNewEntries;
        private readonly CheckBox _hibp;
        private readonly ComboBox _expiryMode;
        private readonly ComboBox _expiryWarn;
        private readonly ComboBox _passwordReminder;
        private readonly ListView _clients;
        private readonly Button _unpair;
        private readonly Button _rename;
        private readonly CheckBox _prerelease;
        private readonly CheckedListBox _hibpDbs;
        private readonly RadioButton _accuracyDomain;
        private readonly RadioButton _accuracyHostname;
        private readonly RadioButton _accuracyExact;
        private readonly ListView _accuracyOverrides;
        private readonly Button _overrideEdit;
        private readonly Button _overrideDelete;
        private readonly DatabasesPage _databases;
        private readonly PictureBox _banner;

        public OptionsForm(IPluginHost host, KeePassFerryExt plugin)
        {
            _host = host;
            _plugin = plugin;

            Text = FerryText.T("KeePassFerry – Options");
            Icon = Resources.FerryIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9F);
            const int width = 560;

            // Banner wie in den KeePass-Dialogen; Bild und Text setzt OnLoad (BannerFactory braucht die fertige Größe)
            _banner = new PictureBox { Location = new Point(0, 0), Size = new Size(width, 60), TabStop = false };

            var tabs = new TabControl { Location = new Point(12, 70), Width = width - 24 };
            var tabGeneral = new TabPage(FerryText.T("General")) { UseVisualStyleBackColor = true };
            var tabAddresses = new TabPage(FerryText.T("Addresses and browsers")) { UseVisualStyleBackColor = true };
            tabs.TabPages.Add(tabGeneral);
            var tabDatabases = new TabPage(FerryText.T("Databases")) { UseVisualStyleBackColor = true };
            tabs.TabPages.Add(tabDatabases);
            var tabUpdates = new TabPage(FerryText.T("Updates")) { UseVisualStyleBackColor = true };
            tabs.TabPages.Add(tabAddresses);
            tabs.TabPages.Add(tabUpdates);
            // Breite der Reiterseite: Reiter abzüglich Rand
            int pageWidth = tabs.Width - 8;

            var general = new Stack(tabGeneral, pageWidth);
            general.Heading(FerryText.T("New entries"));
            _editNewEntries = general.CheckBox(FerryText.T("Open entries created in the browser for editing in KeePass right away"));
            _editNewEntries.Checked = host.CustomConfig.GetBool(KeyEditNewEntries, false);

            general.Heading(FerryText.T("Data breaches"));
            _hibp = general.CheckBox(FerryText.T("Check passwords for data breaches"));
            _hibp.Checked = _plugin.Hibp != null && _plugin.Hibp.Enabled;
            _hibp.Enabled = _plugin.Hibp != null;
            general.Hint(FerryText.T("KeePass checks new and changed passwords at \"Have I Been Pwned\" and re-checks all others from time to time. Only the first 5 characters of a checksum are sent, never the password."));
            string progress = HibpProgressText();
            if (progress.Length > 0) general.Hint(progress);
            // Pro Datenbank: neue Datenbanken sind nicht eingeschaltet; schreibgeschützte lassen sich nicht prüfen
            // Unter dem Haken eingerückt und nur mit ihm bedienbar: Auswahl gehört zur Prüfung
            Label hibpDbsLabel = general.SubText(FerryText.T("For these databases (this Windows account):"));
            _hibpDbs = new CheckedListBox { CheckOnClick = true, IntegralHeight = false, Height = 56 };
            foreach (PwDocument doc in host.MainWindow.DocumentManager.Documents)
            {
                PwDatabase db = doc.Database;
                if (db == null || !db.IsOpen || host.MainWindow.IsFileLocked(doc)) continue;
                bool readOnly = FerryService.IsDatabaseReadOnly(db);
                string label = HibpChecker.DisplayName(db) + (readOnly ? FerryText.T(" (read-only)") : "");
                bool on = !readOnly && _plugin.Hibp != null && _plugin.Hibp.IsDatabaseEnabled(db, false);
                _hibpDbs.Items.Add(new HibpDbItem { Db = db, Label = label, ReadOnly = readOnly }, on);
            }
            _hibpDbs.ItemCheck += (s, e) =>
            {
                if (((HibpDbItem)_hibpDbs.Items[e.Index]).ReadOnly) e.NewValue = CheckState.Unchecked;
            };
            general.SubFull(_hibpDbs);
            EventHandler syncHibpDbs = delegate
            {
                bool on = _plugin.Hibp != null && _hibp.Checked;
                _hibpDbs.Enabled = on;
                hibpDbsLabel.Enabled = on;
            };
            _hibp.CheckedChanged += syncHibpDbs;
            syncHibpDbs(null, EventArgs.Empty);

            general.Heading(FerryText.T("Expired entries"));
            _expiryMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
            _expiryMode.Items.AddRange(new object[] {
                FerryText.T("Remind me to change the password"),
                FerryText.T("Hide") });
            _expiryMode.SelectedIndex = FerryService.HideExpired ? 1 : 0;
            general.Row(FerryText.T("Behaviour:"), _expiryMode);
            _expiryWarn = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
            foreach (int days in FerryService.ExpiryWarnDaysChoices)
                _expiryWarn.Items.Add(days == 0 ? FerryText.T("No advance warning")
                    : FerryText.T("{0} days before", days));
            _expiryWarn.SelectedIndex = Array.IndexOf(FerryService.ExpiryWarnDaysChoices, FerryService.ExpiryWarnDays);
            general.Row(FerryText.T("Advance warning:"), _expiryWarn);
            general.Hint(FerryText.T("Only applies to entries with an expiry date (\"Expires\"). \"Remind\" keeps filling them in and suggests changing the password; \"Hide\" no longer offers them in the browser."));

            var databases = new Stack(tabDatabases, pageWidth);
            databases.Heading(FerryText.T("Unlock databases together"));
            _databases = new DatabasesPage(this, host);
            databases.Full(_databases.List);
            _databases.FitColumns();
            databases.Buttons(_databases.Add, _databases.Remove, _databases.Up, _databases.Down);
            databases.Hint(FerryText.T("Unlock automatically: ticked databases are unlocked together when KeePass starts and after locking, the topmost one first. All others stay available as a locked tab; a click on the tab unlocks them."));
            if (IsLoaded("KeeLiveSync"))
                databases.Hint(FerryText.T("KeeLiveSync unlocks the databases it syncs itself. They do not belong in this list."));

            databases.Heading("Windows Hello");
            databases.Text(FerryText.T("Face, fingerprint or PIN replace entering the master key. One confirmation is enough for all databases that are unlocked together."));
            databases.Text(HelloVault.Available
                ? FerryText.T("Only turn this on if no other plugin handles Windows Hello, such as KeePassWinHello, WinHelloUnlock or KeePassQuickUnlock.")
                : FerryText.T("Windows Hello is not available on this device."));
            _passwordReminder = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 250 };
            foreach (int days in UnlockList.ReminderDaysChoices)
                _passwordReminder.Items.Add(days == 0 ? FerryText.T("Never") : FerryText.T("After {0} days", days));
            _passwordReminder.SelectedIndex = Array.IndexOf(UnlockList.ReminderDaysChoices, UnlockList.ReminderDays);
            databases.Row(FerryText.T("Master password reminder:"), _passwordReminder);
            databases.Hint(FerryText.T("If you have only used Windows Hello for that long, KeePassFerry asks whether you want to enter the master password again, so that you do not forget it."));
            databases.Buttons(_databases.DeleteKeys);

            var updates = new Stack(tabUpdates, pageWidth);
            updates.Heading(FerryText.T("New versions"));
            updates.Hint(FerryText.T("If the browser extension needs a newer version of the plugin, it tells you in the browser. You can update there with one click."));
            var checkNow = new Button { Text = FerryText.T("Check now") };
            checkNow.Click += delegate { _plugin.OnCheckForUpdates(this, EventArgs.Empty); };
            updates.Buttons(checkNow);

            updates.Heading(FerryText.T("Prereleases"));
            _prerelease = updates.CheckBox(FerryText.T("Use the extension \"KeePassFerry Prerelease\""));
            _prerelease.Checked = FerryUpdater.Prerelease;
            updates.Hint(FerryText.T("For testers: this extension receives new versions before the release and tells you when it needs a newer plugin. The regular extension pauses meanwhile."));
            updates.SubText(FerryText.T("Install \"KeePassFerry Prerelease\":"));
            updates.SubLinks(
                Link("Microsoft Edge", PrereleaseExtension.OpenEdgeStore),
                Link("Google Chrome", PrereleaseExtension.OpenChromeStore));

            var addresses = new Stack(tabAddresses, pageWidth);
            addresses.Heading(FerryText.T("Address matching"));
            _accuracyDomain = new RadioButton { Text = FerryText.T("Domain"), AutoSize = true };
            _accuracyHostname = new RadioButton { Text = FerryText.T("Hostname"), AutoSize = true };
            _accuracyExact = new RadioButton { Text = FerryText.T("Exact"), AutoSize = true };
            addresses.Row(FerryText.T("Default for new entries:"), _accuracyDomain, _accuracyHostname, _accuracyExact);
            _accuracyDomain.Checked = MatchAccuracySettings.Default == MatchAccuracyMethod.Domain;
            _accuracyHostname.Checked = MatchAccuracySettings.Default == MatchAccuracyMethod.Hostname;
            _accuracyExact.Checked = MatchAccuracySettings.Default == MatchAccuracyMethod.Exact;
            addresses.Hint(FerryText.T("Domain: subdomains count too (login.example.com matches www.example.com). Hostname: the subdomain must match. Exact: the whole address must match."));
            addresses.Text(FerryText.T("Exceptions per domain (take priority over the entry's setting):"));
            _accuracyOverrides = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Height = 106
            };
            _accuracyOverrides.Columns.Add(FerryText.T("Domain"), 250);
            _accuracyOverrides.Columns.Add(FerryText.T("Accuracy"), 110);
            foreach (KeyValuePair<string, MatchAccuracyMethod> item in MatchAccuracySettings.CopyOverrides())
                AddOverrideRow(item.Key, item.Value);
            _accuracyOverrides.SelectedIndexChanged += delegate { UpdateOverrideButtons(); };
            _accuracyOverrides.DoubleClick += delegate { EditOverride(); };
            var overrideAdd = new Button { Text = FerryText.T("Add") };
            _overrideEdit = new Button { Text = FerryText.T("Edit"), Enabled = false };
            _overrideDelete = new Button { Text = FerryText.T("Remove"), Enabled = false };
            overrideAdd.Click += delegate { AddOverride(); };
            _overrideEdit.Click += delegate { EditOverride(); };
            _overrideDelete.Click += delegate { DeleteOverride(); };
            addresses.ListWithButtons(_accuracyOverrides, overrideAdd, _overrideEdit, _overrideDelete);
            addresses.Hint(FerryText.T("Applies to all databases on this PC. For a single entry, set the accuracy in the entry (KeePassFerry tab)."));

            addresses.Heading(FerryText.T("Paired browsers"));
            _clients = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Height = 96
            };
            _clients.Columns.Add(FerryText.T("Browser"), 210);
            _clients.Columns.Add(FerryText.T("Paired on"), 130);
            _clients.Columns.Add(FerryText.T("Last connected"), 130);
            _clients.SelectedIndexChanged += delegate
            {
                _rename.Enabled = _unpair.Enabled = _clients.SelectedItems.Count > 0;
            };
            _clients.DoubleClick += delegate { OnRename(); };
            addresses.Full(_clients);
            _rename = new Button { Text = FerryText.T("Rename"), Enabled = false };
            _rename.Click += delegate { OnRename(); };
            _unpair = new Button { Text = FerryText.T("Remove pairing"), Enabled = false };
            _unpair.Click += OnUnpair;
            addresses.Buttons(_rename, _unpair);
            addresses.Hint(FerryText.T("After removing, the browser has to pair again and confirm the verification code."));

            // Höhe nach dem längsten Reiter, dazu Kopfzeile der Reiter und Rand
            tabs.Height = Math.Max(Math.Max(general.Bottom, addresses.Bottom), Math.Max(databases.Bottom, updates.Bottom)) + 34;

            int footer = tabs.Bottom + 12;
            var version = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Text = "KeePassFerry " + FerryUpdater.InstalledVersion };
            var cancel = new Button
            {
                Text = FerryText.T("Cancel"),
                DialogResult = DialogResult.Cancel,
                Location = new Point(width - 12 - 88, footer),
                Size = new Size(88, 28)
            };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(cancel.Left - 6 - 88, footer), Size = new Size(88, 28) };
            ok.Click += OnOk;

            Controls.AddRange(new Control[] { _banner, tabs, version, ok, cancel });
            version.Location = new Point(12, footer + (28 - version.PreferredHeight) / 2);
            ClientSize = new Size(width, footer + 28 + 12);
            AcceptButton = ok;
            CancelButton = cancel;
            ShowPairedClients();
            FormScaling.Apply(this, _accuracyOverrides, _clients, _databases.List);
        }

        private static bool IsLoaded(string assembly)
        {
            foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                if (string.Equals(a.GetName().Name, assembly, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static LinkLabel Link(string text, Action open)
        {
            var link = new LinkLabel { Text = text, AutoSize = true };
            link.LinkClicked += delegate { open(); };
            return link;
        }

        /// <summary>
        /// Baut eine Reiterseite von oben nach unten auf, wie die Einstellungen von Windows 11: fette Abschnittsüberschrift,
        /// darunter eingerückt die Einstellungen, graue Hinweise. Maße in Pixeln bei 96 dpi (FormScaling skaliert danach).
        /// </summary>
        private sealed class Stack
        {
            private const int Margin = 12;
            private const int Indent = 24;
            // Breite der Beschriftungen vor den Steuerelementen; wächst mit der längsten
            private int _labelColumn = 170;
            private readonly List<Control> _rowControls = new List<Control>();
            private static readonly Font NormalFont = new Font("Segoe UI", 9F);
            private static readonly Font HeadingFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            private readonly Control _page;
            private readonly int _width;
            private int _y = 10;
            private bool _first = true;

            public Stack(Control page, int width)
            {
                _page = page;
                _width = width;
            }

            public int Bottom { get { return _y; } }

            private int ContentWidth { get { return _width - Indent - Margin; } }

            public void Heading(string text)
            {
                if (!_first) _y += 14;
                _first = false;
                _page.Controls.Add(new Label { Text = text, AutoSize = true, Font = HeadingFont, Location = new Point(Margin, _y) });
                _y += FormScaling.TextHeight(text, HeadingFont, _width) + 6;
            }

            public CheckBox CheckBox(string text)
            {
                int height = Math.Max(19, FormScaling.TextHeight(text, NormalFont, ContentWidth - 20) + 4);
                var box = new CheckBox { Text = text, Location = new Point(Indent, _y), Size = new Size(ContentWidth, height) };
                _page.Controls.Add(box);
                _y += height + 3;
                return box;
            }

            private Label WrappedLabel(string text, Color color, int left, int width)
            {
                int height = FormScaling.TextHeight(text, NormalFont, width);
                var label = new Label { AutoSize = false, Text = text, ForeColor = color, Location = new Point(left, _y), Size = new Size(width, height) };
                _page.Controls.Add(label);
                _y += height + 6;
                return label;
            }

            // Gehört zur Einstellung darüber (wie Hint eingerückt): Beschriftung und Steuerelement
            public Label SubText(string text)
            {
                return WrappedLabel(text, SystemColors.ControlText, Indent + 18, ContentWidth - 18);
            }

            public void SubFull(Control control)
            {
                control.Location = new Point(Indent + 18, _y);
                control.Width = ContentWidth - 18;
                _page.Controls.Add(control);
                _y += control.Height + 6;
            }

            // Links nebeneinander, eingerückt wie SubText
            public void SubLinks(params LinkLabel[] links)
            {
                int x = Indent + 18;
                foreach (LinkLabel link in links)
                {
                    link.Location = new Point(x, _y);
                    _page.Controls.Add(link);
                    x += link.PreferredSize.Width + 16;
                }
                _y += 22;
            }

            // Hinweis zur Einstellung darüber: unter deren Text eingerückt
            public void Hint(string text)
            {
                WrappedLabel(text, SystemColors.GrayText, Indent + 18, ContentWidth - 18);
            }

            public void Text(string text)
            {
                WrappedLabel(text, SystemColors.ControlText, Indent, ContentWidth);
            }

            public void Row(string label, params Control[] controls)
            {
                _page.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(Indent, _y + 4) });
                int extra = FormScaling.TextWidth(label, NormalFont) + 12 - _labelColumn;
                if (extra > 0)
                {
                    _labelColumn += extra;
                    foreach (Control c in _rowControls) c.Left += extra;
                }
                int x = Indent + _labelColumn;
                int height = 23;
                foreach (Control c in controls)
                {
                    bool radio = c is RadioButton;
                    var combo = c as ComboBox;
                    if (combo != null)
                        foreach (object item in combo.Items)
                            combo.Width = Math.Max(combo.Width, FormScaling.TextWidth(item.ToString(), NormalFont) + 28);
                    _rowControls.Add(c);
                    c.Location = new Point(x, radio ? _y + 2 : _y);
                    _page.Controls.Add(c);
                    x += radio ? c.PreferredSize.Width + 16 : c.Width + 8;
                    height = Math.Max(height, c.Height);
                }
                _y += height + 8;
            }

            public void Full(Control control)
            {
                control.Location = new Point(Indent, _y);
                control.Width = ContentWidth;
                _page.Controls.Add(control);
                _y += control.Height + 6;
            }

            public void ListWithButtons(Control list, params Button[] buttons)
            {
                const int buttonWidth = 96;
                list.Location = new Point(Indent, _y);
                list.Width = ContentWidth - buttonWidth - 8;
                _page.Controls.Add(list);
                int y = _y;
                foreach (Button b in buttons)
                {
                    b.Location = new Point(list.Right + 8, y);
                    b.Size = new Size(buttonWidth, 28);
                    _page.Controls.Add(b);
                    y += 34;
                }
                _y = Math.Max(list.Bottom, y) + 6;
            }

            public void Buttons(params Button[] buttons)
            {
                int x = Indent;
                foreach (Button b in buttons)
                {
                    b.Location = new Point(x, _y);
                    b.Size = new Size(Math.Max(32, FormScaling.TextWidth(b.Text, NormalFont) + 20), 28);
                    _page.Controls.Add(b);
                    x = b.Right + 6;
                }
                _y += 28 + 6;
            }
        }

        private sealed class RenameForm : Form
        {
            private readonly TextBox _text;

            public string NewName { get { return FerryIdentity.CleanClientName(_text.Text); } }

            public RenameForm(string current)
            {
                Text = FerryText.T("Rename pairing");
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                AutoScaleMode = AutoScaleMode.None;
                ClientSize = new Size(380, 112);
                Font = new Font("Segoe UI", 9F);
                var label = new Label
                {
                    AutoSize = false,
                    Location = new Point(12, 12),
                    Size = new Size(356, 22),
                    Text = FerryText.T("Name of this pairing (e.g. Chrome laptop):")
                };
                _text = new TextBox { Location = new Point(12, 36), Width = 356, MaxLength = 80, Text = current };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(186, 72), Size = new Size(88, 28) };
                var cancel = new Button
                {
                    Text = FerryText.T("Cancel"),
                    DialogResult = DialogResult.Cancel,
                    Location = new Point(280, 72),
                    Size = new Size(88, 28)
                };
                _text.TextChanged += delegate { ok.Enabled = NewName.Length > 0; };
                Controls.AddRange(new Control[] { label, _text, ok, cancel });
                AcceptButton = ok;
                CancelButton = cancel;
                FormScaling.Apply(this);
            }
        }

        private sealed class HibpDbItem
        {
            public PwDatabase Db;
            public string Label;
            public bool ReadOnly;
            public override string ToString() { return Label; }
        }

        // Stand der Prüfung beim Öffnen des Dialogs (Anzahlen, letzte Prüfung, Verbindungsproblem)
        private string HibpProgressText()
        {
            HibpChecker hibp = _plugin.Hibp;
            if (hibp == null || !hibp.Enabled) return "";
            int total, done, leaked;
            bool running;
            DateTime lastPass, lastFailure;
            try
            {
                hibp.Progress(out total, out done, out leaked, out running, out lastPass, out lastFailure);
            }
            catch (InvalidOperationException)
            {
                return "";
            }
            if (total == 0) return "";
            string text = FerryText.T("Checked: {0} of {1}", done, total);
            if (leaked > 0) text += FerryText.T(" · {0} in data breaches", leaked);
            if (lastPass > DateTime.MinValue)
                text += FerryText.T(" · last checked: ") + lastPass.ToLocalTime().ToString("g");
            if (lastFailure > lastPass)
                text += Environment.NewLine + FerryText.T("No connection to \"Have I Been Pwned\", retrying automatically.");
            return text;
        }

        private static string AccuracyText(MatchAccuracyMethod method)
        {
            return FerryText.T(method == MatchAccuracyMethod.Exact ? "Exact" : method == MatchAccuracyMethod.Hostname ? "Hostname" : "Domain");
        }

        private void AddOverrideRow(string domain, MatchAccuracyMethod method)
        {
            _accuracyOverrides.Items.Add(new ListViewItem(new[] { domain, AccuracyText(method) }) { Tag = method });
        }

        private void UpdateOverrideButtons()
        {
            bool selected = _accuracyOverrides.SelectedItems.Count > 0;
            _overrideEdit.Enabled = selected;
            _overrideDelete.Enabled = selected;
        }

        private List<string> OverrideDomains(ListViewItem except)
        {
            var domains = new List<string>();
            foreach (ListViewItem item in _accuracyOverrides.Items)
                if (item != except) domains.Add(item.Text);
            return domains;
        }

        private void AddOverride()
        {
            using (var form = new FerryMAMOverrideForm(null, null, OverrideDomains(null)))
                if (form.ShowDialog(this) == DialogResult.OK) AddOverrideRow(form.Domain, form.MAM);
        }

        private void EditOverride()
        {
            if (_accuracyOverrides.SelectedItems.Count == 0) return;
            ListViewItem item = _accuracyOverrides.SelectedItems[0];
            using (var form = new FerryMAMOverrideForm(item.Text, (MatchAccuracyMethod)item.Tag, OverrideDomains(item)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                _accuracyOverrides.Items.Remove(item);
                AddOverrideRow(form.Domain, form.MAM);
            }
            UpdateOverrideButtons();
        }

        private void DeleteOverride()
        {
            if (_accuracyOverrides.SelectedItems.Count == 0) return;
            _accuracyOverrides.Items.Remove(_accuracyOverrides.SelectedItems[0]);
            UpdateOverrideButtons();
        }

        private void ShowPairedClients()
        {
            _clients.Items.Clear();
            foreach (FerryIdentity.PairedClient client in _plugin.FerryIdentity.PairedClients())
            {
                string name = string.IsNullOrEmpty(client.Name) ? client.Id : client.Name;
                string pairedAt = client.PairedAt.HasValue ? client.PairedAt.Value.ToString("g") : "";
                // Vor Plugin 1.0.19 gekoppelt und seitdem nicht verbunden: kein Datum
                string lastSeen = client.LastSeen.HasValue ? client.LastSeen.Value.ToString("d") : "–";
                var item = new ListViewItem(new[] { name, pairedAt, lastSeen }) { Tag = client.Id };
                _clients.Items.Add(item);
            }
            _rename.Enabled = _unpair.Enabled = false;
        }

        private void OnRename()
        {
            if (_clients.SelectedItems.Count == 0) return;
            var clientId = (string)_clients.SelectedItems[0].Tag;
            using (var form = new RenameForm(_clients.SelectedItems[0].Text))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                _plugin.FerryIdentity.RenameClient(clientId, form.NewName);
            }
            _host.MainWindow.Invoke((MethodInvoker)delegate { _host.MainWindow.SaveConfig(); });
            ShowPairedClients();
        }

        private void OnUnpair(object sender, EventArgs e)
        {
            if (_clients.SelectedItems.Count == 0) return;
            var clientId = (string)_clients.SelectedItems[0].Tag;
            string name = _clients.SelectedItems[0].Text;
            if (MessageBox.Show(this,
                    FerryText.T("Remove the pairing with \"{0}\"?", name),
                    "KeePassFerry", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _plugin.FerryIdentity.RemoveClient(clientId);
            // Bestehende Verbindung dieses Browsers trennen; beim nächsten Verbinden wird neu gekoppelt
            foreach (FerryClientConnection connection in _plugin.GetConnectedRPCClients())
            {
                var channel = connection.Transport as SecureChannel;
                if (channel != null && channel.ClientId == clientId)
                    connection.Transport.Close();
            }
            _host.MainWindow.Invoke((MethodInvoker)delegate { _host.MainWindow.SaveConfig(); });
            ShowPairedClients();
        }

        private void OnOk(object sender, EventArgs e)
        {
            // Windows Hello nicht bestätigt: Fenster offen lassen, noch nichts gespeichert
            if (!_plugin.DatabaseUnlock.Apply(this, _databases.Items))
            {
                DialogResult = DialogResult.None;
                return;
            }
            UnlockList.ReminderDays = UnlockList.ReminderDaysChoices[Math.Max(0, _passwordReminder.SelectedIndex)];
            _host.CustomConfig.SetBool(KeyEditNewEntries, _editNewEntries.Checked);
            bool prereleaseChanged = _prerelease.Checked != FerryUpdater.Prerelease;
            if (prereleaseChanged) _host.CustomConfig.SetBool(FerryUpdater.PrereleaseConfigKey, _prerelease.Checked);
            if (_plugin.Hibp != null && _plugin.Hibp.Enabled != _hibp.Checked) _plugin.Hibp.Enabled = _hibp.Checked;
            if (_plugin.Hibp != null)
                for (int i = 0; i < _hibpDbs.Items.Count; i++)
                {
                    var item = (HibpDbItem)_hibpDbs.Items[i];
                    if (!item.ReadOnly && item.Db.IsOpen) _plugin.Hibp.SetDatabaseEnabled(item.Db, _hibpDbs.GetItemChecked(i));
                }
            _host.CustomConfig.SetBool(FerryService.HideExpiredConfigKey, _expiryMode.SelectedIndex == 1);
            _host.CustomConfig.SetLong(FerryService.ExpiryWarnDaysConfigKey, FerryService.ExpiryWarnDaysChoices[Math.Max(0, _expiryWarn.SelectedIndex)]);
            var overrides = new Dictionary<string, MatchAccuracyMethod>();
            foreach (ListViewItem item in _accuracyOverrides.Items) overrides[item.Text] = (MatchAccuracyMethod)item.Tag;
            MatchAccuracySettings.Save(
                _accuracyExact.Checked ? MatchAccuracyMethod.Exact : _accuracyHostname.Checked ? MatchAccuracyMethod.Hostname : MatchAccuracyMethod.Domain,
                overrides);
            _host.MainWindow.Invoke((MethodInvoker)delegate { _host.MainWindow.SaveConfig(); });
            if (prereleaseChanged)
            {
                // Andere Erweiterung zuständig: Verbindungen trennen, beim Neuverbinden entscheidet der Kanal
                foreach (FerryClientConnection connection in _plugin.GetConnectedRPCClients()) connection.Transport.Close();
            }
            // Verbundene Browser laden Einträge und Vorwarnung neu
            _plugin.SignalAllManagedRPCClients(KeePassFerry.Models.DataExchange.Signal.DATABASE_SELECTED);
        }

        protected override void OnLoad(EventArgs e)
        {
            GlobalWindowManager.AddWindow(this);
            BannerFactory.CreateBannerEx(this, _banner, Resources.FerryIcon64, FerryText.T("Options"),
                FerryText.T("Applies in KeePass and to all browsers. Website settings are in the extension."));
            // Neue Kopplung bzw. Verbindung, während das Fenster offen ist: Liste sofort aktualisieren
            _plugin.FerryIdentity.ClientsChanged += OnClientsChanged;
            base.OnLoad(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _plugin.FerryIdentity.ClientsChanged -= OnClientsChanged;
            GlobalWindowManager.RemoveWindow(this);
            base.OnFormClosed(e);
        }

        private void OnClientsChanged(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (!IsDisposed) ShowPairedClients();
                });
            }
            catch (InvalidOperationException)
            {
                // Fenster wird gerade geschlossen
            }
        }
    }
}
