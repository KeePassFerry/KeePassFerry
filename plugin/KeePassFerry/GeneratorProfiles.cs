using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KeePass;
using KeePass.App.Configuration;
using KeePass.Util;
using KeePassLib.Cryptography.PasswordGenerator;
using KeePassLib.Security;

namespace KeePassFerry
{
    /// <summary>
    /// Eigene Profile des Passwortgenerators von KeePass, nur zum Lesen und Erzeugen. Hier wird nichts in den
    /// Einstellungen von KeePass geändert, auch nicht das zuletzt benutzte Profil: KeePass 2.62 deaktiviert Profile, die
    /// außerhalb seines eigenen Dialogs geändert wurden.
    /// </summary>
    internal static class GeneratorProfiles
    {
        /// <summary>Vom Nutzer angelegte Profile in der Reihenfolge von KeePass, ohne die eingebauten</summary>
        internal static List<PwProfile> Own()
        {
            return OwnOf(PwGeneratorUtil.GetAllProfiles(true));
        }

        internal static List<PwProfile> OwnOf(IEnumerable<PwProfile> all)
        {
            return all.Where(p => !string.IsNullOrEmpty(p.Name) && !PwGeneratorUtil.IsBuiltInProfile(p.Name)).ToList();
        }

        /// <summary>
        /// False, wenn KeePass die Profile beim Start deaktiviert hat, weil sie nicht freigegeben sind (Schaltfläche mit
        /// dem Schild im Passwortgenerator). KeePass-Versionen ohne diese Prüfung haben die Eigenschaft nicht.
        /// </summary>
        internal static bool Enabled()
        {
            PropertyInfo enabled = typeof(AcePasswordGenerator).GetProperty("ProfilesEnabled");
            return enabled == null || (bool)enabled.GetValue(Program.Config.PasswordGenerator, null);
        }

        internal static PwProfile Find(IEnumerable<PwProfile> profiles, string name)
        {
            return profiles.FirstOrDefault(p => p.Name == name);
        }

        /// <summary>Passwort nach dem Profil; null, wenn KeePass damit keines erzeugen kann (z. B. ungültiges Muster)</summary>
        internal static string Generate(PwProfile profile, CustomPwGeneratorPool pool)
        {
            if (profile == null) return null;
            ProtectedString password;
            // Kopie: ein eigener Algorithmus kann sein Profil beim Erzeugen verändern
            PwgError error = PwGenerator.Generate(out password, profile.CloneDeep(), null, pool);
            if (error != PwgError.Success || password == null || password.IsEmpty) return null;
            return password.ReadString();
        }
    }
}
