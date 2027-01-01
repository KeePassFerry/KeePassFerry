using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using KeePass.Plugins;
using KeePass.UI;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// Reiter „Datenbanken“ der Optionen: Liste der Datenbanken, die gemeinsam entsperrt werden, mit Kästchen für
    /// „Automatisch entsperren“ und „Windows Hello“. Änderungen gelten erst mit OK (Items), nur „Schlüssel löschen“ sofort.
    /// </summary>
    internal sealed class DatabasesPage
    {
        private const int AutoUnlockColumn = 2;
        private const int HelloColumn = 3;

        private readonly IPluginHost _host;
        private readonly Form _form;
        private readonly bool _helloAvailable = HelloVault.Available;

        internal readonly ListView List;
        internal readonly Button Add;
        internal readonly Button Remove;
        internal readonly Button Up;
        internal readonly Button Down;
        internal readonly Button DeleteKeys;

        internal DatabasesPage(Form form, IPluginHost host)
        {
            _form = form;
            _host = host;
            List = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                ShowItemToolTips = true,
                OwnerDraw = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Height = 118
            };
            List.Columns.Add(FerryText.T("Database"));
            List.Columns.Add(FerryText.T("Location"));
            List.Columns.Add(FerryText.T("Unlock automatically"), 0, HorizontalAlignment.Center);
            List.Columns.Add("Windows Hello", 0, HorizontalAlignment.Center);
            List.DrawColumnHeader += (s, e) => e.DrawDefault = true;
            List.DrawSubItem += DrawCell;
            List.GotFocus += delegate { List.Invalidate(); };
            List.LostFocus += delegate { List.Invalidate(); };
            List.SelectedIndexChanged += delegate { UpdateButtons(); };
            List.MouseClick += OnMouseClick;
            List.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Space || Selected == null) return;
                e.Handled = true;
                Selected.AutoUnlock = !Selected.AutoUnlock;
                List.Invalidate();
            };

            Add = new Button { Text = FerryText.T("Add...") };
            Add.Click += delegate { OnAdd(); };
            Remove = new Button { Text = FerryText.T("Remove from list") };
            Remove.Click += delegate { OnRemove(); };
            Up = new Button { Text = "▲", AccessibleName = FerryText.T("Move up") };
            Up.Click += delegate { Move(-1); };
            Down = new Button { Text = "▼", AccessibleName = FerryText.T("Move down") };
            Down.Click += delegate { Move(1); };
            DeleteKeys = new Button { Text = FerryText.T("Delete keys...") };
            DeleteKeys.Click += delegate { OnDeleteKeys(); };
            var tips = new ToolTip();
            tips.SetToolTip(Up, Up.AccessibleName);
            tips.SetToolTip(Down, Down.AccessibleName);
            form.Disposed += delegate { tips.Dispose(); };

            foreach (UnlockDatabase d in UnlockList.All) AddRow(d.Clone());
            UpdateButtons();
        }

        /// <summary>Spaltenbreiten bei 96 dpi: Kästchenspalten so breit wie ihre Überschrift, der Ort bekommt den Rest</summary>
        internal void FitColumns()
        {
            Func<int, int> header = i => FormScaling.TextWidth(List.Columns[i].Text, _form.Font) + 14;
            int rest = List.Width - SystemInformation.VerticalScrollBarWidth - 6;
            for (int i = AutoUnlockColumn; i <= HelloColumn; i++)
            {
                List.Columns[i].Width = header(i);
                rest -= List.Columns[i].Width;
            }
            List.Columns[0].Width = Math.Max(header(0), rest / 2);
            List.Columns[1].Width = Math.Max(header(1), rest - List.Columns[0].Width);
        }

        internal List<UnlockDatabase> Items
        {
            get { return List.Items.Cast<ListViewItem>().Select(i => (UnlockDatabase)i.Tag).ToList(); }
        }

        private UnlockDatabase Selected
        {
            get { return List.SelectedItems.Count > 0 ? (UnlockDatabase)List.SelectedItems[0].Tag : null; }
        }

        private ListViewItem AddRow(UnlockDatabase d)
        {
            var item = new ListViewItem(new[] { d.Name, d.Folder, "", "" }) { Tag = d, ToolTipText = d.Path };
            List.Items.Add(item);
            return item;
        }

        private void UpdateButtons()
        {
            int index = List.SelectedIndices.Count > 0 ? List.SelectedIndices[0] : -1;
            Remove.Enabled = index >= 0;
            Up.Enabled = index > 0;
            Down.Enabled = index >= 0 && index < List.Items.Count - 1;
            DeleteKeys.Enabled = UnlockList.All.Any(d => d.Hello);
        }

        private void DrawCell(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.ColumnIndex != AutoUnlockColumn && e.ColumnIndex != HelloColumn)
            {
                e.DrawDefault = true;
                return;
            }
            var d = (UnlockDatabase)e.Item.Tag;
            bool focused = e.Item.Selected && List.Focused;
            Color back = focused ? SystemColors.Highlight : e.Item.Selected ? SystemColors.Control : List.BackColor;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            bool on = e.ColumnIndex == HelloColumn ? d.Hello : d.AutoUnlock;
            if (e.ColumnIndex == HelloColumn && !on && !_helloAvailable)
            {
                TextRenderer.DrawText(e.Graphics, "–", List.Font, e.Bounds, focused ? SystemColors.HighlightText : List.ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                return;
            }
            CheckBoxState state = on ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;
            Size size = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
            CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(e.Bounds.Left + (e.Bounds.Width - size.Width) / 2,
                e.Bounds.Top + (e.Bounds.Height - size.Height) / 2), state);
        }

        private void OnMouseClick(object sender, MouseEventArgs e)
        {
            ListViewHitTestInfo hit = List.HitTest(e.Location);
            if (e.Button != MouseButtons.Left || hit.Item == null || hit.SubItem == null) return;
            var d = (UnlockDatabase)hit.Item.Tag;
            int column = hit.Item.SubItems.IndexOf(hit.SubItem);
            if (column == AutoUnlockColumn) d.AutoUnlock = !d.AutoUnlock;
            else if (column == HelloColumn && (d.Hello || _helloAvailable)) d.Hello = !d.Hello;
            else return;
            List.Invalidate();
        }

        private void OnAdd()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = FerryText.T("Add databases"),
                Filter = FerryText.T("KeePass databases") + " (*.kdbx)|*.kdbx|" + FerryText.T("All files") + " (*.*)|*.*",
                Multiselect = true
            })
            {
                // geöffnete Datenbank vorschlagen, die noch nicht in der Liste steht
                string open = OpenDatabases().FirstOrDefault(p => !UnlockList.BelongsToKeeLiveSync(p) && !Items.Any(d => UnlockList.Same(d.Path, p)));
                if (open != null)
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(open);
                    dialog.FileName = Path.GetFileName(open);
                }
                if (dialog.ShowDialog(_form) != DialogResult.OK) return;
                if (dialog.FileNames.Any(UnlockList.BelongsToKeeLiveSync))
                    MessageBox.Show(_form, FerryText.T("KeeLiveSync already unlocks this database. It is not added here."), "KeePassFerry",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                foreach (string path in dialog.FileNames.Where(p => !UnlockList.BelongsToKeeLiveSync(p)))
                {
                    ListViewItem item = List.Items.Cast<ListViewItem>().FirstOrDefault(i => UnlockList.Same(((UnlockDatabase)i.Tag).Path, path))
                        ?? AddRow(new UnlockDatabase(path) { AutoUnlock = true });
                    item.Selected = true;
                    item.EnsureVisible();
                }
            }
            List.Focus();
            UpdateButtons();
        }

        private IEnumerable<string> OpenDatabases()
        {
            return _host.MainWindow.DocumentManager.Documents
                .Where(d => d.Database != null && d.Database.IsOpen && d.Database.IOConnectionInfo != null)
                .Select(d => d.Database.IOConnectionInfo.Path).Where(File.Exists);
        }

        private void OnRemove()
        {
            if (List.SelectedIndices.Count == 0) return;
            int index = List.SelectedIndices[0];
            List.Items.RemoveAt(index);
            if (List.Items.Count > 0) List.Items[Math.Min(index, List.Items.Count - 1)].Selected = true;
            UpdateButtons();
        }

        private void Move(int delta)
        {
            if (List.SelectedIndices.Count == 0) return;
            int index = List.SelectedIndices[0];
            if (index + delta < 0 || index + delta >= List.Items.Count) return;
            ListViewItem item = List.Items[index];
            List.Items.RemoveAt(index);
            List.Items.Insert(index + delta, item);
            item.Selected = true;
            item.Focused = true;
            UpdateButtons();
        }

        private void OnDeleteKeys()
        {
            if (MessageBox.Show(_form,
                    FerryText.T("Delete all keys stored for Windows Hello? You then unlock the databases with the master key again."),
                    "KeePassFerry", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            HelloVault.RemoveAll();
            List<UnlockDatabase> saved = UnlockList.All;
            foreach (UnlockDatabase d in saved.Concat(Items))
            {
                d.Hello = false;
                d.KeyChanged = d.PasswordTyped = DateTime.MinValue;
            }
            UnlockList.Save(saved);
            _host.MainWindow.SaveConfig();
            List.Invalidate();
            UpdateButtons();
        }
    }
}
