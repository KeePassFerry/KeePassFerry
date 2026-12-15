using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Jayrock.Json.Conversion;
using KeePass.Forms;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Security;
using KeePassFerry.Models;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;

namespace KeePassFerry.Forms
{
    /// <summary>
    /// We read and write to the GUI in the Advanced tab of the standard entry editing dialog. This allows us to cancel and commit changes when the user presses OK or cancel.
    /// </summary>
    public partial class FerryEntryUserControl : UserControl
    {
        private PwEntry _entry;
        private KeePassFerryExt FerryPlugin;
        private PwEntryForm _pwEntryForm;
        private ProtectedStringDictionary _strings;
        private StringDictionaryEx _cd;
        private EntryConfigv2 _conf;

        // Angezeigte Werte (übersetzt); Anzeige und Auswertung verwenden dieselben Texte
        private static readonly string TDefault = FerryText.L("Default");
        private static readonly string TNever = FerryText.L("Never");
        private static readonly string TAlways = FerryText.L("Always");
        private static readonly string TNormal = FerryText.L("Normal");
        private static readonly string TRegEx = FerryText.L("RegEx");
        private static readonly string TMatch = FerryText.L("Match");
        private static readonly string TBlock = FerryText.L("Block");
        private static readonly string TUserName = FerryText.L("KeePass username");
        private static readonly string TPassword = FerryText.L("KeePass password");
        private static readonly string TEnabled = FerryText.L("Enabled");
        private static readonly string TDisabled = FerryText.L("Disabled");

        public FerryEntryUserControl(KeePassFerryExt keePassRPCPlugin, PwEntry entry,
            CustomListViewEx advancedListView, PwEntryForm pwEntryForm, ProtectedStringDictionary strings, StringDictionaryEx customData)
        {
            FerryPlugin = keePassRPCPlugin;
            _entry = entry;
            InitializeComponent();
            FerryText.Localize(this);
            _pwEntryForm = pwEntryForm;
            _strings = strings;
            _cd = customData;
            _conf = entry.GetFerryConfigNormalised(strings, MatchAccuracySettings.Default);
            // Datenleck-Prüfung für diesen Eintrag (Ausnahme im Feld wie HIBP Offline Check; gilt mit dem Speichern)
            _checkHibp = new CheckBox { AutoSize = true, Text = FerryText.T("Passwort auf Datenlecks prüfen", "Check password for data breaches") };
            tabPage1.Controls.Add(_checkHibp);
            _blockedNote = new Label { AutoSize = true, Visible = false, ForeColor = SystemColors.GrayText };
            tabPage1.Controls.Add(_blockedNote);
            // Gesperrte übergeordnete Gruppe: eigene Einstellung bleibt sichtbar, gilt aber erst wieder, wenn die Gruppe frei ist
            PwGroup blocking = BrowserAccess.BlockingGroup(_entry.ParentGroup);
            if (blocking != null)
            {
                _blockedNote.Text = FerryText.T(
                    "Zugriff verweigert durch übergeordnete Gruppe „" + blocking.Name + "“. Die Einstellung dieses Eintrags bleibt erhalten und wird wieder wirksam, sobald der Zugriff für „" + blocking.Name + "“ zugelassen ist.",
                    "Access denied by parent group \"" + blocking.Name + "\". The setting of this entry is kept and takes effect again once access is allowed for \"" + blocking.Name + "\".");
                _blockedNote.Visible = true;
                _blockedByGroup = true;
            }
        }

        private readonly CheckBox _checkHibp;
        private readonly Label _blockedNote;
        private readonly bool _blockedByGroup;

        // Erst nach dem Laden schreiben: Beim Füllen der Steuerelemente lösen deren Ereignisse aus, ohne dass der
        // Benutzer etwas geändert hat (sonst bekäme jeder geöffnete Eintrag eigene Einstellungen)
        private bool _loaded;

        private void UpdateFerryConfig(EntryConfigv2 conf)
        {
            if (!_loaded) return;
            EntryConfigv2 defaultConf = (new EntryConfigv1(MatchAccuracySettings.Default)).ConvertToV2(new GuidService());
            
            // Standard-Einstellungen nur speichern, wenn der Eintrag schon welche hat
            if (!conf.Equals(defaultConf) || _entry.HasFerryConfig(_cd))
            {
                _cd.Set(Extensions.EntryConfigKey, JsonConvert.ExportToString(conf));
            }
        }
        
        private void checkBoxOfferInBrowser_CheckedChanged(object sender, EventArgs e)
        {
            if (!checkBoxOfferInBrowser.Checked)
            {
                var list = _conf.MatcherConfigs.ToList();
                if (list.All(emc => emc.MatcherType != EntryMatcherType.Hide))
                {
                    list.Add(new EntryMatcherConfig { MatcherType = EntryMatcherType.Hide });
                }
                _conf.MatcherConfigs = list.ToArray();
                groupBox1.Enabled = false;
                groupBox2.Enabled = false;
                groupBox3.Enabled = false;
                groupBox4.Enabled = false;
                labelRealm.Enabled = false;
                textBoxRealm.Enabled = false;
            }
            else
            {
                var list = _conf.MatcherConfigs.ToList();
                list.RemoveAll(emc => emc.MatcherType == EntryMatcherType.Hide);
                _conf.MatcherConfigs = list.ToArray();
                groupBox1.Enabled = true;
                groupBox2.Enabled = true;
                groupBox3.Enabled = true;
                groupBox4.Enabled = true;
                labelRealm.Enabled = true;
                textBoxRealm.Enabled = true;
            }
            UpdateFerryConfig(_conf);
        }

        private void FerryEntryUserControl_Load(object sender, EventArgs e)
        {
            ArrangeForTranslatedTexts();
            if (_conf == null)
                return;

            // Schlanke Oberfläche: Realm nur bei Einträgen für Browser-Anmeldefenster; Formularfelder nur, wenn der
            // Eintrag mehr als Benutzername und Passwort hat
            labelRealm.Visible = textBoxRealm.Visible = !string.IsNullOrEmpty(_conf.HttpRealm);
            // Genauigkeit der Adresse für diesen Eintrag (Issue #39): nur die drei Wahlknöpfe, ohne die Erklärtexte.
            // Eine Ausnahme für die Domain in den KeePassFerry-Optionen geht weiter vor (GetMatchAccuracyMethod).
            label2.Visible = label5.Visible = false;
            int rowGap = radioButton2.Top - radioButton1.Top;
            radioButton1.Top = label5.Top + 2;
            radioButton2.Top = radioButton1.Top + rowGap;
            radioButton3.Top = radioButton2.Top + rowGap;
            groupBox4.Height = radioButton3.Bottom + radioButton1.Top / 2;
            // Zusätzliche URLs rücken darunter und nutzen den Rest des Reiters
            int urlTop = groupBox4.Bottom + groupBox4.Top;
            int urlGrow = (groupBox3.Top - urlTop) + (tabPage2.ClientSize.Height - groupBox3.Bottom - groupBox4.Top);
            groupBox3.Top = urlTop;
            if (urlGrow > 0)
            {
                groupBox3.Height += urlGrow;
                listView1.Height += urlGrow;
            }
            if (_conf.Fields == null || _conf.Fields.Length <= 2) tabControl1.TabPages.Remove(tabPage3);

            checkBoxOfferInBrowser.CheckedChanged += checkBoxOfferInBrowser_CheckedChanged;

            // Datenleck-Prüfung: an, außer der Eintrag ist ausgenommen; nur bedienbar, wenn die Prüfung für diese
            // Datenbank eingeschaltet ist (sonst mit Hinweis, wo)
            _checkHibp.Checked = _strings.ReadSafe(HibpStatus.ColumnName).Trim() != HibpStatus.ExcludedText;
            PwDatabase activeDb = KeePass.Program.MainForm != null ? KeePass.Program.MainForm.ActiveDatabase : null;
            bool hibpOn = FerryPlugin != null && FerryPlugin.Hibp != null && FerryPlugin.Hibp.Enabled
                          && activeDb != null && FerryPlugin.Hibp.IsDatabaseEnabled(activeDb, false);
            _checkHibp.Enabled = hibpOn;
            if (!hibpOn)
                toolTipRealm.SetToolTip(_checkHibp, FerryText.T(
                    "Die Datenleck-Prüfung ist für diese Datenbank aus. Einschalten: Extras → KeePassFerry-Optionen.",
                    "Breach checking is off for this database. Turn it on in Tools → KeePassFerry options."));

            // Eigene Freigabe des Eintrags. Erst lesen, dann setzen: jedes Setzen löst den Handler aus, der _conf ändert.
            // „Checked“ zuerst auf true, damit das Abschalten die Bereiche sperrt
            bool hiddenItself = _conf.MatcherConfigs != null && _conf.MatcherConfigs.Any(emc => emc != null && emc.MatcherType == EntryMatcherType.Hide);
            checkBoxOfferInBrowser.Checked = true;
            if (hiddenItself) checkBoxOfferInBrowser.Checked = false;
            checkBoxOfferInBrowser.Enabled = !_blockedByGroup;
            var urlMc = _conf.MatcherConfigs != null ? _conf.MatcherConfigs.FirstOrDefault(emc => emc != null && emc.MatcherType == EntryMatcherType.Url) : null;
            if (urlMc == null || urlMc.UrlMatchMethod == MatchAccuracyMethod.Exact)
            {
                // Shouldn't ever be null but just in case we come across bad data we make the most secure assumption even though it will most likely break some behaviours
                radioButton3.Checked = true;
            }
            else if (urlMc.UrlMatchMethod == MatchAccuracyMethod.Hostname)
            {
                radioButton2.Checked = true;
            }
            else
            {
                radioButton1.Checked = true;
            }
            RadioButton defaultRadioButton = null;
            switch (MatchAccuracySettings.Default)
            {
                case MatchAccuracyMethod.Exact: defaultRadioButton = radioButton3; break;
                case MatchAccuracyMethod.Hostname: defaultRadioButton = radioButton2; break;
                case MatchAccuracyMethod.Domain: defaultRadioButton = radioButton1; break;
            }

            if (defaultRadioButton != null)
            {
                toolTipRealm.SetToolTip(defaultRadioButton,
                    FerryText.L("This is the default behaviour for new entries. Change it in the KeePassFerry options."));
            }

            listNormalURLs = new List<string>();
            listNormalBlockedURLs = new List<string>();
            listRegExURLs = new List<string>();
            listRegExBlockedURLs = new List<string>();

            listNormalURLs.AddRange(Extensions.AllAdditionalUrls(_strings, _conf));
            if (_conf.BlockedUrls != null) listNormalBlockedURLs.AddRange(_conf.BlockedUrls);
            if (_conf.RegExUrls != null) listRegExURLs.AddRange(_conf.RegExUrls);
            if (_conf.RegExBlockedUrls != null) listRegExBlockedURLs.AddRange(_conf.RegExBlockedUrls);

            textBoxRealm.Text = _conf.HttpRealm;

            // Read the list of field objects and create ListViewItems for display to the user
            if (_conf.Fields != null)
            {
                foreach (Field field in _conf.Fields)
                    AddFieldListItem(FieldListItem(field));
            }

            ReadURLStrings();

            comboBoxAutoSubmit.Text = TDefault;
            comboBoxAutoFill.Text = TDefault;

            _currentAutomationBehaviour = _conf.Behaviour.GetValueOrDefault(EntryAutomationBehaviour.Default);
            changeBehaviourState(_currentAutomationBehaviour);

            comboBoxAutoSubmit.SelectedIndexChanged += comboBoxAutoSubmit_SelectedIndexChanged;
            comboBoxAutoFill.SelectedIndexChanged += comboBoxAutoFill_SelectedIndexChanged;            
            string realmTooltip = FerryText.L("Set this to the realm (what the \"site says\") in the HTTP authentication popup dialog box for a more accurate match");
            toolTipRealm.SetToolTip(textBoxRealm, realmTooltip);
            toolTipRealm.SetToolTip(labelRealm, realmTooltip);
            _loaded = true;
            // Reiter wird (wieder) angezeigt: Im Reiter "Erweitert" können Adressfelder und Stringfelder inzwischen
            // geändert worden sein
            VisibleChanged += delegate
            {
                if (!Visible) return;
                RefreshAdditionalUrlsFromStrings();
                RefreshFieldItems();
            };
            _pwEntryForm.EntrySaving += OnEntrySaving;
        }

        // Übersetzte Texte sind länger als die englischen Designer-Texte: Reiter "Allgemein" untereinander anordnen,
        // Knöpfe auf ihren Text verbreitern
        private void ArrangeForTranslatedTexts()
        {
            int margin = checkBoxOfferInBrowser.Height;
            int pageWidth = tabPage1.ClientSize.Width;
            checkBoxOfferInBrowser.Location = new Point(margin, margin);
            _blockedNote.Location = new Point(margin + margin, checkBoxOfferInBrowser.Bottom + margin / 4);
            _blockedNote.MaximumSize = new Size(pageWidth - 3 * margin, 0);
            int below = _blockedByGroup ? _blockedNote.Bottom : checkBoxOfferInBrowser.Bottom;
            _checkHibp.Location = new Point(margin, below + margin / 2);
            groupBox1.Location = new Point(margin, _checkHibp.Bottom + margin);
            groupBox1.Width = pageWidth - 2 * margin;
            FerryLayout.LabelColumn(margin, margin / 2, 0, label3, comboBoxAutoFill, label4, comboBoxAutoSubmit);
            textBoxRealm.Top = groupBox1.Bottom + margin;
            FerryLayout.LabelColumn(margin, margin / 2, pageWidth - margin, labelRealm, textBoxRealm);
            FerryLayout.WidenColumn(listView1, buttonURLAdd, buttonURLEdit, buttonURLDelete);
            FerryLayout.WidenRow(margin / 3, buttonFieldAdd, buttonFieldEdit, buttonFieldDelete);
        }

        private void textBoxRealm_TextChanged(object sender, EventArgs e)
        {
            string realm = ((TextBoxBase)sender).Text;

            if (!string.IsNullOrEmpty(realm))
                _conf.HttpRealm = realm;
            else
                _conf.HttpRealm = null;
            UpdateFerryConfig(_conf);
        }

        private void comboBoxAutoFill_SelectedIndexChanged(object sender, EventArgs e)
        {
            string fill = comboBoxAutoFill.Text;
            string submit = comboBoxAutoSubmit.Text;
            if (fill == TDefault)
                changeBehaviourState(submit == TNever ? EntryAutomationBehaviour.NeverAutoSubmit : EntryAutomationBehaviour.Default);
            else if (fill == TNever)
                changeBehaviourState(EntryAutomationBehaviour.NeverAutoFillNeverAutoSubmit);
            else if (fill == TAlways)
            {
                if (submit == TNever)
                    changeBehaviourState(EntryAutomationBehaviour.AlwaysAutoFillNeverAutoSubmit);
                else if (submit == TAlways)
                    changeBehaviourState(EntryAutomationBehaviour.AlwaysAutoFillAlwaysAutoSubmit);
                else
                    changeBehaviourState(EntryAutomationBehaviour.AlwaysAutoFill);
            }
        }

        private void comboBoxAutoSubmit_SelectedIndexChanged(object sender, EventArgs e)
        {
            string fill = comboBoxAutoFill.Text;
            string submit = comboBoxAutoSubmit.Text;
            if (submit == TDefault)
                changeBehaviourState(fill == TAlways ? EntryAutomationBehaviour.AlwaysAutoFill : EntryAutomationBehaviour.Default);
            else if (submit == TNever)
            {
                if (fill == TAlways)
                    changeBehaviourState(EntryAutomationBehaviour.AlwaysAutoFillNeverAutoSubmit);
                else if (fill == TNever)
                    changeBehaviourState(EntryAutomationBehaviour.NeverAutoFillNeverAutoSubmit);
                else
                    changeBehaviourState(EntryAutomationBehaviour.NeverAutoSubmit);
            }
            else if (submit == TAlways)
                changeBehaviourState(EntryAutomationBehaviour.AlwaysAutoFillAlwaysAutoSubmit);
        }

        private EntryAutomationBehaviour _currentAutomationBehaviour = EntryAutomationBehaviour.Default;

        private void changeBehaviourState(EntryAutomationBehaviour behav)
        {
            switch (behav)
            {
                case EntryAutomationBehaviour.AlwaysAutoFill:
                    _conf.Behaviour = EntryAutomationBehaviour.AlwaysAutoFill;
                    comboBoxAutoFill.Text = TAlways;
                    comboBoxAutoSubmit.Text = TDefault;
                    comboBoxAutoFill.Enabled = true;
                    comboBoxAutoSubmit.Enabled = true;
                    break;
                case EntryAutomationBehaviour.NeverAutoSubmit:
                    _conf.Behaviour = EntryAutomationBehaviour.NeverAutoSubmit;
                    comboBoxAutoFill.Text = TDefault;
                    comboBoxAutoSubmit.Text = TNever;
                    comboBoxAutoFill.Enabled = true;
                    comboBoxAutoSubmit.Enabled = true;
                    break;
                case EntryAutomationBehaviour.AlwaysAutoFillAlwaysAutoSubmit:
                    _conf.Behaviour = EntryAutomationBehaviour.AlwaysAutoFillAlwaysAutoSubmit;
                    comboBoxAutoSubmit.Text = TAlways;
                    comboBoxAutoFill.Text = TAlways;
                    comboBoxAutoFill.Enabled = false;
                    comboBoxAutoSubmit.Enabled = true;
                    break;
                case EntryAutomationBehaviour.NeverAutoFillNeverAutoSubmit:
                    _conf.Behaviour = EntryAutomationBehaviour.NeverAutoFillNeverAutoSubmit;
                    comboBoxAutoFill.Text = TNever;
                    comboBoxAutoSubmit.Text = TNever;
                    comboBoxAutoSubmit.Enabled = false;
                    comboBoxAutoFill.Enabled = true;
                    break;
                case EntryAutomationBehaviour.AlwaysAutoFillNeverAutoSubmit:
                    _conf.Behaviour = EntryAutomationBehaviour.AlwaysAutoFillNeverAutoSubmit;
                    comboBoxAutoFill.Text = TAlways;
                    comboBoxAutoSubmit.Text = TNever;
                    comboBoxAutoSubmit.Enabled = true;
                    comboBoxAutoFill.Enabled = true;
                    break;
                case EntryAutomationBehaviour.Default:
                    _conf.Behaviour = null;
                    comboBoxAutoFill.Text = TDefault;
                    comboBoxAutoSubmit.Text = TDefault;
                    comboBoxAutoSubmit.Enabled = true;
                    comboBoxAutoFill.Enabled = true;
                    break;
            }
            UpdateFerryConfig(_conf);
            _currentAutomationBehaviour = behav;
        }

        private List<string> listNormalURLs = new List<string>();
        private List<string> listRegExURLs = new List<string>();
        private List<string> listNormalBlockedURLs = new List<string>();
        private List<string> listRegExBlockedURLs = new List<string>();

        private void buttonURLAdd_Click(object sender, EventArgs e)
        {
            List<string> all = new List<string>();
            for (int i = 0; i < listView1.Items.Count; ++i)
                all.Add(listView1.Items[i].Text);

            using (FerryURLForm kfurlf = new FerryURLForm(false, false, null, null, all))
            {
                if (kfurlf.ShowDialog() == DialogResult.OK)
                {
                    //UpdateEntryStrings(false, false);
                    //ResizeColumnHeaders();

                    if (kfurlf.Match && !kfurlf.RegEx)
                    {
                        listNormalURLs.Add(kfurlf.URL);
                        ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TNormal, TMatch });
                        AddURLListItem(lvi);
                    }
                    if (kfurlf.Block && !kfurlf.RegEx)
                    {
                        listNormalBlockedURLs.Add(kfurlf.URL);
                        ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TNormal, TBlock });
                        AddURLListItem(lvi);
                    }
                    if (kfurlf.Match && kfurlf.RegEx)
                    {
                        listRegExURLs.Add(kfurlf.URL);
                        ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TRegEx, TMatch });
                        AddURLListItem(lvi);
                    }
                    if (kfurlf.Block && kfurlf.RegEx)
                    {
                        listRegExBlockedURLs.Add(kfurlf.URL);
                        ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TRegEx, TBlock });
                        AddURLListItem(lvi);
                    }
                    UpdateURLStrings();
                }
            }
        }

        private void buttonURLEdit_Click(object sender, EventArgs e)
        {
            ListView.SelectedListViewItemCollection lvsicSel = listView1.SelectedItems;

            List<string> all = new List<string>();
            for (int i = 0; i < listView1.Items.Count; ++i)
                all.Add(listView1.Items[i].Text);
            
            for (int i = 0; i < lvsicSel.Count; ++i)
            {
                List<string> others = all.GetRange(0, all.Count);
                others.Remove(lvsicSel[i].Text);

                // find the current data
                using (FerryURLForm kfurlf = URLFormForEditing(lvsicSel, i, others))
                {
                    if (kfurlf.ShowDialog() == DialogResult.OK)
                    {
                        // remove the old URL data
                        if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TMatch)
                            listNormalURLs.Remove(lvsicSel[i].Text);
                        else if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TBlock)
                            listNormalBlockedURLs.Remove(lvsicSel[i].Text);
                        else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TMatch)
                            listRegExURLs.Remove(lvsicSel[i].Text);
                        else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TBlock)
                            listRegExBlockedURLs.Remove(lvsicSel[i].Text);
                        RemoveURLListItem(lvsicSel[i]);

                        //UpdateEntryStrings(false, false);
                        //ResizeColumnHeaders();

                        if (kfurlf.Match && !kfurlf.RegEx)
                        {
                            listNormalURLs.Add(kfurlf.URL);
                            ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TNormal, TMatch });
                            AddURLListItem(lvi);
                        }
                        if (kfurlf.Block && !kfurlf.RegEx)
                        {
                            listNormalBlockedURLs.Add(kfurlf.URL);
                            ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TNormal, TBlock });
                            AddURLListItem(lvi);
                        }
                        if (kfurlf.Match && kfurlf.RegEx)
                        {
                            listRegExURLs.Add(kfurlf.URL);
                            ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TRegEx, TMatch });
                            AddURLListItem(lvi);
                        }
                        if (kfurlf.Block && kfurlf.RegEx)
                        {
                            listRegExBlockedURLs.Add(kfurlf.URL);
                            ListViewItem lvi = new ListViewItem(new[] { kfurlf.URL, TRegEx, TBlock });
                            AddURLListItem(lvi);
                        }
                        UpdateURLStrings();
                    }
                }
            }
        }

        private static FerryURLForm URLFormForEditing(ListView.SelectedListViewItemCollection lvsicSel, int i, List<string> others)
        {
            FerryURLForm kfurlf = null;
            if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TMatch)
                kfurlf = new FerryURLForm(true, false, null, lvsicSel[i].Text, others);
            else if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TBlock)
                kfurlf = new FerryURLForm(false, true, null, lvsicSel[i].Text, others);
            else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TMatch)
                kfurlf = new FerryURLForm(true, false, lvsicSel[i].Text, null, others);
            else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TBlock)
                kfurlf = new FerryURLForm(false, true, lvsicSel[i].Text, null, others);
            return kfurlf;
        }

        private void buttonURLDelete_Click(object sender, EventArgs e)
        {
            ListView.SelectedListViewItemCollection lvsicSel = listView1.SelectedItems;
            for (int i = 0; i < lvsicSel.Count; ++i)
            {
                if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TMatch)
                    listNormalURLs.Remove(lvsicSel[i].Text);
                else if (lvsicSel[i].SubItems[1].Text == TNormal && lvsicSel[i].SubItems[2].Text == TBlock)
                    listNormalBlockedURLs.Remove(lvsicSel[i].Text);
                else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TMatch)
                    listRegExURLs.Remove(lvsicSel[i].Text);
                else if (lvsicSel[i].SubItems[1].Text == TRegEx && lvsicSel[i].SubItems[2].Text == TBlock)
                    listRegExBlockedURLs.Remove(lvsicSel[i].Text);
                RemoveURLListItem(lvsicSel[i]);
            }

            UpdateURLStrings();
        }

        private void UpdateURLStrings()
        {
            // Zusätzliche Adressen in die Felder KP2A_URL_n des Eintrags (für andere KeePass-Programme lesbar);
            // die Liste "Erweitert" des Dialogs zeigt sie danach an
            if (_loaded)
            {
                _pwEntryForm.UpdateEntryStrings(true, false);
                if (Extensions.SetAdditionalUrls(_strings, listNormalURLs))
                    _pwEntryForm.UpdateEntryStrings(false, false);
                _conf.AltUrls = new string[0];
            }
            _conf.BlockedUrls = listNormalBlockedURLs.ToArray();
            _conf.RegExUrls = listRegExURLs.ToArray();
            _conf.RegExBlockedUrls = listRegExBlockedURLs.ToArray();
            UpdateFerryConfig(_conf);
        }


        private void UpdateFields()
        {
            List<Field> fields = new List<Field>();
            foreach (ListViewItem lvi in listView2.Items)
            {
                if (lvi.Tag != null)
                    fields.Add((Field)lvi.Tag);
            }
            _conf.Fields = fields.ToArray();
            UpdateFerryConfig(_conf);
        }
        

        private void RefreshAdditionalUrlsFromStrings()
        {
            if (!_loaded) return;
            List<string> current = Extensions.AllAdditionalUrls(_strings, _conf);
            if (current.Count == listNormalURLs.Count && !current.Except(listNormalURLs).Any()) return;
            listNormalURLs = current;
            listView1.Items.Clear();
            ReadURLStrings();
        }

        private void ReadURLStrings()
        {
            foreach (string url in listNormalURLs)
            {
                ListViewItem lvi = new ListViewItem(new[] { url, TNormal, TMatch });
                AddURLListItem(lvi);
            }
            foreach (string url in listNormalBlockedURLs)
            {
                ListViewItem lvi = new ListViewItem(new[] { url, TNormal, TBlock });
                AddURLListItem(lvi);
            }
            foreach (string url in listRegExURLs)
            {
                ListViewItem lvi = new ListViewItem(new[] { url, TRegEx, TMatch });
                AddURLListItem(lvi);
            }
            foreach (string url in listRegExBlockedURLs)
            {
                ListViewItem lvi = new ListViewItem(new[] { url, TRegEx, TBlock });
                AddURLListItem(lvi);
            }
        }

        private void AddURLListItem(ListViewItem lvi)
        {
            listView1.Items.Add(lvi);
            //buttonURLEdit.Enabled = true;
            //buttonURLDelete.Enabled = true;
        }

        private void RemoveURLListItem(ListViewItem lvi)
        {
            listView1.Items.Remove(lvi);
            if (listView1.Items.Count == 0)
            {
                buttonURLEdit.Enabled = false;
                buttonURLDelete.Enabled = false;
            }
        }

        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                buttonURLEdit.Enabled = true;
                buttonURLDelete.Enabled = true;
            } else
            {
                buttonURLEdit.Enabled = false;
                buttonURLDelete.Enabled = false;
            }
        }

        private void buttonFieldAdd_Click(object sender, EventArgs e)
        {
            IGuidService guidService = new GuidService();
            using (FerryFieldForm kff = new FerryFieldForm(null, null, null, FieldType.Text, 1, ".", false, null, null, EntryStringNames()))
            {
                if (kff.ShowDialog() == DialogResult.OK)
                {
                    var newUniqueId = Convert.ToBase64String(guidService.NewGuid().ToByteArray());
                    Field field = FieldFromDialog(kff, newUniqueId);
                    AddFieldListItem(FieldListItem(field));
                    UpdateFields();
                }
            }
        }

        private void buttonFieldEdit_Click(object sender, EventArgs e)
        {
            ListView.SelectedListViewItemCollection lvsicSel = listView2.SelectedItems;

            Field tag = (Field)lvsicSel[0].Tag;
            if (tag == null) throw new Exception("Corrupt Entry found!");
            using (FerryFieldForm kff = FerryFieldForm.FromField(tag, EntryStringNames()))
            {
                if (kff.ShowDialog() == DialogResult.OK)
                {
                    Field field = FieldFromDialog(kff, string.IsNullOrEmpty(tag.Uuid) ? tag.Name : tag.Uuid, tag.Name);
                    RemoveFieldListItem(lvsicSel[0]);
                    AddFieldListItem(FieldListItem(field));
                    UpdateFields();
                }
            }
        }

        // Stringfelder des Eintrags, wie sie gerade im Dialog stehen (auch noch nicht gespeicherte), ohne reservierte
        private List<string> EntryStringNames()
        {
            _pwEntryForm.UpdateEntryStrings(true, false);
            return _strings.GetKeys().Where(k => !FerryService.IsReservedStringName(k)).ToList();
        }

        // Formularfeld aus dem Dialog; ein neues Stringfeld kommt in den Eintrag (Reiter "Erweitert"), im Feld bleibt
        // nur der Verweis darauf. Angezeigter Name wie bei Feldern aus der Erweiterung: Benutzername und Passwort ohne
        // eigenen Namen, Stringfelder mit ihrem Namen, alte Felder mit eigenem Wert behalten ihren bisherigen Namen
        private Field FieldFromDialog(FerryFieldForm kff, string uuid, string previousName = null)
        {
            if (kff.NewStringName != null)
            {
                _pwEntryForm.UpdateEntryStrings(true, false);
                _strings.Set(kff.NewStringName, new KeePassLib.Security.ProtectedString(kff.Type == FieldType.Password, kff.Value ?? ""));
                _pwEntryForm.UpdateEntryStrings(false, false);
            }
            bool standard = kff.ValuePath == PwDefs.UserNameField || kff.ValuePath == PwDefs.PasswordField;
            string displayName = standard ? null
                : kff.ValuePath != "." ? kff.ValuePath
                : !string.IsNullOrEmpty(previousName) ? previousName
                : !string.IsNullOrEmpty(kff.Name) ? kff.Name : uuid;
            return new Field
            {
                Name = displayName,
                Page = Math.Max(kff.Page, 1),
                ValuePath = kff.ValuePath,
                Uuid = uuid,
                Type = kff.Type,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch(kff.Id, kff.Name, kff.HtmlType, kff.QuerySelector) },
                Value = kff.ValuePath == "." && !string.IsNullOrEmpty(kff.Value) ? kff.Value : null
            };
        }

        // Zeile der Liste "Formularfelder": Name, Wert (Herkunft), ID, DOM-Typ
        private ListViewItem FieldListItem(Field field)
        {
            var lvi = new ListViewItem(new[] { "", "", "", "" });
            lvi.Tag = field;
            ApplyFieldItem(lvi, field);
            return lvi;
        }

        private void ApplyFieldItem(ListViewItem lvi, Field field)
        {
            // null checks shouldn't be necessary but seems to be bugs in Mono runtime sometimes relating to GetValueOrDefault so being over-cautious here
            var customFmc = field.MatcherConfigs != null ? field.MatcherConfigs.FirstOrDefault(fmc => fmc != null && (fmc.MatcherType == null || fmc.MatcherType.GetValueOrDefault(FieldMatcherType.Custom) == FieldMatcherType.Custom)) : null;
            var cm = customFmc != null ? customFmc.CustomMatcher : null;
            string id = cm != null && cm.Ids != null ? cm.Ids.FirstOrDefault() ?? "" : "";
            string name = cm != null && cm.Names != null ? cm.Names.FirstOrDefault() ?? "" : "";
            string domType = cm != null && cm.Types != null ? cm.Types.FirstOrDefault() ?? "" : "";
            bool missing = IsMissingString(field);

            lvi.SubItems[0].Text = name;
            lvi.SubItems[1].Text = DisplayValue(field) + (missing ? FerryText.T(" (fehlt)", " (missing)") : "");
            lvi.SubItems[2].Text = id;
            lvi.SubItems[3].Text = domType;
            lvi.ForeColor = missing ? Color.Firebrick : SystemColors.WindowText;
            lvi.ToolTipText = missing
                ? FerryText.T("Das Stringfeld „" + field.ValuePath + "“ gibt es im Eintrag nicht mehr. Bearbeiten und unter „Wert aus“ neu wählen oder das Formularfeld löschen.",
                    "The string field \"" + field.ValuePath + "\" no longer exists in the entry. Edit and choose again under \"Value from\" or delete the form field.")
                : lvi.SubItems[1].Text;
        }

        // Verweis auf ein Stringfeld, das im Eintrag (Stand im Dialog) nicht mehr existiert
        private bool IsMissingString(Field field)
        {
            if (string.IsNullOrEmpty(field.ValuePath) || field.ValuePath == "." || PwDefs.IsStandardField(field.ValuePath)) return false;
            return !_strings.Exists(field.ValuePath);
        }

        private void RefreshFieldItems()
        {
            _pwEntryForm.UpdateEntryStrings(true, false);
            foreach (ListViewItem lvi in listView2.Items)
                if (lvi.Tag is Field) ApplyFieldItem(lvi, (Field)lvi.Tag);
        }

        // Beim Speichern des Eintrags: Formularfelder ohne ihr Stringfeld entfernen, behalten oder zurück zum Eintrag
        private void OnEntrySaving(object sender, KeePass.Util.CancellableOperationEventArgs e)
        {
            if (!_loaded) return;
            _pwEntryForm.UpdateEntryStrings(true, false);
            // Datenleck-Prüfung für diesen Eintrag: ausnehmen bzw. wieder prüfen (geprüft wird nach dem Speichern)
            if (_checkHibp.Enabled)
            {
                bool excluded = _strings.ReadSafe(HibpStatus.ColumnName).Trim() == HibpStatus.ExcludedText;
                if (!_checkHibp.Checked && !excluded)
                    _strings.Set(HibpStatus.ColumnName, new ProtectedString(false, HibpStatus.ExcludedText));
                else if (_checkHibp.Checked && excluded)
                    _strings.Remove(HibpStatus.ColumnName);
            }
            var missing = listView2.Items.Cast<ListViewItem>().Where(l => l.Tag is Field && IsMissingString((Field)l.Tag)).ToList();
            if (missing.Count == 0) return;

            string list = string.Join(Environment.NewLine, missing.Select(l => "• " + l.SubItems[0].Text + " → " + ((Field)l.Tag).ValuePath).ToArray());
            DialogResult r = MessageBox.Show(_pwEntryForm,
                FerryText.T("Diese Formularfelder verweisen auf Stringfelder, die es im Eintrag nicht mehr gibt:",
                    "These form fields refer to string fields that no longer exist in the entry:") + Environment.NewLine + Environment.NewLine + list +
                Environment.NewLine + Environment.NewLine +
                FerryText.T("Formularfelder entfernen?\n\nJa: entfernen. Nein: behalten (sie bleiben beim Ausfüllen leer). Abbrechen: zurück zum Eintrag.",
                    "Remove these form fields?\n\nYes: remove. No: keep (they stay empty when filling). Cancel: back to the entry."),
                "KeePassFerry", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
            if (r == DialogResult.Yes)
            {
                foreach (ListViewItem lvi in missing) RemoveFieldListItem(lvi);
                UpdateFields();
            }
        }

        // Spalte "Wert": Herkunft des Werts, eigene Passwörter verdeckt
        private static string DisplayValue(Field field)
        {
            if (field.Type == FieldType.Toggle)
                return field.Value == "KEEPASSFERRY_CHECKED_TRUE" ? TEnabled : TDisabled;
            if (field.ValuePath == PwDefs.UserNameField) return TUserName;
            if (field.ValuePath == PwDefs.PasswordField) return TPassword;
            if (!string.IsNullOrEmpty(field.ValuePath) && field.ValuePath != ".")
                return FerryText.T("Stringfeld: ", "String field: ") + field.ValuePath;
            return field.Type == FieldType.Password ? "********" : field.Value ?? "";
        }

        private void buttonFieldDelete_Click(object sender, EventArgs e)
        {
            ListView.SelectedListViewItemCollection lvsicSel = listView2.SelectedItems;
            // remove the old field data
            RemoveFieldListItem(lvsicSel[0]);
            UpdateFields();
        }

        //ReadFields function????

        private void AddFieldListItem(ListViewItem lvi)
        {
            listView2.Items.Add(lvi);
        }

        private void RemoveFieldListItem(ListViewItem lvi)
        {
            listView2.Items.Remove(lvi);
            if (listView2.Items.Count == 0)
            {
                buttonFieldEdit.Enabled = false;
                buttonFieldDelete.Enabled = false;
            }
        }

        private void listView2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView2.SelectedItems.Count > 0)
            {
                buttonFieldEdit.Enabled = true;
                if (listView2.SelectedItems[0].SubItems[1].Text != TUserName 
                    && listView2.SelectedItems[0].SubItems[1].Text != TPassword)
                    buttonFieldDelete.Enabled = true;
            }
            else
            {
                buttonFieldEdit.Enabled = false;
                buttonFieldDelete.Enabled = false;
            }
        }

        private void listView1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
            {
                buttonURLEdit_Click(sender, e);
            }
        }

        private void listView2_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (listView2.SelectedItems.Count > 0)
            {
                buttonFieldEdit_Click(sender, e);
            }
        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton1.Checked)
            {
                var mc = _conf.MatcherConfigs.First(emc => emc.MatcherType == EntryMatcherType.Url);
                mc.UrlMatchMethod = MatchAccuracyMethod.Domain;
            }
            UpdateFerryConfig(_conf);
        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton2.Checked)
            {
                var mc = _conf.MatcherConfigs.First(emc => emc.MatcherType == EntryMatcherType.Url);
                mc.UrlMatchMethod = MatchAccuracyMethod.Hostname;
            }
            UpdateFerryConfig(_conf);
        }

        private void radioButton3_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton3.Checked)
            {
                var mc = _conf.MatcherConfigs.First(emc => emc.MatcherType == EntryMatcherType.Url);
                mc.UrlMatchMethod = MatchAccuracyMethod.Exact;
            }
            UpdateFerryConfig(_conf);
        }

        private void listView1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                buttonURLDelete_Click(sender, e);
            }
        }

        private void listView2_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete && listView2.SelectedItems.Count > 0 && listView2.SelectedItems[0].SubItems[1].Text != TUserName
                    && listView2.SelectedItems[0].SubItems[1].Text != TPassword)
            {
                buttonFieldDelete_Click(sender, e);
            }
        }
    }
}
