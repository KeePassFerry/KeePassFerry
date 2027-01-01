using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Jayrock.Json;
using Jayrock.Json.Conversion;
using KeePass.App.Configuration;

namespace KeePassFerry
{
    /// <summary>Datenbank aus der Liste im Reiter „Datenbanken“ der Optionen</summary>
    internal sealed class UnlockDatabase
    {
        internal string Path { get; private set; }

        /// <summary>Beim Start von KeePass und nach dem Sperren mit entsperren; sonst bleibt ihr Tab gesperrt</summary>
        internal bool AutoUnlock { get; set; }

        /// <summary>Mit Windows Hello entsperren</summary>
        internal bool Hello { get; set; }

        /// <summary>Änderungszeit (UTC) des Masterpassworts, zu dem der gespeicherte Schlüssel gehört; MinValue: keiner gespeichert</summary>
        internal DateTime KeyChanged { get; set; }

        internal UnlockDatabase(string path)
        {
            Path = UnlockList.FullPath(path);
        }

        internal string Name
        {
            get { return System.IO.Path.GetFileName(Path); }
        }

        internal string Folder
        {
            get { return System.IO.Path.GetDirectoryName(Path) ?? ""; }
        }

        /// <summary>Kennung für den gespeicherten Schlüssel, aus dem Pfad ohne Groß- und Kleinschreibung</summary>
        internal string Id
        {
            get
            {
                byte[] hash = FerryCrypto.Sha256(Encoding.UTF8.GetBytes(Path.ToUpperInvariant()));
                return BitConverter.ToString(hash, 0, 16).Replace("-", "").ToLowerInvariant();
            }
        }

        internal UnlockDatabase Clone()
        {
            return (UnlockDatabase)MemberwiseClone();
        }
    }

    /// <summary>
    /// Datenbanken, die KeePassFerry gemeinsam entsperrt, in der Reihenfolge der Tabs. Gespeichert in der Konfiguration von
    /// KeePass. Datenbanken aus KeeLiveSync gehören nicht dazu, die entsperrt KeeLiveSync. Nur im UI-Thread benutzen.
    /// </summary>
    internal static class UnlockList
    {
        internal const string ConfigKey = "KeePassFerry.UnlockDatabases";

        private static readonly string KeeLiveSyncFolder = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeeLiveSync") + System.IO.Path.DirectorySeparatorChar;

        private static AceCustomConfig _config;
        private static List<UnlockDatabase> _items = new List<UnlockDatabase>();

        internal static List<UnlockDatabase> All
        {
            get { return _items.ToList(); }
        }

        internal static void Load(AceCustomConfig config)
        {
            _config = config;
            _items = Parse(config.GetString(ConfigKey, ""));
        }

        /// <summary>Liste übernehmen; das Speichern der KeePass-Konfiguration löst der Aufrufer aus</summary>
        internal static void Save(IEnumerable<UnlockDatabase> items)
        {
            _items = items.ToList();
            if (_config != null) _config.SetString(ConfigKey, _items.Count == 0 ? null : Format(_items));
        }

        internal static UnlockDatabase Find(string path)
        {
            return _items.FirstOrDefault(d => Same(d.Path, path));
        }

        internal static string Format(IEnumerable<UnlockDatabase> items)
        {
            var array = new JsonArray();
            foreach (UnlockDatabase d in items)
                array.Add(new JsonObject
                {
                    { "path", d.Path },
                    { "auto", d.AutoUnlock },
                    { "hello", d.Hello },
                    { "key", d.KeyChanged == DateTime.MinValue ? "" : d.KeyChanged.ToString("o", CultureInfo.InvariantCulture) }
                });
            return JsonConvert.ExportToString(array);
        }

        internal static List<UnlockDatabase> Parse(string json)
        {
            var items = new List<UnlockDatabase>();
            if (string.IsNullOrEmpty(json)) return items;
            try
            {
                foreach (object o in (JsonArray)JsonConvert.Import(typeof(JsonArray), json))
                {
                    var entry = (JsonObject)o;
                    var path = entry["path"] as string;
                    if (string.IsNullOrEmpty(path)) continue;
                    var d = new UnlockDatabase(path)
                    {
                        AutoUnlock = true.Equals(entry["auto"]),
                        Hello = true.Equals(entry["hello"])
                    };
                    DateTime changed;
                    if (DateTime.TryParse(entry["key"] as string, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out changed))
                        d.KeyChanged = changed;
                    if (items.Any(x => Same(x.Path, d.Path))) continue;
                    items.Add(d);
                }
            }
            catch (Exception)
            {
                // von Hand geänderte Konfiguration: bis hierhin gelesene Einträge behalten
            }
            return items;
        }

        /// <summary>Datei, die KeeLiveSync mit OneDrive abgleicht (liegt in dessen Ordner)</summary>
        internal static bool BelongsToKeeLiveSync(string path)
        {
            return FullPath(path).StartsWith(KeeLiveSyncFolder, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Same(string a, string b)
        {
            return !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
                string.Equals(FullPath(a), FullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        internal static string FullPath(string path)
        {
            try
            {
                return System.IO.Path.GetFullPath(path);
            }
            catch (Exception)
            {
                // Adresse im Netz (http, ftp …) oder ungültiger Pfad
                return path ?? "";
            }
        }
    }
}
