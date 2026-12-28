using System;
using System.Collections.Generic;
using KeePassLib;
using KeePassLib.Security;

namespace KeePassFerry
{
    internal enum EntrySecret { Passkey, Otp }

    /// <summary>
    /// Passkey oder Einmalcode-Schlüssel eines Eintrags in einen anderen Eintrag übertragen oder entfernen, auch zwischen
    /// zwei Datenbanken. Übertragen werden nur die Felder selbst (KPEX_PASSKEY_* bzw. "otp" und TimeOtp-*), Titel,
    /// Benutzername und Adresse des Ziels bleiben. Vor jeder Änderung kommt der alte Stand in den Verlauf.
    /// </summary>
    internal static class EntryTransfer
    {
        private const string PasskeyPrefix = "KPEX_PASSKEY_";
        private const string PasskeyCredentialId = "KPEX_PASSKEY_CREDENTIAL_ID";

        /// <summary>Vollständig lesbar, lässt sich also kopieren, ausschneiden und entfernen</summary>
        internal static bool Has(PwEntry entry, EntrySecret kind)
        {
            if (entry == null) return false;
            if (kind == EntrySecret.Passkey) return !string.IsNullOrEmpty(entry.Strings.ReadSafe(PasskeyCredentialId));
            return OtpSync.FromUri(entry.Strings.ReadSafe(Totp.OtpField)) != null || OtpSync.FromNative(entry.Strings) != null;
        }

        /// <summary>Einfügen würde vorhandene Felder überschreiben, auch solche in einem anderen Format</summary>
        internal static bool WouldReplace(PwEntry target, EntrySecret kind)
        {
            foreach (string name in FieldNames(target, kind))
                if (!target.Strings.GetSafe(name).IsEmpty) return true;
            return false;
        }

        internal static void Write(PwEntry source, PwEntry target, PwDatabase targetDb, EntrySecret kind)
        {
            target.CreateBackup(targetDb);
            foreach (string name in FieldNames(target, kind)) target.Strings.Remove(name);
            foreach (string name in FieldNames(source, kind))
            {
                // "otp" im Format eines anderen Plugins bleibt zurück, der Schlüssel steht dann in TimeOtp-*
                if (name == Totp.OtpField && OtpSync.FromUri(source.Strings.ReadSafe(name)) == null) continue;
                ProtectedString value = source.Strings.Get(name);
                target.Strings.Set(name, value.WithProtection(value.IsProtected));
            }
            if (kind == EntrySecret.Otp) CopySyncMark(source, target);
            target.Touch(true, false);
        }

        internal static void Remove(PwEntry entry, PwDatabase db, EntrySecret kind)
        {
            entry.CreateBackup(db);
            foreach (string name in FieldNames(entry, kind)) entry.Strings.Remove(name);
            if (kind == EntrySecret.Otp) entry.CustomData.Remove(OtpSync.SyncedKey);
            entry.Touch(true, false);
        }

        // Merker des Abgleichs von "otp" und TimeOtp-* gehört zum Schlüssel
        private static void CopySyncMark(PwEntry source, PwEntry target)
        {
            string mark = source.CustomData.Get(OtpSync.SyncedKey);
            if (string.IsNullOrEmpty(mark)) target.CustomData.Remove(OtpSync.SyncedKey);
            else target.CustomData.Set(OtpSync.SyncedKey, mark);
        }

        private static List<string> FieldNames(PwEntry entry, EntrySecret kind)
        {
            var names = new List<string>();
            foreach (KeyValuePair<string, ProtectedString> kv in entry.Strings)
            {
                bool match = kind == EntrySecret.Passkey
                    ? kv.Key.StartsWith(PasskeyPrefix, StringComparison.Ordinal)
                    : kv.Key == Totp.OtpField || kv.Key.StartsWith(OtpSync.NativePrefix, StringComparison.Ordinal);
                if (match) names.Add(kv.Key);
            }
            return names;
        }
    }
}
