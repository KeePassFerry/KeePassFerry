using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Jayrock.Json.Conversion;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// Sprache des Plugins folgt KeePass, nicht Windows (#57)
    /// </summary>
    [TestClass]
    public class FerryTextTests
    {
        private static string Code
        {
            get { return KeePass.Program.Translation.Properties.Iso6391Code; }
            set { KeePass.Program.Translation.Properties.Iso6391Code = value; }
        }

        [TestMethod]
        public void BuiltInEnglish_IsEnglish_EvenOnGermanWindows()
        {
            string before = Code;
            CultureInfo ui = Thread.CurrentThread.CurrentUICulture;
            try
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo("de-DE");
                Code = "";
                Assert.AreEqual("en", FerryText.Language);
                Assert.AreEqual("Cancel", FerryText.T("Cancel"));
            }
            finally
            {
                Code = before;
                Thread.CurrentThread.CurrentUICulture = ui;
            }
        }

        [TestMethod]
        public void GermanTranslation_IsGerman_EvenOnEnglishWindows()
        {
            string before = Code;
            CultureInfo ui = Thread.CurrentThread.CurrentUICulture;
            try
            {
                Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");
                Code = "de";
                Assert.AreEqual("de", FerryText.Language);
                Assert.AreEqual("Abbrechen", FerryText.T("Cancel"));
                Assert.AreEqual("Geprüft: 3 von 7", FerryText.T("Checked: {0} of {1}", 3, 7));
                Code = "fr";
                Assert.AreEqual("en", FerryText.Language, "Other KeePass languages: English");
            }
            finally
            {
                Code = before;
                Thread.CurrentThread.CurrentUICulture = ui;
            }
        }

        [TestMethod]
        public void Chinese_OnlyWhenTheScriptIsKnown()
        {
            Assert.AreEqual("zh-CN", FerryText.Choose("zh", "Chinese (Simplified)", "简体中文"));
            Assert.AreEqual("zh-CN", FerryText.Choose("zh-CN", "", ""));
            Assert.AreEqual("zh-CN", FerryText.Choose("zh_Hans", null, null));
            Assert.AreEqual("en", FerryText.Choose("zh", "Chinese (Traditional)", "繁體中文"));
            Assert.AreEqual("en", FerryText.Choose("zh-TW", "Chinese", ""));
            Assert.AreEqual("en", FerryText.Choose("zh", "Chinese", "中文"), "Script unknown");
        }

        [TestMethod]
        public void RegionIsIgnored_WhenThereIsNoOwnFile()
        {
            Assert.AreEqual("de", FerryText.Choose("de-AT", "German (Austria)", "Deutsch"));
            Assert.AreEqual("en", FerryText.Choose("en-GB", "English", "English"));
        }

        private static string PluginFolder([CallerFilePath] string here = "")
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", "..", "plugin", "KeePassFerry"));
        }

        private static Dictionary<string, string> Read(string file)
        {
            var texts = new Dictionary<string, string>();
            foreach (DictionaryEntry e in (IDictionary)JsonConvert.Import(File.ReadAllText(file, Encoding.UTF8)))
                texts.Add((string)e.Key, (string)e.Value);
            return texts;
        }

        private static string Placeholders(string text)
        {
            return string.Join(" ", Regex.Matches(text, @"\{[^}]*\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        }

        [TestMethod]
        public void EveryLanguage_TranslatesEveryTextInTheCode()
        {
            string code = string.Join("\n", Directory.GetFiles(PluginFolder(), "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains(@"\obj\")).Select(f => File.ReadAllText(f)));
            var used = Regex.Matches(code, "FerryText\\.T\\((?:[^\"()]*\\?\\s*)?\"((?:[^\"\\\\]|\\\\.)*)\"").Cast<Match>()
                .Select(m => Regex.Unescape(m.Groups[1].Value)).Distinct().ToList();
            Assert.IsTrue(used.Count > 100, "Texts found: " + used.Count);

            string[] files = Directory.GetFiles(Path.Combine(PluginFolder(), "Languages"), "*.json");
            Dictionary<string, string> german = Read(files.Single(f => Path.GetFileName(f) == "de.json"));
            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                Dictionary<string, string> texts = Read(file);
                CollectionAssert.AreEquivalent(german.Keys.ToList(), texts.Keys.ToList(), name + ": same texts as de.json");
                foreach (string text in used)
                    Assert.IsTrue(texts.ContainsKey(text), name + " lacks: " + text);
                foreach (var pair in texts)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Value), name + ": empty: " + pair.Key);
                    Assert.AreEqual(Placeholders(pair.Key), Placeholders(pair.Value), name + ": placeholders: " + pair.Key);
                    Assert.AreEqual(pair.Key.Count(c => c == '\n'), pair.Value.Count(c => c == '\n'), name + ": line breaks: " + pair.Key);
                }
            }
        }
    }
}
