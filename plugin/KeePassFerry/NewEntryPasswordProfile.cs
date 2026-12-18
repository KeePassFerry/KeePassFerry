using System;
using System.Collections.Generic;
using KeePassLib.Cryptography.PasswordGenerator;

namespace KeePassFerry
{
    /// <summary>
    /// Das KeePass-Profil "(Automatisch generierte Passwörter für neue Einträge)" für den Generator der Erweiterung.
    /// Aufteilung in Zeichenarten und zusätzliche Zeichen wie im Dialog "Passwort-Generator-Optionen" von KeePass.
    /// </summary>
    public class NewEntryPasswordProfile
    {
        // false: in KeePass auf Muster oder eigenen Algorithmus gestellt, die übrigen Werte gelten dann nicht
        public bool charSet;
        public int length;
        public string[] sets;
        public string include;
        public string exclude;
        public bool noLookAlikes;
        public bool noRepeat;

        public const int MaxLength = 1000;

        private static readonly KeyValuePair<string, string>[] Sets =
        {
            new KeyValuePair<string, string>("upper", PwCharSet.UpperCase),
            new KeyValuePair<string, string>("lower", PwCharSet.LowerCase),
            new KeyValuePair<string, string>("digit", PwCharSet.Digits),
            new KeyValuePair<string, string>("minus", "-"),
            new KeyValuePair<string, string>("underline", "_"),
            new KeyValuePair<string, string>("space", " "),
            new KeyValuePair<string, string>("special", PwCharSet.Special),
            new KeyValuePair<string, string>("brackets", PwCharSet.Brackets),
            new KeyValuePair<string, string>("latin1", PwCharSet.Latin1S)
        };

        public static NewEntryPasswordProfile From(PwProfile profile)
        {
            PwCharSet rest = new PwCharSet(profile.CharSet.ToString());
            List<string> found = new List<string>();
            foreach (KeyValuePair<string, string> set in Sets)
                if (rest.RemoveIfAllExist(set.Value)) found.Add(set.Key);

            return new NewEntryPasswordProfile
            {
                charSet = profile.GeneratorType == PasswordGeneratorType.CharSet,
                length = (int)Math.Min(profile.Length, MaxLength),
                sets = found.ToArray(),
                include = rest.ToString(),
                exclude = profile.ExcludeCharacters ?? "",
                noLookAlikes = profile.ExcludeLookAlike,
                noRepeat = profile.NoRepeatingCharacters
            };
        }

        /// <summary>
        /// Werte in das Profil übernehmen. false: ungültig oder das Profil ist in KeePass nicht auf Zeichensatz gestellt.
        /// </summary>
        public bool ApplyTo(PwProfile profile)
        {
            if (profile.GeneratorType != PasswordGeneratorType.CharSet || length < 1 || length > MaxLength) return false;

            PwCharSet chars = new PwCharSet("");
            foreach (KeyValuePair<string, string> set in Sets)
                if (sets != null && Array.IndexOf(sets, set.Key) >= 0) chars.Add(set.Value);
            chars.Add(include ?? "");
            if (chars.Size == 0) return false;

            profile.CharSet = chars;
            profile.Length = (uint)length;
            profile.ExcludeCharacters = exclude ?? "";
            profile.ExcludeLookAlike = noLookAlikes;
            profile.NoRepeatingCharacters = noRepeat;
            return true;
        }
    }
}
