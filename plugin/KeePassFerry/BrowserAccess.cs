using System.Collections.Generic;
using System.Linq;
using KeePassFerry.Models;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;
using KeePassLib;
using KeePassLib.Utility;

namespace KeePassFerry
{
    /// <summary>
    /// Freigabe für den Browser: Jede Gruppe und jeder Eintrag hat eine eigene Einstellung „im Browser anbieten“
    /// (Standard: ja). Angeboten wird ein Eintrag nur, wenn er selbst und alle Gruppen über ihm freigegeben sind
    /// (wie KeePassXC: Gruppe „Hide entries from browser extension“, Eintrag „Hide this entry from the browser extension“).
    /// Die eigene Einstellung bleibt erhalten, solange eine übergeordnete Gruppe gesperrt ist.
    /// Gruppe: CustomData <see cref="GroupHiddenKey"/>; Eintrag: Matcher <see cref="EntryMatcherType.Hide"/> in seiner Konfiguration.
    /// </summary>
    internal static class BrowserAccess
    {
        internal const string GroupHiddenKey = "KeePassFerry.HideFromBrowser";

        internal static bool IsGroupHiddenItself(PwGroup group)
        {
            return group != null && group.CustomData.Get(GroupHiddenKey) == "true";
        }

        internal static void SetGroupHidden(PwGroup group, bool hidden)
        {
            if (hidden) group.CustomData.Set(GroupHiddenKey, "true");
            else group.CustomData.Remove(GroupHiddenKey);
        }

        /// <summary>Erste gesperrte Gruppe ab <paramref name="group"/> aufwärts (sie selbst eingeschlossen), sonst null</summary>
        internal static PwGroup BlockingGroup(PwGroup group)
        {
            for (PwGroup g = group; g != null; g = g.ParentGroup)
                if (IsGroupHiddenItself(g)) return g;
            return null;
        }

        internal static bool IsEntryHiddenItself(PwEntry entry)
        {
            // Fehlerhafte Einstellungen meldet die Suche nach Adressen, hier kein Hinweisfenster
            var configErrors = new List<string>();
            var conf = entry.GetFerryConfigNormalised(ref configErrors, MatchAccuracySettings.Default);
            return conf != null && conf.MatcherConfigs != null
                && conf.MatcherConfigs.Any(mc => mc != null && mc.MatcherType == EntryMatcherType.Hide);
        }

        internal static void SetEntryHidden(PwEntry entry, bool hidden)
        {
            var conf = entry.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            var list = (conf.MatcherConfigs ?? new EntryMatcherConfig[0]).Where(mc => mc != null).ToList();
            list.RemoveAll(mc => mc.MatcherType == EntryMatcherType.Hide);
            if (hidden) list.Add(new EntryMatcherConfig { MatcherType = EntryMatcherType.Hide });
            conf.MatcherConfigs = list.ToArray();
            entry.SetFerryConfig(conf);
        }

        /// <summary>Liegt der Eintrag in einer gesperrten Gruppe? (eigene Einstellung des Eintrags zählt hier nicht)</summary>
        internal static bool IsBlockedByGroup(PwEntry entry)
        {
            return BlockingGroup(entry.ParentGroup) != null;
        }

        /// <summary>Für den Browser gesperrt: durch eine Gruppe oder durch die eigene Einstellung des Eintrags</summary>
        internal static bool IsBlocked(PwEntry entry)
        {
            return IsBlockedByGroup(entry) || IsEntryHiddenItself(entry);
        }

        /// <summary>Eintrag, den der Browser sehen darf; gelöschte (Papierkorb) nur mit includeDeleted</summary>
        internal static PwEntry FindEntry(PwDatabase db, PwUuid uuid, bool includeDeleted = false)
        {
            PwEntry entry = db.RootGroup.FindEntry(uuid, true);
            if (entry == null || IsBlocked(entry)) return null;
            return !includeDeleted && db.RecycleBinEnabled && IsInRecycleBin(db, entry) ? null : entry;
        }

        internal static bool IsInRecycleBin(PwDatabase db, PwEntry entry)
        {
            for (PwGroup g = entry.ParentGroup; g != null; g = g.ParentGroup)
                if (g.Uuid.Equals(db.RecycleBinUuid)) return true;
            return false;
        }

        /// <summary>Vor jeder Änderung aus dem Browser: schreibgeschützte Datenbank ablehnen, bevor sich etwas ändert</summary>
        internal static void RejectReadOnly(PwDatabase db)
        {
            if (FerryService.IsDatabaseReadOnly(db, true)) throw new DatabaseReadOnlyException();
        }

        internal static PwGroup FindGroup(PwDatabase db, PwUuid uuid)
        {
            PwGroup group = db.RootGroup.Uuid.Equals(uuid) ? db.RootGroup : db.RootGroup.FindGroup(uuid, true);
            return group == null || BlockingGroup(group) != null ? null : group;
        }

        /// <summary>
        /// Frühere Freigabe genau einer Gruppe (Kee „Home group“, DatabaseConfig.RootUUID) einmalig in Sperren umwandeln,
        /// sodass der Browser danach dieselben Einträge sieht: Gruppen neben dem Weg zur freigegebenen Gruppe werden
        /// gesperrt, Einträge direkt in den Gruppen auf diesem Weg einzeln. Gibt die Anzahl gesperrter Gruppen und
        /// Einträge zurück, -1 wenn nichts umzustellen war.
        /// </summary>
        internal static int MigrateSharedGroup(PwDatabase db)
        {
            DatabaseConfig conf = db.GetFerryConfig();
            if (string.IsNullOrWhiteSpace(conf.RootUUID)) return -1;

            PwGroup shared = null;
            if (conf.RootUUID.Length == 32)
            {
                try { shared = db.RootGroup.FindGroup(new PwUuid(MemUtil.HexStringToByteArray(conf.RootUUID)), true); }
                catch { shared = null; }
            }

            int changed = 0;
            if (shared != db.RootGroup)
            {
                // Freigegebene Gruppe gelöscht: der Browser sah bisher nichts, also alles sperren
                var path = new List<PwGroup>();
                for (PwGroup g = shared; g != null; g = g.ParentGroup) path.Add(g);
                var onPath = new HashSet<PwGroup>(path);
                IEnumerable<PwGroup> ancestors = shared == null ? new[] { db.RootGroup } : path.Skip(1);
                foreach (PwGroup ancestor in ancestors)
                {
                    foreach (PwGroup child in ancestor.Groups)
                    {
                        if (onPath.Contains(child) || IsGroupHiddenItself(child)) continue;
                        SetGroupHidden(child, true);
                        changed++;
                    }
                    foreach (PwEntry entry in ancestor.Entries)
                    {
                        if (IsEntryHiddenItself(entry)) continue;
                        SetEntryHidden(entry, true);
                        changed++;
                    }
                }
            }

            conf.RootUUID = null;
            db.SetFerryConfig(conf);
            return changed;
        }
    }

    /// <summary>
    /// Änderung aus dem Browser an einer schreibgeschützten Datenbank: wird nicht ausgeführt.
    /// Die Meldung beginnt mit DATABASE_READ_ONLY, daran erkennt die Erweiterung den Grund.
    /// </summary>
    public class DatabaseReadOnlyException : System.InvalidOperationException
    {
        public const string Code = "DATABASE_READ_ONLY";

        public DatabaseReadOnlyException() : base(Code + ": The database is read-only, the change was not saved.")
        {
        }
    }
}
