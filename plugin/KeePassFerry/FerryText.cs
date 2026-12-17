using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace KeePassFerry
{
    internal enum UiLanguage
    {
        English,
        German,
        ChineseSimplified,
        ChineseTraditional
    }

    /// <summary>
    /// Sichtbare Texte des Plugins in Deutsch, Englisch oder Chinesisch (vereinfacht/traditionell).
    /// Maßgeblich ist die Sprache von KeePass (ohne Sprachdatei Englisch); nur wenn KeePass keine Auskunft gibt, die Windows-Sprache.
    /// Fenster aus dem Designer enthalten die englischen Texte; Localize ersetzt sie je nach Sprache.
    /// </summary>
    internal static partial class FerryText
    {
        internal static UiLanguage Language
        {
            get { return DetectLanguage(); }
        }

        internal static bool German
        {
            get { return Language == UiLanguage.German; }
        }

        private static UiLanguage DetectLanguage()
        {
            string code = "";
            try
            {
                // Eingebautes Englisch (keine Sprachdatei) meldet einen leeren Code: dann Englisch, nicht die
                // Windows-Sprache (#57)
                if (KeePass.Program.Translation != null && KeePass.Program.Translation.Properties != null)
                    code = (KeePass.Program.Translation.Properties.Iso6391Code ?? "").Trim();
            }
            catch (Exception)
            {
                // ältere KeePass-Versionen: Windows-Sprache
            }

            if (code.Equals("de", StringComparison.OrdinalIgnoreCase))
                return UiLanguage.German;
            if (code.Length == 0)
                return UiLanguage.English;
            if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                return IsTraditionalChinese(code) ? UiLanguage.ChineseTraditional : UiLanguage.ChineseSimplified;
            return UiLanguage.English;
        }

        private static bool IsTraditionalChinese(string code)
        {
            if (code.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (code.IndexOf("TW", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (code.IndexOf("HK", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (code.IndexOf("MO", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            string culture = CultureInfo.CurrentUICulture.Name;
            return culture.StartsWith("zh-TW", StringComparison.OrdinalIgnoreCase)
                || culture.StartsWith("zh-HK", StringComparison.OrdinalIgnoreCase)
                || culture.StartsWith("zh-MO", StringComparison.OrdinalIgnoreCase);
        }

        internal static string T(string de, string en)
        {
            switch (Language)
            {
                case UiLanguage.German:
                    return de;
                case UiLanguage.ChineseSimplified:
                    return Lookup(ChineseSimplifiedTexts, en);
                case UiLanguage.ChineseTraditional:
                    return Lookup(ChineseTraditionalTexts, en);
                default:
                    return en;
            }
        }

        /// <summary>Übersetzung eines englischen Textes (bei unbekannter Sprache unverändert)</summary>
        internal static string L(string en)
        {
            switch (Language)
            {
                case UiLanguage.German:
                    return Lookup(GermanTexts, en);
                case UiLanguage.ChineseSimplified:
                    return Lookup(ChineseSimplifiedTexts, en);
                case UiLanguage.ChineseTraditional:
                    return Lookup(ChineseTraditionalTexts, en);
                default:
                    return en;
            }
        }

        /// <summary>Vorlage mit Platzhaltern ({0}, {1} …) übersetzen und füllen</summary>
        internal static string F(string de, string en, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(de, en), args);
        }

        /// <summary>Nur englisch vorliegende Vorlage übersetzen (Deutsch bleibt Englisch) und füllen</summary>
        internal static string X(string en, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, L(en), args);
        }

        private static string Lookup(Dictionary<string, string> texts, string en)
        {
            string translated;
            if (en != null && texts.TryGetValue(en, out translated)) return translated;
            return en;
        }

        /// <summary>Übersetzt Texte, Spaltenköpfe und Listeneinträge eines Fensters samt aller enthaltenen Steuerelemente</summary>
        internal static void Localize(Control root)
        {
            if (root == null || Language == UiLanguage.English) return;
            root.Text = L(root.Text);
            var tabPage = root as TabPage;
            if (tabPage != null) tabPage.ToolTipText = L(tabPage.ToolTipText);
            var listView = root as ListView;
            if (listView != null)
                foreach (ColumnHeader column in listView.Columns)
                    column.Text = L(column.Text);
            var comboBox = root as ComboBox;
            if (comboBox != null)
                for (int i = 0; i < comboBox.Items.Count; i++)
                {
                    var item = comboBox.Items[i] as string;
                    if (item != null) comboBox.Items[i] = L(item);
                }
            foreach (Control child in root.Controls)
                Localize(child);
        }

        private static readonly Dictionary<string, string> GermanTexts = new Dictionary<string, string>
        {
            // allgemein
            { "OK", "OK" },
            { "Cancel", "Abbrechen" },
            { "Add", "Hinzufügen" },
            { "Edit", "Bearbeiten" },
            { "Delete", "Löschen" },
            { "General", "Allgemein" },
            { "Basic KeePassFerry settings for this entry", "Grundeinstellungen von KeePassFerry für diesen Eintrag" },
            { "Which URLs should this entry match or be blocked from matching?", "Auf welche URLs soll dieser Eintrag passen, auf welche nicht?" },
            { "Define the web page form fields this entry applies to", "Formularfelder der Website, die dieser Eintrag ausfüllt" },
            { "Name", "Name" },
            { "Value", "Wert" },
            { "Id", "ID" },
            { "Type", "Typ" },
            { "Method", "Methode" },
            { "Enable", "Aktivieren" },
            { "Disable", "Deaktivieren" },
            { "Enabled", "Aktiviert" },
            { "Disabled", "Deaktiviert" },
            { "Default", "Standard" },
            { "Never", "Nie" },
            { "Always", "Immer" },

            // Eintrag: Reiter KeePassFerry
            { "Entry behaviour", "Verhalten des Eintrags" },
            { "Auto-fill:", "Automatisch ausfüllen:" },
            { "Auto-submit:", "Automatisch absenden:" },
            { "Do not offer this entry in the browser", "Diesen Eintrag im Browser nicht anbieten" },
            { "HTTP Auth Realm:", "HTTP-Anmeldebereich:" },
            { "Set this to the realm (what the \"site says\") in the HTTP authentication popup dialog box for a more accurate match",
              "Bereich (Realm), den die Seite im Anmeldefenster des Browsers nennt – für einen genaueren Abgleich" },
            { "Form fields", "Formularfelder" },
            { "Additional URLs", "Zusätzliche URLs" },
            { "URLs", "URLs" },
            { "URL / pattern", "URL / Muster" },
            { "URL / pattern:", "URL / Muster:" },
            { "Normal", "Normal" },
            { "RegEx", "RegEx" },
            { "Match", "Zulassen" },
            { "Block", "Sperren" },
            { "KeePass username", "KeePass-Benutzername" },
            { "KeePass password", "KeePass-Passwort" },
            { "Minimum URL match accuracy", "Mindestgenauigkeit beim URL-Abgleich" },
            { "Minimum URL match accuracy:", "Mindestgenauigkeit beim URL-Abgleich:" },
            { "Exact: The URL must match exactly including full path and query string.",
              "Exakt: Die ganze URL muss gleich sein, auch Pfad und Parameter." },
            { "Hostname: The URL must match the hostname (domain and subdomains) and port.",
              "Hostname: Hostname (mit Subdomain) und Port müssen gleich sein." },
            { "Domain: The URL only needs to be part of the same domain to match.",
              "Domain: Es reicht dieselbe Domain." },
            { "You may want to choose Exact when you want to limit form filling to only certain website pages, perhaps by using additional URLs below.",
              "„Exakt“ ist sinnvoll, wenn nur auf bestimmten Seiten ausgefüllt werden soll, zum Beispiel zusammen mit zusätzlichen URLs." },
            { "When more than one entry matches, KeePassFerry prefers the more accurately matching entries. A stricter setting can exclude this entry from matching in some cases.",
              "Passen mehrere Einträge, bevorzugt KeePassFerry die genauer passenden. Eine strengere Einstellung kann diesen Eintrag in manchen Fällen ganz ausschließen." },
            { "This is the default behaviour for new entries. Change it in the KeePassFerry options.",
              "Das ist die Vorgabe für neue Einträge. Ändern kannst du sie in den KeePassFerry-Optionen." },

            // URL-Regel
            { "Add URL", "URL hinzufügen" },
            { "Edit URL", "URL bearbeiten" },
            { "Regular Expression", "Regulärer Ausdruck" },
            { "A rule for '{0}' has already been added.", "Für „{0}“ gibt es bereits eine Regel." },
            { "'{0}' is not a valid regular expression. Details: {1}", "„{0}“ ist kein gültiger regulärer Ausdruck. Details: {1}" },
            { "Invalid regular expression", "Ungültiger regulärer Ausdruck" },

            // Formularfeld
            { "Add a form field", "Formularfeld hinzufügen" },
            { "Edit a form field", "Formularfeld bearbeiten" },
            { "Text", "Text" },
            { "Password", "Passwort" },
            { "Existing", "Vorhanden" },
            { "Toggle", "Schalter" },
            { "DOM type", "DOM-Typ" },
            { "Please specify a value", "Bitte gib einen Wert an." },
            { "Please change the value of this form field. {USERNAME} and {PASSWORD} are reserved for internal use by KeePassFerry.",
              "Bitte ändere den Wert dieses Formularfelds. {USERNAME} und {PASSWORD} sind für KeePassFerry reserviert." },

            // Datenbankeinstellungen
            { "Domain", "Domain" },
            { "Hostname", "Hostname" },
            { "Exact", "Exakt" },
            { "Domain (e.g. google.com):", "Domain (z. B. google.com):" },
            { "Add Override", "Ausnahme hinzufügen" },
            { "Edit Override", "Ausnahme bearbeiten" },
            { "An override for '{0}' has already been added. Cancel, then find and Edit the existing override.",
              "Für „{0}“ gibt es bereits eine Ausnahme. Bearbeite stattdessen die vorhandene." },
            { "Invalid domain name", "Ungültiger Domainname" }
        };
    }
}
