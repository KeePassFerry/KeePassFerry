using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Jayrock.Json.Conversion;

namespace KeePassFerry
{
    /// <summary>
    /// Sichtbare Texte des Plugins. Im Code steht der englische Text, die Übersetzungen stehen in Languages\*.json
    /// (englischer Text = Schlüssel). Eine weitere Sprache ist eine weitere Datei mit dem Sprachcode als Namen.
    /// Maßgeblich ist die Sprache von KeePass (ohne Sprachdatei Englisch); nur wenn KeePass keine Auskunft gibt, die Windows-Sprache.
    /// </summary>
    internal static class FerryText
    {
        internal const string English = "en";
        private const string ResourcePrefix = "KeePassFerry.Languages.";

        private static readonly Dictionary<string, Dictionary<string, string>> Texts = LoadAll();

        /// <summary>Sprachcode der verwendeten Texte ("en" oder der Name einer Datei in Languages)</summary>
        internal static string Language
        {
            get
            {
                try
                {
                    // Eingebautes Englisch (keine Sprachdatei) meldet einen leeren Code: dann Englisch, nicht die
                    // Windows-Sprache (#57)
                    if (KeePass.Program.Translation != null && KeePass.Program.Translation.Properties != null)
                    {
                        var p = KeePass.Program.Translation.Properties;
                        return Choose(p.Iso6391Code, p.NameEnglish, p.NameNative);
                    }
                }
                catch (Exception)
                {
                    // ältere KeePass-Versionen: Windows-Sprache
                }
                CultureInfo ui = CultureInfo.CurrentUICulture;
                return Choose(ui.Name, ui.EnglishName, ui.NativeName);
            }
        }

        /// <summary>
        /// Passende Sprachdatei zu Code und Namen einer Sprache, sonst Englisch. Chinesisch nur bei erkannter Schrift:
        /// Wer die traditionelle Schrift nutzt, bekommt nicht die vereinfachte.
        /// </summary>
        internal static string Choose(string code, string englishName, string nativeName)
        {
            code = (code ?? "").Trim().Replace('_', '-');
            if (code.Length == 0) return English;
            string language = code.Split('-')[0].ToLowerInvariant();
            if (language == "zh") code = ChineseScript(code, (englishName ?? "") + " " + (nativeName ?? ""));
            foreach (string name in Texts.Keys)
                if (name.Equals(code, StringComparison.OrdinalIgnoreCase)) return name;
            return Texts.ContainsKey(language) ? language : English;
        }

        private static string ChineseScript(string code, string names)
        {
            if (Contains(code, "Hant") || Contains(code, "-TW") || Contains(code, "-HK") || Contains(code, "-MO")
                || Contains(names, "Traditional") || names.Contains("繁") || names.Contains("正體"))
                return "zh-TW";
            if (Contains(code, "Hans") || Contains(code, "-CN") || Contains(code, "-SG")
                || Contains(names, "Simplified") || names.Contains("简"))
                return "zh-CN";
            return "zh";
        }

        private static bool Contains(string text, string part)
        {
            return text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Übersetzung eines englischen Textes (ohne Eintrag der englische); {0}, {1} … werden durch args ersetzt</summary>
        internal static string T(string english, params object[] args)
        {
            if (english == null) return null;
            Dictionary<string, string> texts;
            string text;
            if (!Texts.TryGetValue(Language, out texts) || !texts.TryGetValue(english, out text)) text = english;
            return args.Length == 0 ? text : string.Format(text, args);
        }

        private static Dictionary<string, Dictionary<string, string>> LoadAll()
        {
            var all = new Dictionary<string, Dictionary<string, string>>();
            Assembly assembly = typeof(FerryText).Assembly;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal)) continue;
                var texts = new Dictionary<string, string>();
                using (var reader = new StreamReader(assembly.GetManifestResourceStream(resource), Encoding.UTF8))
                    foreach (DictionaryEntry entry in (IDictionary)JsonConvert.Import(reader.ReadToEnd()))
                        texts[(string)entry.Key] = (string)entry.Value;
                all[resource.Substring(ResourcePrefix.Length).Replace(".json", "")] = texts;
            }
            return all;
        }

        /// <summary>Übersetzt Texte, Spaltenköpfe und Listeneinträge eines Fensters samt aller enthaltenen Steuerelemente</summary>
        internal static void Localize(Control root)
        {
            if (root == null || Language == English) return;
            root.Text = T(root.Text);
            var tabPage = root as TabPage;
            if (tabPage != null) tabPage.ToolTipText = T(tabPage.ToolTipText);
            var listView = root as ListView;
            if (listView != null)
                foreach (ColumnHeader column in listView.Columns)
                    column.Text = T(column.Text);
            var comboBox = root as ComboBox;
            if (comboBox != null)
                for (int i = 0; i < comboBox.Items.Count; i++)
                {
                    var item = comboBox.Items[i] as string;
                    if (item != null) comboBox.Items[i] = T(item);
                }
            foreach (Control child in root.Controls)
                Localize(child);
        }
    }
}
