using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using KeePass.App;
using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Security;

namespace KeePassFerry
{
    /// <summary>
    /// Prüft Passwörter bei "Have I Been Pwned" (nur wenn eingeschaltet, KeePassFerry.Hibp.Enabled).
    /// k-Anonymität: gesendet werden nur die ersten 5 Zeichen des SHA-1-Hashes, verglichen wird lokal.
    ///
    /// Wie "HIBP Offline Check": Das Ergebnis steht nur als Status im gemeinsamen Feld (Name und Texte aus dessen
    /// Optionen) und wird nur geschrieben, wenn es sich ändert; das Änderungsdatum bleibt. Prüfzeitpunkte stehen nie in
    /// der Datenbank, sondern in der KeePass-Konfiguration dieses Windows-Kontos (sonst änderte jede Prüfung jedes Kontos
    /// die gemeinsame Datei, und Synchronisieren meldete Änderungen, die niemand gemacht hat).
    ///
    /// Geprüft wird nur bei Ereignissen, kein Zeitgeber: Datenbank geöffnet oder gespeichert (auch nach dem
    /// Zusammenführen von außen), Eintrag in KeePass gespeichert, Einschalten, von Hand. Dann die Einträge, die seit der
    /// letzten Prüfung geändert wurden (Änderungsdatum, auch von der App, die geändert hat); alle, wenn die letzte
    /// Komplettprüfung älter als 30 Tage ist oder die Prüfung neu eingeschaltet wurde. Ausgenommene Einträge
    /// (ExcludedText) werden nicht geprüft und nie überschrieben.
    ///
    /// Abbruch (Netz weg, KeePass zu, Datenbank gesperrt) ist unkritisch: Die Zeitpunkte rücken nur nach einem
    /// vollständigen Durchlauf vor, ein Fehler wird nie als "sicher" eingetragen.
    /// </summary>
    internal sealed class HibpChecker : IDisposable
    {
        internal const string ConfigEnabled = "KeePassFerry.Hibp.Enabled";
        // Frühere Versionen schrieben Prüfzeitpunkt und Fundzeitpunkt in die CustomData jedes Eintrags; beim Öffnen
        // einmalig übernommen (Fundzeitpunkt) und entfernt
        private const string LegacyCheckedKey = "KeePassFerry.HibpChecked";
        private const string LegacyLeakedAtKey = "KeePassFerry.HibpLeakedAt";
        // Zeitpunkt des letzten Einschaltens: danach einmal alles prüfen
        private const string ConfigEnabledAt = "KeePassFerry.Hibp.EnabledAt";
        // Pro Datenbank (pro Windows-Konto, nicht in der Datenbank): "1" prüfen, "0" nicht; fehlt der Wert, ist noch
        // nicht entschieden und die Datenbank wird nicht geprüft (Tipp in der Erweiterung, Haken in den Optionen)
        private const string ConfigDbPrefix = "KeePassFerry.Hibp.Db.";
        // Pro Datenbank: letzte Prüfung, letzte Komplettprüfung (ISO, UTC) und wann ein Fund in diesem Konto zuerst
        // gesehen wurde ("uuid=zeit;…", für den Hinweis "neu gefunden" im Popup)
        private const string ConfigLastRunPrefix = "KeePassFerry.Hibp.LastRun.";
        private const string ConfigLastFullPrefix = "KeePassFerry.Hibp.LastFull.";
        private const string ConfigSeenPrefix = "KeePassFerry.Hibp.Seen.";
        // Pro Datenbank: geprüfte Eintragsstände (je 8 Bytes aus Eintrag-ID und Änderungsdatum, Base64). Fällig ist jeder
        // Eintrag, dessen Stand fehlt, auch wenn sein Änderungsdatum älter als die letzte Prüfung ist (beim
        // Zusammenführen behält ein Eintrag das Datum der App, die ihn geändert hat)
        private const string ConfigCheckedPrefix = "KeePassFerry.Hibp.Checked.";
        // Erster Start mit Prüfung pro Datenbank: Datenbanken mit vorhandenen Prüfergebnissen bleiben eingeschaltet
        private const string ConfigPerDb = "KeePassFerry.Hibp.PerDb";
        private const string RangeUrl = "https://api.pwnedpasswords.com/range/";
        private static readonly TimeSpan FullCheckAfter = TimeSpan.FromDays(30);
        private const int BatchSize = 40;
        private const int RetryAfterFailureMs = 10 * 60 * 1000;
        private const int RequestTimeoutMs = 10000;
        private const int MaxParallel = 4;
        private const int MaxResponseLines = 10000;

        private readonly IPluginHost _host;
        private volatile bool _busy;
        private bool _rerun;
        private bool _disposed;
        // Laufender Durchlauf: noch zu prüfende Einträge, je Datenbank Beginn und ob komplett
        private readonly List<Item> _queue = new List<Item>();
        private readonly Dictionary<PwDatabase, RunInfo> _run = new Dictionary<PwDatabase, RunInfo>();
        // Datenbanken mit geändertem Status; gespeichert wird am Ende des Durchlaufs
        private readonly HashSet<PwDatabase> _pendingSave = new HashSet<PwDatabase>();
        // Für die Anzeige in der Erweiterung: letzter Verbindungsfehler (UTC)
        private DateTime _lastFailure = DateTime.MinValue;
        private int _queuedTotal;

        private sealed class Item
        {
            public PwDatabase Db;
            public PwEntry Entry;
            public string Hash;
            public int Count = -1;
        }

        private sealed class RunInfo
        {
            public DateTime Started;
            public bool Full;
            // Geprüfte Stände dieser Datenbank (wird nach jedem Paket gespeichert)
            public HashSet<ulong> Checked;
        }

        private readonly bool _migrationSession;

        internal HibpChecker(IPluginHost host)
        {
            _host = host;
            _migrationSession = !host.CustomConfig.GetBool(ConfigPerDb, false);
            if (_migrationSession) host.CustomConfig.SetBool(ConfigPerDb, true);
        }

        internal bool Enabled
        {
            get { return _host.CustomConfig.GetBool(ConfigEnabled, false); }
            set
            {
                SetEnabledState(value);
                if (value) Kick();
            }
        }

        // Nur die Einstellung (aus jedem Thread); Kick muss im Oberflächen-Thread laufen
        internal void SetEnabledState(bool value)
        {
            bool was = Enabled;
            _host.CustomConfig.SetBool(ConfigEnabled, value);
            if (value && !was)
                _host.CustomConfig.SetString(ConfigEnabledAt, Iso(DateTime.UtcNow));
        }

        private DateTime EnabledAt
        {
            get { return ParseIso(_host.CustomConfig.GetString(ConfigEnabledAt, "")); }
        }

        // ---------- Auslöser (Oberflächen-Thread) ----------

        /// <summary>Prüfen, was fällig ist (nach dem Einschalten, nach dem Speichern eines Eintrags, nach Öffnen/Speichern)</summary>
        internal void Kick()
        {
            if (_disposed || !Enabled) return;
            if (_busy)
            {
                _rerun = true;
                return;
            }
            StartRun();
        }

        /// <summary>Von Hand: alle Einträge aller eingeschalteten Datenbanken jetzt prüfen</summary>
        internal void CheckAllNow()
        {
            foreach (PwDatabase db in OpenDatabases())
                _host.CustomConfig.SetString(ConfigLastFullPrefix + DbId(db), "");
            Kick();
        }

        /// <summary>Datenbank geöffnet: alte Stempel entfernen (falls vorhanden), dann prüfen</summary>
        internal void OnDatabaseOpened(PwDatabase db)
        {
            try
            {
                RemoveLegacyStamps(db);
            }
            catch (Exception)
            {
                // beim nächsten Öffnen erneut
            }
            Kick();
        }

        /// <summary>
        /// Vor dem Schreiben (auch nach dem Zusammenführen von außen): alte Stempel entfernen, falls sie über eine
        /// unbereinigte Fassung (Gerät mit älterem KeePassFerry, Zwischenversion) zurückgekommen sind. Sie fehlen so in
        /// dieser Datei, ohne eigenes Speichern (das würde mit einem Gerät, das sie wieder einbringt, hin und her gehen)
        /// </summary>
        internal void OnDatabaseSaving(PwDatabase db)
        {
            try
            {
                StripLegacyStamps(db);
            }
            catch (Exception)
            {
                // beim nächsten Speichern erneut
            }
        }

        /// <summary>Datenbank gespeichert (auch nach dem Zusammenführen von außen): Geändertes prüfen</summary>
        internal void OnDatabaseSaved(PwDatabase db)
        {
            Kick();
        }

        /// <summary>Passwort über KeePassFerry geändert: alter Status gilt nicht mehr (Ausnahme bleibt)</summary>
        internal static void Invalidate(PwEntry entry)
        {
            if (!HibpStatus.IsExcluded(entry)) entry.Strings.Remove(HibpStatus.ColumnName);
        }

        /// <summary>
        /// Eintrag von der Prüfung ausnehmen bzw. wieder prüfen (Popup, Reiter KeePassFerry). Schreibt nur das Statusfeld,
        /// das Änderungsdatum bleibt. Wieder prüfen: Status entfernen und den Eintrag gleich prüfen.
        /// </summary>
        internal void SetExcluded(PwDatabase db, PwEntry entry, bool excluded)
        {
            if (excluded)
            {
                entry.Strings.Set(HibpStatus.ColumnName, new ProtectedString(false, HibpStatus.ExcludedText));
                ForgetSeen(db, entry);
            }
            else if (HibpStatus.IsExcluded(entry))
            {
                entry.Strings.Remove(HibpStatus.ColumnName);
                EnqueueEntry(db, entry);
            }
        }

        // ---------- Durchlauf ----------

        private void StartRun()
        {
            _queue.Clear();
            _run.Clear();
            DateTime now = DateTime.UtcNow;
            DateTime enabledAt = EnabledAt;
            foreach (PwDatabase db in OpenDatabases())
            {
                // Schreibgeschützt (z. B. nur lesend geteilt): Ergebnis ließe sich nicht speichern
                if (FerryService.IsDatabaseReadOnly(db) || !IsDatabaseEnabled(db, true)) continue;
                string id = DbId(db);
                DateTime lastFull = ParseIso(_host.CustomConfig.GetString(ConfigLastFullPrefix + id, ""));
                bool full = lastFull < enabledAt || now - lastFull > FullCheckAfter;
                // Komplett: von vorn (gelöschte Einträge fallen so aus der Liste)
                HashSet<ulong> checkedStates = full ? new HashSet<ulong>() : LoadChecked(db);
                _run[db] = new RunInfo { Started = now, Full = full, Checked = checkedStates };
                foreach (PwEntry e in CheckableEntries(db))
                {
                    if (checkedStates.Contains(StateOf(e))) continue;
                    _queue.Add(new Item { Db = db, Entry = e, Hash = Sha1Hex(e.Strings.ReadSafe(PwDefs.PasswordField)) });
                }
            }
            _queuedTotal = _queue.Count;
            ProcessNext();
        }

        // Ein Eintrag außer der Reihe (wieder prüfen)
        private void EnqueueEntry(PwDatabase db, PwEntry entry)
        {
            string pw = entry.Strings.ReadSafe(PwDefs.PasswordField);
            if (!Enabled || pw.Length == 0 || pw.IndexOf("{REF:", StringComparison.OrdinalIgnoreCase) >= 0) return;
            var item = new Item { Db = db, Entry = entry, Hash = Sha1Hex(pw) };
            if (_busy)
            {
                _queue.Add(item);
                return;
            }
            _queue.Clear();
            _run.Clear();
            _queue.Add(item);
            _queuedTotal = 1;
            ProcessNext();
        }

        private void ProcessNext()
        {
            if (_disposed) return;
            if (_queue.Count == 0)
            {
                FinishRun();
                return;
            }
            int n = Math.Min(BatchSize, _queue.Count);
            List<Item> batch = _queue.GetRange(0, n);
            _queue.RemoveRange(0, n);
            _busy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool failed = Lookup(batch);
                try
                {
                    _host.MainWindow.BeginInvoke(new Action(delegate { Apply(batch, failed); }));
                }
                catch (Exception)
                {
                    _busy = false;
                }
            });
        }

        // Im Oberflächen-Thread: Status nur bei Änderung schreiben, wo das Passwort inzwischen nicht geändert wurde
        private void Apply(List<Item> items, bool failed)
        {
            try
            {
                foreach (Item it in items)
                {
                    if (it.Count < 0 || !it.Db.IsOpen) continue;
                    if (HibpStatus.IsExcluded(it.Entry)) continue;
                    if (Sha1Hex(it.Entry.Strings.ReadSafe(PwDefs.PasswordField)) != it.Hash) continue;
                    bool leaked = it.Count > 0;
                    string status = leaked ? HibpStatus.LeakedText(it.Count) : HibpStatus.SecureText;
                    if (it.Entry.Strings.ReadSafe(HibpStatus.ColumnName) != status)
                    {
                        it.Entry.Strings.Set(HibpStatus.ColumnName, new ProtectedString(false, status));
                        _pendingSave.Add(it.Db);
                    }
                    if (leaked) NoteSeen(it.Db, it.Entry);
                    else ForgetSeen(it.Db, it.Entry);
                    // Dieser Stand ist geprüft (das Statusfeld ändert das Änderungsdatum nicht)
                    RunInfo info;
                    if (_run.TryGetValue(it.Db, out info)) info.Checked.Add(StateOf(it.Entry));
                }
                // Fortschritt sichern: bricht der Durchlauf ab, ist Geprüftes beim nächsten Mal nicht wieder dran
                foreach (KeyValuePair<PwDatabase, RunInfo> pair in _run)
                    if (pair.Key.IsOpen && !pair.Value.Full) SaveChecked(pair.Key, pair.Value.Checked);
            }
            catch (Exception)
            {
                failed = true;
            }

            if (failed)
            {
                // Zeitpunkte nicht vorrücken: beim nächsten Ereignis (oder in 10 Minuten) erneut
                _lastFailure = DateTime.UtcNow;
                _queue.Clear();
                _run.Clear();
                _busy = false;
                SavePending();
                RetryLater();
                return;
            }
            _lastFailure = DateTime.MinValue;
            ProcessNext();
        }

        private void FinishRun()
        {
            foreach (KeyValuePair<PwDatabase, RunInfo> pair in _run)
            {
                if (!pair.Key.IsOpen) continue;
                string id = DbId(pair.Key);
                SaveChecked(pair.Key, pair.Value.Checked);
                _host.CustomConfig.SetString(ConfigLastRunPrefix + id, Iso(pair.Value.Started));
                if (pair.Value.Full) _host.CustomConfig.SetString(ConfigLastFullPrefix + id, Iso(pair.Value.Started));
            }
            _run.Clear();
            _queuedTotal = 0;
            _busy = false;
            SavePending();
            if (_pendingSave.Count == 0)
            {
                _host.MainWindow.RefreshEntriesList();
                _host.MainWindow.UpdateUI(false, null, false, null, false, null, false);
            }
            if (_rerun)
            {
                _rerun = false;
                Kick();
            }
        }

        private void RetryLater()
        {
            var once = new System.Windows.Forms.Timer { Interval = RetryAfterFailureMs };
            once.Tick += delegate
            {
                once.Stop();
                once.Dispose();
                Kick();
            };
            once.Start();
        }

        // Geänderten Status speichern: nur wenn der Nutzer keine eigenen ungespeicherten Änderungen offen hat (sonst
        // landen sie mit seinem nächsten Speichern in der Datei, seine halbfertige Bearbeitung wird nie mitgespeichert)
        private void SavePending()
        {
            if (_pendingSave.Count == 0) return;
            _host.MainWindow.RefreshEntriesList();
            _host.MainWindow.UpdateUI(false, null, false, null, false, null, false);
            var dbs = new List<PwDatabase>(_pendingSave);
            _pendingSave.Clear();
            foreach (PwDatabase db in dbs)
            {
                if (!db.IsOpen || FerryService.IsDatabaseReadOnly(db)) continue;
                if (db.Modified) continue;
                db.Modified = true;
                try
                {
                    _host.MainWindow.SaveDatabase(db, null);
                }
                catch (Exception)
                {
                    // bleibt als geändert markiert
                }
            }
        }

        private IEnumerable<PwDatabase> OpenDatabases()
        {
            foreach (PwDocument doc in _host.MainWindow.DocumentManager.Documents)
            {
                PwDatabase db = doc.Database;
                if (db == null || !db.IsOpen || _host.MainWindow.IsFileLocked(doc)) continue;
                yield return db;
            }
        }

        // Einträge mit eigenem Passwort, nicht im Papierkorb, nicht ausgenommen
        private static IEnumerable<PwEntry> CheckableEntries(PwDatabase db)
        {
            PwGroup bin = db.RecycleBinEnabled ? db.RootGroup.FindGroup(db.RecycleBinUuid, true) : null;
            foreach (PwEntry e in db.RootGroup.GetEntries(true))
            {
                if (bin != null && (e.ParentGroup == bin || e.ParentGroup.IsContainedIn(bin))) continue;
                string pw = e.Strings.ReadSafe(PwDefs.PasswordField);
                if (pw.Length == 0 || pw.IndexOf("{REF:", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (HibpStatus.IsExcluded(e)) continue;
                yield return e;
            }
        }

        // ---------- Geprüfte Stände ----------

        // Stand eines Eintrags: ändert sich mit jeder Änderung des Eintrags (Änderungsdatum), nicht durch das Statusfeld
        internal static ulong StateOf(PwEntry e)
        {
            string text = EntryId(e) + "|" + e.LastModificationTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
            using (var sha = SHA1.Create())
                return BitConverter.ToUInt64(sha.ComputeHash(Encoding.UTF8.GetBytes(text)), 0);
        }

        private HashSet<ulong> LoadChecked(PwDatabase db)
        {
            var set = new HashSet<ulong>();
            try
            {
                byte[] raw = Convert.FromBase64String(_host.CustomConfig.GetString(ConfigCheckedPrefix + DbId(db), ""));
                for (int i = 0; i + 8 <= raw.Length; i += 8) set.Add(BitConverter.ToUInt64(raw, i));
            }
            catch (FormatException)
            {
                // unlesbar: alles gilt als ungeprüft
            }
            return set;
        }

        private void SaveChecked(PwDatabase db, HashSet<ulong> set)
        {
            var raw = new byte[set.Count * 8];
            int i = 0;
            foreach (ulong v in set)
            {
                BitConverter.GetBytes(v).CopyTo(raw, i);
                i += 8;
            }
            _host.CustomConfig.SetString(ConfigCheckedPrefix + DbId(db), Convert.ToBase64String(raw));
        }

        // ---------- Alte Stempel ----------

        /// <summary>
        /// Beim Öffnen: Prüf- und Fundzeitpunkte früherer Versionen entfernen (siehe StripLegacyStamps) und gleich
        /// speichern, wenn sonst nichts ungespeichert ist. Ohne Stempel tut es nichts.
        /// </summary>
        internal int RemoveLegacyStamps(PwDatabase db)
        {
            int changed = StripLegacyStamps(db);
            if (changed == 0) return 0;
            bool wasModified = db.Modified;
            db.Modified = true;
            if (!wasModified && _host.MainWindow != null)
                _host.MainWindow.BeginInvoke(new Action(delegate
                {
                    if (db.IsOpen && db.Modified) _host.MainWindow.SaveDatabase(db, null);
                }));
            return changed;
        }

        /// <summary>
        /// Prüf- und Fundzeitpunkte früherer Versionen aus den Einträgen (auch aus deren Chronik-Versionen) entfernen,
        /// ohne neues Änderungsdatum, ohne Chronik-Kopie und ohne die Datenbank als geändert zu markieren;
        /// Fundzeitpunkte in die Konfiguration übernehmen. Zusammenführen vereinigt die Chronik beider Seiten, deshalb
        /// auch vor jedem Speichern. Anzahl der bereinigten Einträge.
        /// </summary>
        internal int StripLegacyStamps(PwDatabase db)
        {
            if (db == null || !db.IsOpen || FerryService.IsDatabaseReadOnly(db)) return 0;
            // Entscheidung "prüfen" aus vorhandenen Ergebnissen festhalten, bevor sie verschwinden
            IsDatabaseEnabled(db, true);
            int changed = 0;
            foreach (PwEntry e in db.RootGroup.GetEntries(true))
            {
                DateTime leakedAt = ParseIso(e.CustomData.Get(LegacyLeakedAtKey));
                if (leakedAt > DateTime.MinValue && HibpStatus.StatusIsLeaked(e.Strings.ReadSafe(HibpStatus.ColumnName)))
                    NoteSeen(db, e, leakedAt);
                bool any = RemoveStamps(e);
                foreach (PwEntry old in e.History) any |= RemoveStamps(old);
                if (any) changed++;
            }
            return changed;
        }

        private static bool RemoveStamps(PwEntry e)
        {
            bool a = e.CustomData.Remove(LegacyCheckedKey);
            bool b = e.CustomData.Remove(LegacyLeakedAtKey);
            return a || b;
        }

        // ---------- Funde (für "neu gefunden" im Popup, je Konto) ----------

        private Dictionary<string, DateTime> Seen(PwDatabase db)
        {
            var map = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in _host.CustomConfig.GetString(ConfigSeenPrefix + DbId(db), "").Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                DateTime at = ParseIso(part.Substring(eq + 1));
                if (at > DateTime.MinValue) map[part.Substring(0, eq)] = at;
            }
            return map;
        }

        private void SaveSeen(PwDatabase db, Dictionary<string, DateTime> map)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, DateTime> pair in map) parts.Add(pair.Key + "=" + Iso(pair.Value));
            _host.CustomConfig.SetString(ConfigSeenPrefix + DbId(db), string.Join(";", parts.ToArray()));
        }

        // Erstmals gesehener Fund (geprüft hier oder von einem anderen Konto eingetragen)
        private DateTime NoteSeen(PwDatabase db, PwEntry e, DateTime? at = null)
        {
            Dictionary<string, DateTime> map = Seen(db);
            string key = EntryId(e);
            DateTime seen;
            if (map.TryGetValue(key, out seen)) return seen;
            seen = at ?? DateTime.UtcNow;
            map[key] = seen;
            SaveSeen(db, map);
            return seen;
        }

        private void ForgetSeen(PwDatabase db, PwEntry e)
        {
            Dictionary<string, DateTime> map = Seen(db);
            if (map.Remove(EntryId(e))) SaveSeen(db, map);
        }

        /// <summary>
        /// Geleakte Einträge für das Popup: nur seit "since" (ISO, UTC) in diesem Konto zuerst gesehene, ohne "since" alle.
        /// Nur Titel, Adresse, Anzahl und Fundzeitpunkt, nie Passwörter.
        /// </summary>
        internal List<Dictionary<string, object>> Leaks(string since)
        {
            var result = new List<Dictionary<string, object>>();
            DateTime sinceAt = ParseIso(since);
            bool onlyNew = sinceAt > DateTime.MinValue;
            foreach (PwDatabase db in OpenDatabases())
            {
                if (!IsDatabaseEnabled(db, false)) continue;
                Dictionary<string, DateTime> seen = Seen(db);
                bool seenChanged = false;
                foreach (PwEntry e in LeakedForBrowser(db))
                {
                    int count;
                    HibpStatus.IsLeaked(e, out count);
                    // Von einem anderen Konto oder HIBP Offline Check eingetragen: ab jetzt als gesehen
                    DateTime leakedAt;
                    if (!seen.TryGetValue(EntryId(e), out leakedAt))
                    {
                        leakedAt = DateTime.UtcNow;
                        seen[EntryId(e)] = leakedAt;
                        seenChanged = true;
                    }
                    if (onlyNew && leakedAt <= sinceAt) continue;
                    result.Add(new Dictionary<string, object>
                    {
                        { "uuid", EntryId(e) },
                        { "dbFileName", db.IOConnectionInfo.Path },
                        { "title", e.Strings.ReadSafe(PwDefs.TitleField) },
                        { "url", WebUrl(e.Strings.ReadSafe(PwDefs.UrlField)) },
                        { "count", count },
                        { "leakedAt", Iso(leakedAt) }
                    });
                }
                if (seenChanged) SaveSeen(db, seen);
            }
            return result;
        }

        /// <summary>
        /// Geleakte Einträge, die der Browser sehen darf: nicht im Papierkorb, nicht für den Browser gesperrt (eigene
        /// Einstellung oder gesperrte Gruppe). KeePass selbst zeigt den Status weiter bei allen Einträgen.
        /// </summary>
        internal static IEnumerable<PwEntry> LeakedForBrowser(PwDatabase db)
        {
            PwGroup bin = db.RecycleBinEnabled ? db.RootGroup.FindGroup(db.RecycleBinUuid, true) : null;
            foreach (PwEntry e in db.RootGroup.GetEntries(true))
            {
                if (bin != null && (e.ParentGroup == bin || e.ParentGroup.IsContainedIn(bin))) continue;
                int count;
                if (!HibpStatus.IsLeaked(e, out count) || BrowserAccess.IsBlocked(e)) continue;
                yield return e;
            }
        }

        /// <summary>Adresse einer Website; andere Adressen (z. B. der Dateipfad eines AutoOpen-Eintrags) ergeben ""</summary>
        internal static string WebUrl(string url)
        {
            string value = (url ?? "").Trim();
            return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? value : "";
        }

        // ---------- Netz ----------

        // Im Hintergrund: je Hash-Anfang eine Anfrage; true bei Verbindungsproblemen (dann wird nichts eingetragen)
        private static bool Lookup(List<Item> items)
        {
            var byPrefix = new Dictionary<string, List<Item>>();
            foreach (Item it in items)
            {
                string prefix = it.Hash.Substring(0, 5);
                List<Item> list;
                if (!byPrefix.TryGetValue(prefix, out list)) byPrefix[prefix] = list = new List<Item>();
                list.Add(it);
            }
            int failures = 0;
            var options = new ParallelOptions { MaxDegreeOfParallelism = MaxParallel };
            Parallel.ForEach(byPrefix, options, (pair, state) =>
            {
                Dictionary<string, int> counts = FetchRange(pair.Key) ?? FetchRange(pair.Key);
                if (counts == null)
                {
                    if (Interlocked.Increment(ref failures) >= 3) state.Stop();
                    return;
                }
                foreach (Item it in pair.Value)
                {
                    int c;
                    it.Count = counts.TryGetValue(it.Hash.Substring(5), out c) ? c : 0;
                }
            });
            return failures > 0;
        }

        private static Dictionary<string, int> FetchRange(string prefix)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(RangeUrl + prefix);
                req.Timeout = RequestTimeoutMs;
                req.ReadWriteTimeout = RequestTimeoutMs;
                req.UserAgent = "KeePassFerry";
                // Nur dieser Dienst: keine Umleitungen woandershin
                req.AllowAutoRedirect = false;
                // Antworten auf gleiche Länge auffüllen (Füllzeilen haben die Anzahl 0)
                req.Headers.Add("Add-Padding", "true");
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(res.GetResponseStream(), Encoding.ASCII))
                {
                    if (res.StatusCode != HttpStatusCode.OK) return null;
                    var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    string line;
                    int lines = 0;
                    while ((line = reader.ReadLine()) != null)
                    {
                        // Eine Antwort hat rund 800–2.000 Zeilen (mit Auffüllung); mehr deutet auf eine falsche Gegenstelle
                        if (++lines > MaxResponseLines) return null;
                        int i = line.IndexOf(':');
                        if (i != 35) continue;
                        int n;
                        if (int.TryParse(line.Substring(i + 1).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n > 0)
                            result[line.Substring(0, i)] = n;
                    }
                    return result;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---------- Datenbanken ----------

        // Kennung je Datenbank für diese Konfiguration (Pfad; die Konfiguration gilt ohnehin nur für dieses Konto)
        private static string DbId(PwDatabase db)
        {
            return Sha1Hex((db.IOConnectionInfo.Path ?? "").ToLowerInvariant()).Substring(0, 16);
        }

        private static string DbKey(PwDatabase db)
        {
            return ConfigDbPrefix + DbId(db);
        }

        private static string EntryId(PwEntry e)
        {
            return KeePassLib.Utility.MemUtil.ByteArrayToHexString(e.Uuid.UuidBytes);
        }

        /// <summary>Entscheidung für diese Datenbank: true/false, null = noch nicht entschieden</summary>
        internal bool? DatabaseDecision(PwDatabase db)
        {
            string value = _host.CustomConfig.GetString(DbKey(db), "");
            if (value == "1") return true;
            if (value == "0") return false;
            return null;
        }

        internal void SetDatabaseEnabled(PwDatabase db, bool enabled)
        {
            _host.CustomConfig.SetString(DbKey(db), enabled ? "1" : "0");
        }

        /// <summary>
        /// Wird diese Datenbank geprüft? Neue Datenbanken nicht (erst nach Zustimmung). Beim ersten Start mit der Prüfung
        /// pro Datenbank bleiben Datenbanken mit vorhandenen Ergebnissen eingeschaltet (record: Entscheidung speichern).
        /// </summary>
        internal bool IsDatabaseEnabled(PwDatabase db, bool record)
        {
            bool? decision = DatabaseDecision(db);
            if (decision.HasValue) return decision.Value;
            if (!_migrationSession || !HasResults(db)) return false;
            if (record) SetDatabaseEnabled(db, true);
            return true;
        }

        private static bool HasResults(PwDatabase db)
        {
            foreach (PwEntry e in db.RootGroup.GetEntries(true))
                if (!string.IsNullOrEmpty(e.CustomData.Get(LegacyCheckedKey))) return true;
            return false;
        }

        /// <summary>Geöffnete, beschreibbare Datenbanken ohne Entscheidung (für den Tipp in der Erweiterung): Namen</summary>
        internal List<string> UndecidedDatabases()
        {
            var result = new List<string>();
            foreach (PwDatabase db in OpenDatabases())
            {
                if (FerryService.IsDatabaseReadOnly(db) || IsDatabaseEnabled(db, false) || DatabaseDecision(db).HasValue) continue;
                result.Add(DisplayName(db));
            }
            return result;
        }

        internal static string DisplayName(PwDatabase db)
        {
            if (!string.IsNullOrEmpty(db.Name)) return db.Name;
            return Path.GetFileNameWithoutExtension(db.IOConnectionInfo.Path ?? "");
        }

        /// <summary>
        /// Stand für die Einstellungen: prüfbare Einträge, davon geprüft (alle außer den noch offenen eines laufenden
        /// Durchlaufs, sobald einmal komplett geprüft wurde), davon geleakt, läuft gerade, letzte Prüfung, letzter Fehler
        /// </summary>
        internal void Progress(out int total, out int done, out int leaked, out bool running, out DateTime lastPass,
            out DateTime lastFailure, bool forBrowser = false)
        {
            total = done = leaked = 0;
            lastPass = DateTime.MinValue;
            lastFailure = _lastFailure;
            running = _busy;
            DateTime enabledAt = EnabledAt;
            foreach (PwDatabase db in OpenDatabases())
            {
                if (FerryService.IsDatabaseReadOnly(db) || !IsDatabaseEnabled(db, false)) continue;
                string id = DbId(db);
                DateTime lastRun = ParseIso(_host.CustomConfig.GetString(ConfigLastRunPrefix + id, ""));
                DateTime lastFull = ParseIso(_host.CustomConfig.GetString(ConfigLastFullPrefix + id, ""));
                if (lastRun > lastPass) lastPass = lastRun;
                RunInfo info;
                HashSet<ulong> checkedStates = _run.TryGetValue(db, out info) ? info.Checked : LoadChecked(db);
                bool fresh = lastFull >= enabledAt && lastFull > DateTime.MinValue || (info != null && info.Full);
                foreach (PwEntry e in CheckableEntries(db))
                {
                    total++;
                    if (fresh && checkedStates.Contains(StateOf(e))) done++;
                    // Für den Browser nur, was er sehen darf
                    if (HibpStatus.StatusIsLeaked(e.Strings.ReadSafe(HibpStatus.ColumnName)) && !(forBrowser && BrowserAccess.IsBlocked(e)))
                        leaked++;
                }
            }
        }

        // ---------- Hilfen ----------

        private static string Iso(DateTime utc)
        {
            return utc.ToString("o", CultureInfo.InvariantCulture);
        }

        private static DateTime ParseIso(string value)
        {
            DateTime at;
            return DateTime.TryParse(value ?? "", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at) ? at : DateTime.MinValue;
        }

        private static string Sha1Hex(string text)
        {
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }
}
