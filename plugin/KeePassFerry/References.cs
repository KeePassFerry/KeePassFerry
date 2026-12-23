using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using KeePass.Util.Spr;
using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Utility;

namespace KeePassFerry
{
    /// <summary>
    /// Feldreferenzen ({REF:P@I:…}) und Platzhalter in Werten, die an den Browser gehen (#62, #66).
    /// Aufgelöst wird immer derselbe Satz wie bei KeePassXC (Entry::resolvePlaceholderRecursive): Felder des Eintrags,
    /// Referenzen, Einmalcode ({TIMEOTP}), Datum/Uhrzeit und Textumwandlungen ({T-CONV}, {T-REPLACE-RX}). Nicht
    /// aufgelöst wird, was einen Dialog öffnet ({PICKCHARS}), den Eintrag ändert ({NEWPASSWORD}, {HMACOTP}), ein Programm
    /// startet ({CMD}) oder lokale Pfade bzw. Umgebungsvariablen an Webseiten gäbe.
    /// </summary>
    internal static class References
    {
        // Ganzer Wert ist genau eine Referenz über die UUID, so wie "Eintrag duplizieren" mit Referenzen sie anlegt
        private static readonly Regex UuidReference =
            new Regex(@"^\{REF:([TUPAN])@I:([0-9A-Fa-f]{32})\}$", RegexOptions.CultureInvariant);

        internal const SprCompileFlags BrowserFlags = SprCompileFlags.Deref | SprCompileFlags.OtpNonActive
            | SprCompileFlags.DateTime | SprCompileFlags.TextTransforms;

        public static string Resolve(PwEntry pwe, string value, PwDatabase db)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf('{') < 0) return value;
            string result = SprEngine.Compile(value, new SprContext(WithoutPasskeySecret(pwe), db, BrowserFlags, false, false));
            return ContainsPasskeySecret(result, db) ? "" : result;
        }

        private const string PasskeySecretPrefix = "KPEX_PASSKEY_PRIVATE";

        /// <summary>
        /// Feld mit dem privaten Schlüssel eines Passkeys: geht nie an den Browser, auch nicht, wenn ein Formularfeld oder
        /// ein Platzhalter ({S:KPEX_PASSKEY_PRIVATE_KEY_PEM}) darauf verweist (wie KeePassRPC 2.1, SecretFieldGuard)
        /// </summary>
        internal static bool IsPasskeySecret(string name)
        {
            return name != null && name.StartsWith(PasskeySecretPrefix, StringComparison.OrdinalIgnoreCase);
        }

        // Über eine Referenz ({REF:…}) kann der Wert aus einem anderen Eintrag stammen: Ergebnis mit dessen Schlüssel
        // vergleichen. Andere private Schlüssel in eigenen Feldern (z. B. SSH) bleiben nutzbar
        private static bool ContainsPasskeySecret(string result, PwDatabase db)
        {
            if (result == null || result.IndexOf("PRIVATE KEY", StringComparison.Ordinal) < 0) return false;
            if (db == null || db.RootGroup == null) return false;
            foreach (PwEntry entry in db.RootGroup.GetEntries(true))
                foreach (KeyValuePair<string, ProtectedString> kv in entry.Strings)
                {
                    if (!IsPasskeySecret(kv.Key)) continue;
                    string secret = kv.Value.ReadString().Trim();
                    if (secret.Length > 0 && result.IndexOf(secret, StringComparison.Ordinal) >= 0) return true;
                }
            return false;
        }

        // Kopie ohne den privaten Schlüssel zum Auflösen der Platzhalter; ohne Passkey der Eintrag selbst
        private static PwEntry WithoutPasskeySecret(PwEntry pwe)
        {
            if (pwe == null) return null;
            var names = new List<string>();
            foreach (KeyValuePair<string, ProtectedString> kv in pwe.Strings)
                if (IsPasskeySecret(kv.Key)) names.Add(kv.Key);
            if (names.Count == 0) return pwe;
            PwEntry copy = pwe.CloneDeep();
            foreach (string name in names) copy.Strings.Remove(name);
            return copy;
        }

        /// <summary>
        /// Wert wird beim Ausfüllen berechnet (Platzhalter wie {TIMEOTP}, außer einer reinen Referenz über die UUID, die
        /// WriteThrough ins Original schreibt). Beim Aktualisieren nicht überschreiben: Sonst stünde danach der einmal
        /// berechnete Wert im Eintrag und der Platzhalter wäre verloren (#66).
        /// </summary>
        public static bool IsComputed(PwEntry pwe, string value, PwDatabase db)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf('{') < 0 || UuidReference.IsMatch(value)) return false;
            return Resolve(pwe, value, db) != value;
        }

        // {Name} oder {Name:…} mit einem Namen, den KeePass als Platzhalter kennt; Groß-/Kleinschreibung egal
        private static readonly Regex KnownPlaceholder = new Regex(
            @"\{(?:(?:REF|S|C|CMD|T-[A-Z0-9_-]+|CLIPBOARD-SET|PICKCHARS|PICKFIELD|NEWPASSWORD|HMACOTP|URL|BASE|VKEY|VKEY-NX|VKEY-EX"
            + @"|DELAY|APPACTIVATE|BEEP)\:[^}]*\}"
            + @"|(?:TITLE|USERNAME|PASSWORD|PASSWORD_ENC|URL|NOTES|BASE|UUID|TIMEOTP|HMACOTP|TOTP|NEWPASSWORD|PICKCHARS|PICKFIELD"
            + @"|CLIPBOARD|APPDIR|DOCDIR|INTERNETEXPLORER|FIREFOX|GOOGLECHROME|EDGE|SAFARI|OPERA|GROUP[A-Z_]*|DT_[A-Z_]+|DB_[A-Z_]+"
            + @"|ENV_[A-Z0-9_]+|EXPIRYTIME[A-Z_]*|CREATIONTIME[A-Z_]*|LASTMODIFICATIONTIME[A-Z_]*|LASTACCESSTIME[A-Z_]*|TAGS|HOSTNAME"
            + @"|USERDOMAIN|USERNAME_ENC)\})",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static PwDatabase _probeDb;
        private static PwEntry _probeEntry;

        /// <summary>
        /// Wert enthält einen KeePass-Platzhalter, den KeePass beim Ausfüllen ersetzen würde, auch wenn er heute noch ins
        /// Leere zeigt ({REF:…} ohne Treffer, {S:…} ohne Feld). Gewöhnliche geschweifte Klammern ("a{b}c") gelten nicht.
        /// Zusätzlich zur Namensliste: Auflösen an einem leeren Eintrag, damit auch künftige Platzhalter erkannt werden.
        /// </summary>
        public static bool ContainsPlaceholder(string value)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf('{') < 0) return false;
            if (KnownPlaceholder.IsMatch(value)) return true;
            try
            {
                if (_probeDb == null)
                {
                    var db = new PwDatabase();
                    db.New(new KeePassLib.Serialization.IOConnectionInfo { Path = "probe.kdbx" }, new KeePassLib.Keys.CompositeKey());
                    var entry = new PwEntry(true, true);
                    db.RootGroup.AddEntry(entry, true);
                    _probeEntry = entry;
                    _probeDb = db;
                }
                return SprEngine.Compile(value, new SprContext(_probeEntry, _probeDb, BrowserFlags, false, false)) != value;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// Neuer Wert aus dem Browser: Platzhalter sind nur erlaubt, wenn genau dieser Wert schon so gespeichert ist (die
        /// Erweiterung schickt gespeicherte Werte beim Bearbeiten unverändert zurück). Sonst PlaceholderRejectedException.
        /// </summary>
        public static void RejectNewPlaceholder(string value, params string[] storedValues)
        {
            if (!ContainsPlaceholder(value)) return;
            if (storedValues != null)
                foreach (string stored in storedValues)
                    if (stored != null && stored == value) return;
            throw new PlaceholderRejectedException();
        }

        /// <summary>
        /// Ziel einer Referenz im ganzen Wert: Eintrag und Feldname, sonst null. Folgt Ketten (Referenz auf eine
        /// Referenz) bis zum Eintrag, der den Wert wirklich enthält, wie KeePassXC (BrowserService::updateEntry).
        /// </summary>
        public static PwEntry FindTarget(PwEntry pwe, string fieldName, PwDatabase db, out string targetField)
        {
            targetField = null;
            PwEntry current = pwe;
            string field = fieldName;
            for (int depth = 0; depth < 12; depth++)
            {
                Match m = UuidReference.Match(current.Strings.ReadSafe(field));
                if (!m.Success) return current == pwe ? null : SetTarget(current, field, out targetField);
                PwEntry next = db.RootGroup.FindEntry(new PwUuid(MemUtil.HexStringToByteArray(m.Groups[2].Value)), true);
                if (next == null || next == pwe) return null;
                current = next;
                field = FieldOf(m.Groups[1].Value[0]);
            }
            return null;
        }

        private static PwEntry SetTarget(PwEntry entry, string field, out string targetField)
        {
            targetField = field;
            return entry;
        }

        private static string FieldOf(char wanted)
        {
            switch (wanted)
            {
                case 'T': return PwDefs.TitleField;
                case 'U': return PwDefs.UserNameField;
                case 'P': return PwDefs.PasswordField;
                case 'A': return PwDefs.UrlField;
                default: return PwDefs.NotesField;
            }
        }

        /// <summary>
        /// Neuer Wert für ein Feld, das eine Referenz sein kann: Die Referenz bleibt, der Wert landet im Original.
        /// true, wenn er dort geschrieben wurde (oder schon stand); false, wenn das Feld keine auflösbare Referenz ist.
        /// </summary>
        public static bool WriteThrough(PwEntry pwe, string fieldName, string newValue, PwDatabase db, bool protect)
        {
            string targetField;
            PwEntry target = FindTarget(pwe, fieldName, db, out targetField);
            if (target == null) return false;
            if (target.Strings.ReadSafe(targetField) == newValue) return true;
            target.CreateBackup(db);
            ProtectedString old = target.Strings.Get(targetField);
            target.Strings.Set(targetField, new ProtectedString(old != null ? old.IsProtected : protect, newValue));
            if (targetField == PwDefs.PasswordField) HibpChecker.Invalidate(target);
            target.Touch(true, false);
            return true;
        }
    }

    /// <summary>
    /// Wert aus dem Browser enthält einen KeePass-Platzhalter ({REF:…}, {S:…}, {TITLE} …): wird nicht gespeichert.
    /// Die Meldung beginnt mit PLACEHOLDER_REJECTED, daran erkennt die Erweiterung den Grund.
    /// </summary>
    public class PlaceholderRejectedException : ArgumentException
    {
        public const string Code = "PLACEHOLDER_REJECTED";

        public PlaceholderRejectedException()
            : base(Code + ": Values from the browser must not contain KeePass placeholders such as {REF:…}.")
        {
        }
    }
}
