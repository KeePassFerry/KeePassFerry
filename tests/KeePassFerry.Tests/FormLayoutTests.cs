using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows.Forms;
using KeePass.Plugins;
using KeePass.UI;
using KeePassFerry.Forms;
using KeePassFerry.Models.Shared;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MainForm = KeePass.Forms.MainForm;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Baut die Fenster des Plugins und des Starters unsichtbar in jeder Sprache auf und prüft, dass kein Text abgeschnitten
    /// ist und sich nichts überlappt. "xx" ist eine künstliche Sprache mit deutlich längeren Texten.
    /// Mit der Umgebungsvariable FERRY_LAYOUT_DIR werden dort Bilder der Fenster abgelegt.
    /// </summary>
    [TestClass]
    public class FormLayoutTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static object Get(object target, string field)
        {
            return target.GetType().GetField(field, Any).GetValue(target);
        }

        private static Dictionary<string, Dictionary<string, string>> Texts
        {
            get { return (Dictionary<string, Dictionary<string, string>>)typeof(FerryText).GetField("Texts", Any).GetValue(null); }
        }

        private static string Longer(string text)
        {
            const string filler = " consectetur adipiscing elit sed do eiusmod tempor incididunt ut labore et dolore magna aliqua enim minim veniam quis nostrud";
            int extra = Math.Max(3, text.Trim().Length * 2 / 5);
            string more = "";
            while (more.Length < extra) more += filler;
            more = more.Substring(0, extra).TrimEnd();
            string end = text.Substring(text.TrimEnd().Length);
            string body = text.TrimEnd();
            char last = body.Length > 0 ? body[body.Length - 1] : ' ';
            return ".:?".IndexOf(last) >= 0 ? body.Substring(0, body.Length - 1) + more + last + end : body + more + end;
        }

        private sealed class Host : IPluginHost
        {
            private readonly MainForm _main = (MainForm)FormatterServices.GetUninitializedObject(typeof(MainForm));

            public Host()
            {
                foreach (FieldInfo f in typeof(MainForm).GetFields(Any))
                    if (f.FieldType == typeof(DocumentManagerEx)) f.SetValue(_main, new DocumentManagerEx());
            }

            public MainForm MainWindow => _main;
            public PwDatabase Database { get; } = new PwDatabase { RootGroup = new PwGroup(true, true, "Root", PwIcon.Folder) };
            public KeePass.App.Configuration.AceCustomConfig CustomConfig { get; } = new KeePass.App.Configuration.AceCustomConfig();
            public KeePass.Util.CommandLineArgs CommandLineArgs => null;
            public KeePassLib.Cryptography.Cipher.CipherPool CipherPool => null;
            public KeePassLib.Keys.KeyProviderPool KeyProviderPool => null;
            public KeePassLib.Keys.KeyValidatorPool KeyValidatorPool => null;
            public KeePass.DataExchange.FileFormatPool FileFormatPool => null;
            public KeePass.Util.TempFilesPool TempFilesPool => null;
            public KeePass.Ecas.EcasPool EcasPool => null;
            public KeePass.Ecas.EcasTriggerSystem TriggerSystem => null;
            public KeePassLib.Cryptography.PasswordGenerator.CustomPwGeneratorPool PwGeneratorPool => null;
            public KeePass.UI.ColumnProviderPool ColumnProviderPool => null;
            public System.Resources.ResourceManager Resources => null;
        }

        private static Form InDialog(Control page)
        {
            // Größe der Reiter im Eintrags- und Gruppendialog von KeePass
            var form = new Form { ClientSize = new Size(480, 372), AutoScaleMode = AutoScaleMode.None };
            page.Dock = DockStyle.Fill;
            form.Controls.Add(page);
            return form;
        }

        private static IEnumerable<KeyValuePair<string, Func<Form>>> Windows()
        {
            var host = new Host();
            var ext = new KeePassFerryExt();
            typeof(KeePassFerryExt).GetField("_host", Any).SetValue(ext, host);
            typeof(KeePassFerryExt).GetProperty("FerryIdentity", Any).SetValue(ext, new FerryIdentity(host));
            UnlockList.Load(new KeePass.App.Configuration.AceCustomConfig());
            UnlockList.Save(new[]
            {
                new UnlockDatabase(@"C:\Users\alice\Documents\Privat.kdbx") { AutoUnlock = true, Hello = true },
                new UnlockDatabase(@"C:\Users\alice\Documents\Archiv\Alte Zugänge.kdbx"),
                new UnlockDatabase(@"D:\Verein\Vorstand.kdbx") { AutoUnlock = true }
            });
            var none = new List<string>();
            PwGroup locked = new PwGroup(true, true, "Privat", PwIcon.Folder);
            host.Database.RootGroup.AddGroup(locked, true);
            PwGroup child = new PwGroup(true, true, "Unter", PwIcon.Folder);
            locked.AddGroup(child, true);
            BrowserAccess.SetGroupHidden(locked, true);
            var free = new PwEntry(true, true);
            host.Database.RootGroup.AddEntry(free, true);
            var blocked = new PwEntry(true, true);
            child.AddEntry(blocked, true);

            var dialog = (KeePass.Forms.PwEntryForm)FormatterServices.GetUninitializedObject(typeof(KeePass.Forms.PwEntryForm));
            Func<PwEntry, int, Form> entry = (e, tab) =>
            {
                Form f = InDialog(new FerryEntryUserControl(ext, e, new CustomListViewEx(), dialog, e.Strings, e.CustomData));
                f.Load += delegate { ((TabControl)Get(f.Controls[0], "tabControl1")).SelectedIndex = tab; };
                return f;
            };
            Func<int, Form> options = tab =>
            {
                var f = new OptionsForm(host, ext);
                f.Controls.OfType<TabControl>().Single().SelectedIndex = tab;
                return f;
            };
            var passkey = new PwEntry(true, true);
            foreach (var field in new[] { new[] { PwDefs.TitleField, "GitHub" }, new[] { PwDefs.UserNameField, "alice@example.com" },
                new[] { "KPEX_PASSKEY_RELYING_PARTY", "github.com" }, new[] { "KPEX_PASSKEY_USERNAME", "alice@example.com" },
                new[] { "KPEX_PASSKEY_CREDENTIAL_ID", "q83vEjRWeJCrze8SNFZ4kKvN7xI0VniQq83vEjRWeJA" }, new[] { "KPEX_PASSKEY_USER_HANDLE", "c3BpZWx3aWVzZS1hbGljZS1rb250by1rZW5udW5nLW1pdC1sYWVuZ2VyZW0tdGV4dC1kZXItdW1icmljaHQ" } })
                passkey.Strings.Set(field[0], new ProtectedString(false, field[1]));
            host.Database.RootGroup.AddEntry(passkey, true);
            var reference = new PwEntry(true, true);
            reference.Strings.Set(PwDefs.TitleField, new ProtectedString(false, "GitHub (Referenz)"));
            reference.Strings.Set(PwDefs.UserNameField, new ProtectedString(false, "{REF:U@I:" + passkey.Uuid.ToHexString() + "}"));
            host.Database.RootGroup.AddEntry(reference, true);
            var list = new Dictionary<string, Func<Form>>
            {
                { "koppeln", () => new FerryPairingForm("Microsoft Edge auf NOTEBOOK-2024", "123456", null) },
                { "url", () => new FerryURLForm(true, false, null, "https://example.com", none) },
                { "ausnahme", () => new FerryMAMOverrideForm("example.com", MatchAccuracyMethod.Domain, none) },
                { "mehrere", () => InDialog(new FerryMultiEntryUserControl()) },
                { "gruppe", () => InDialog(new FerryGroupUserControl(ext, locked)) },
                { "gruppe-gesperrt", () => InDialog(new FerryGroupUserControl(ext, child)) },
                { "eintrag", () => entry(free, 0) },
                { "eintrag-gesperrt", () => entry(blocked, 0) },
                { "eintrag-urls", () => entry(free, 1) },
                { "feld-neu", () => new FerryFieldForm("", "", "", FieldType.Text, 1, ".", false, "", "", none) },
                { "feld-benutzer", () => new FerryFieldForm("a", "", "b", FieldType.Text, 1, PwDefs.UserNameField, true, "text", "", none) },
                { "optionen-allgemein", () => options(0) },
                { "optionen-datenbanken", () => options(1) },
                { "optionen-adressen", () => options(2) },
                { "optionen-updates", () => options(3) },
                { "passkey-details", () => new FerryPasskeyForm(passkey) },
                { "qr-code", () => new FerryQrForm(reference, host.Database, QrCode.Encode("otpauth://totp/GitHub:alice?secret=JBSWY3DPEHPK3PXP&issuer=GitHub")) },
                { "umbenennen", () => (Form)Activator.CreateInstance(typeof(OptionsForm).GetNestedType("RenameForm", Any), Any, null, new object[] { "Edge" }, null) },
            };
            return list;
        }

        // Sichtbar gesetzt, unabhängig davon, ob das Fenster angezeigt wird
        private static bool IsOn(Control c)
        {
            return (bool)typeof(Control).GetMethod("GetState", Any).Invoke(c, new object[] { 2 });
        }

        private static Size Measure(Control c, int width)
        {
            TextFormatFlags flags = width > 0 ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine;
            return TextRenderer.MeasureText(c.Text, c.Font, new Size(width > 0 ? width : int.MaxValue, int.MaxValue), flags);
        }

        internal static void Check(Control parent, string where, List<string> problems)
        {
            var shown = parent.Controls.Cast<Control>().Where(IsOn).ToList();
            foreach (Control c in shown)
            {
                if (c is TabControl tabs)
                {
                    if (tabs.SelectedTab != null) Check(tabs.SelectedTab, where, problems);
                    continue;
                }
                string text = c.Text.Length > 45 ? c.Text.Substring(0, 45) + "…" : c.Text;
                bool scrolls = parent is ScrollableControl s && s.AutoScroll;
                if (c.Right > parent.ClientSize.Width + 1) problems.Add($"{where}: rechts abgeschnitten: {c.GetType().Name} '{text}'");
                if (!scrolls && c.Bottom > parent.ClientSize.Height + 1) problems.Add($"{where}: unten abgeschnitten: {c.GetType().Name} '{text}'");
                if (c is Label && !c.AutoSize && c.Text.Length > 0)
                {
                    Size need = Measure(c, c.Width);
                    if (need.Height > c.Height + 2 || need.Width > c.Width + 2) problems.Add($"{where}: Text braucht {need}, hat {c.Size}: '{text}'");
                }
                if ((c is CheckBox || c is RadioButton) && Measure(c, c.Width - 18).Height > c.Height)
                    problems.Add($"{where}: Zeile fehlt: '{text}'");
                if (c is Button && Measure(c, 0).Width + 6 > c.Width) problems.Add($"{where}: Knopf zu schmal: '{text}'");
                if (c is GroupBox && Measure(c, 0).Width + 14 > c.Width) problems.Add($"{where}: Rahmentitel zu lang: '{text}'");
                if (c is ComboBox combo)
                    foreach (object item in combo.Items)
                        if (TextRenderer.MeasureText(item.ToString(), c.Font).Width + SystemInformation.VerticalScrollBarWidth > c.Width)
                            problems.Add($"{where}: Auswahl zu schmal: '{item}'");
                if (c is ListView lv && lv.View == View.Details)
                    foreach (ColumnHeader column in lv.Columns)
                        if (TextRenderer.MeasureText(column.Text, c.Font).Width + 8 > column.Width) problems.Add($"{where}: Spalte zu schmal: '{column.Text}'");
                foreach (Control other in shown)
                {
                    if (other == c || shown.IndexOf(other) < shown.IndexOf(c)) continue;
                    Rectangle overlap = Rectangle.Intersect(c.Bounds, other.Bounds);
                    if (overlap.Width > 2 && overlap.Height > 2) problems.Add($"{where}: überlappt: '{text}' / {other.GetType().Name} '{other.Text}'");
                }
                if (!(c is ListView) && !(c is ComboBox)) Check(c, where, problems);
            }
        }

        internal static void Render(string name, Form form, List<string> problems)
        {
            using (form)
            {
                // Aufbauen wie beim Anzeigen (Load), aber ohne das Fenster zu zeigen
                typeof(Control).GetMethod("CreateControl", Any, null, new[] { typeof(bool) }, null).Invoke(form, new object[] { true });
                typeof(Form).GetMethod("OnLoad", Any).Invoke(form, new object[] { EventArgs.Empty });
                form.PerformLayout();
                Check(form, name, problems);
                string dir = Environment.GetEnvironmentVariable("FERRY_LAYOUT_DIR");
                if (string.IsNullOrEmpty(dir)) return;
                Directory.CreateDirectory(dir);
                using (var image = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                    image.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
                }
            }
        }

        internal static void OnUiThread(Action action)
        {
            // Text wie in KeePass zeichnen (Program.cs: SetCompatibleTextRenderingDefault(false))
            typeof(Control).GetField("UseCompatibleTextRenderingDefault", Any).SetValue(null, false);
            Exception error = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new Exception(error.ToString());
        }

        [TestMethod]
        public void PluginWindows_ShowEveryTextCompletely_InEveryLanguage()
        {
            var properties = KeePass.Program.Translation.Properties;
            string code = properties.Iso6391Code;
            var problems = new List<string>();
            Texts["xx"] = Texts["de"].Keys.ToDictionary(k => k, Longer);
            try
            {
                foreach (string language in Texts.Keys.Concat(new[] { "" }).ToList())
                    OnUiThread(() =>
                    {
                        properties.Iso6391Code = language;
                        foreach (var window in Windows())
                            Render(window.Key + "-" + (language.Length == 0 ? "en" : language), window.Value(), problems);
                    });
            }
            finally
            {
                Texts.Remove("xx");
                properties.Iso6391Code = code;
            }
            Assert.AreEqual(0, problems.Count, "\n" + string.Join("\n", problems));
        }

        [TestMethod]
        public void DatabaseList_ClickTogglesTheBoxes()
        {
            OnUiThread(() =>
            {
                var host = new Host();
                UnlockList.Load(host.CustomConfig);
                UnlockList.Save(new[] { new UnlockDatabase(@"C:\a.kdbx") { Hello = true }, new UnlockDatabase(@"C:\b.kdbx") });
                using (var form = new Form { ClientSize = new Size(600, 200) })
                {
                    var page = new DatabasesPage(form, host);
                    page.List.Width = 580;
                    page.FitColumns();
                    form.Controls.Add(page.List);
                    typeof(Control).GetMethod("CreateControl", Any, null, new[] { typeof(bool) }, null).Invoke(form, new object[] { true });
                    Action<int, int> click = (row, column) =>
                    {
                        Rectangle cell = page.List.Items[row].SubItems[column].Bounds;
                        typeof(DatabasesPage).GetMethod("OnMouseClick", Any).Invoke(page, new object[] { page.List,
                            new MouseEventArgs(MouseButtons.Left, 1, cell.Left + cell.Width / 2, cell.Top + cell.Height / 2, 0) });
                    };
                    click(1, 2);
                    click(0, 3);
                    click(0, 1);
                    Assert.IsTrue(page.Items[1].AutoUnlock);
                    Assert.IsFalse(page.Items[0].AutoUnlock);
                    Assert.IsFalse(page.Items[0].Hello);
                    Assert.IsTrue(UnlockList.All[0].Hello, "Only applied with OK");
                }
                UnlockList.Save(new UnlockDatabase[0]);
            });
        }

        [TestMethod]
        public void StarterWindow_ShowsEveryTextCompletely_InEveryLanguage()
        {
            var texts = (Dictionary<string, string>)typeof(KeePassFerry.Installer.Starter).GetField("Texts", Any).GetValue(null);
            var before = new Dictionary<string, string>(texts);
            var problems = new List<string>();
            var languages = typeof(KeePassFerry.Installer.Starter).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("Languages.")).ToList();
            Assert.IsTrue(languages.Count >= 2);
            Dictionary<string, string> german = Lines("Languages.de.txt");
            try
            {
                foreach (string language in languages.Concat(new[] { "Languages.xx.txt" }))
                {
                    Dictionary<string, string> translated = language == "Languages.xx.txt" ? german.Keys.ToDictionary(k => k, Longer) : Lines(language);
                    CollectionAssert.AreEquivalent(german.Keys, translated.Keys, language);
                    texts.Clear();
                    foreach (var t in translated) texts[t.Key] = t.Value;
                    OnUiThread(() =>
                    {
                        string name = "starter-" + language.Split('.')[1];
                        Render(name, new KeePassFerry.Installer.StarterForm(), problems);
                        string longest = translated.Values.OrderByDescending(v => v.Length).First();
                        var failed = new KeePassFerry.Installer.StarterForm();
                        failed.Load += delegate { typeof(KeePassFerry.Installer.StarterForm).GetMethod("ShowError", Any).Invoke(failed, new object[] { longest }); };
                        Render(name + "-fehler", failed, problems);
                        string notSigned = translated[KeePassFerry.Installer.Starter.NotSigned];
                        foreach (string message in translated.Values)
                        {
                            var form = new KeePassFerry.Installer.StarterForm();
                            string shown = message;
                            form.Load += delegate
                            {
                                typeof(KeePassFerry.Installer.StarterForm).GetMethod("ShowError", Any).Invoke(form, new object[] { shown });
                                bool textOnly = (bool)typeof(KeePassFerry.Installer.StarterForm).GetField("_textOnly", Any).GetValue(form);
                                Assert.AreEqual(shown == notSigned, textOnly, language + ": link to the setup: " + shown);
                            };
                            Render(name + (shown == notSigned ? "-signatur" : "-meldung"), form, problems);
                        }
                    });
                }
            }
            finally
            {
                texts.Clear();
                foreach (var t in before) texts[t.Key] = t.Value;
            }
            Assert.AreEqual(0, problems.Count, "\n" + string.Join("\n", problems));
        }

        private static Dictionary<string, string> Lines(string resource)
        {
            using (var reader = new StreamReader(typeof(KeePassFerry.Installer.Starter).Assembly.GetManifestResourceStream(resource)))
                return reader.ReadToEnd().Split('\n').Where(l => l.Contains(" = "))
                    .ToDictionary(l => l.Substring(0, l.IndexOf(" = ")), l => l.Substring(l.IndexOf(" = ") + 3).TrimEnd('\r'));
        }
    }
}
