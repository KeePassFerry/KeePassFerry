using System;
using System.Collections.Generic;
using Jayrock.JsonRpc;
using System.Linq;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;
using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Utility;

namespace KeePassFerry
{
    /// <summary>
    /// Zusätzliche RPC-Methoden von KeePassFerry (OTP, später Passkeys und Anhänge)
    /// </summary>
    public partial class FerryService
    {
        /// <summary>
        /// Aktueller TOTP-Code eines Eintrags; null, wenn der Eintrag kein TOTP hat.
        /// Das Secret verlässt KeePass nicht.
        /// </summary>
        [JsonRpcMethod]
        public TotpResult GetTotp(string uuid, string dbFileName)
        {
            if (!EnsureDBisOpen()) return null;
            if (string.IsNullOrEmpty(uuid)) return null;

            PwDatabase db = SelectDatabase(dbFileName);
            if (db == null) return null;

            PwEntry entry = BrowserAccess.FindEntry(db, new PwUuid(MemUtil.HexStringToByteArray(uuid)));
            if (entry == null || !Totp.HasTotp(entry)) return null;

            return Totp.Compute(entry, db, DateTime.UtcNow);
        }

        /// <summary>
        /// Zwei-Faktor-Schlüssel eines Eintrags als otpauth-URI, nur zum Bearbeiten (Stift an der Zeile im
        /// Bearbeiten-Fenster, wie geschützte Felder auf Abruf): aus "otp", aus den KeePass-Feldern TimeOtp-*
        /// oder aus den Formaten von KeeOtp und KeeTrayTOTP. null ohne Schlüssel.
        /// </summary>
        [JsonRpcMethod]
        public string GetEntryOtpUri(string uuid, string dbFileName)
        {
            if (!EnsureDBisOpen()) return null;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return null;
            string uri = entry.Strings.ReadSafe(Totp.OtpField).Trim();
            if (uri.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase)) return uri;
            var native = OtpSync.FromNative(entry.Strings) ?? OtpSync.FromLegacy(entry.Strings);
            if (native == null) return null;
            return OtpSync.BuildUri(native, entry.Strings.ReadSafe(PwDefs.TitleField), entry.Strings.ReadSafe(PwDefs.UserNameField));
        }

        /// <summary>
        /// Schreibt eine otpauth-URI (KeePassXC-Format) in das Feld "otp" eines bestehenden Eintrags und denselben
        /// Schlüssel in die KeePass-eigenen Felder TimeOtp-* (Strg+T, {TIMEOTP}; #55). Kann KeePass ihn nicht (Steam,
        /// mehr als 8 Stellen), werden alte TimeOtp-* entfernt, damit nicht zwei verschiedene Schlüssel im Eintrag stehen.
        /// Ein Schlüssel von KeeOtp oder KeeTrayTOTP wird dabei ersetzt, seine Felder verschwinden.
        /// Vorher wandert der alte Stand in die Eintragshistorie. Ein vorhandenes TOTP wird nur mit overwrite ersetzt.
        /// Ergebnis: status "ok" (mit erstem Code), "exists", "invalid" oder "notfound".
        /// </summary>
        [JsonRpcMethod]
        public SetTotpResult SetTotp(string uuid, string dbFileName, string otpauthUri, bool overwrite)
        {
            if (!EnsureDBisOpen()) return null;

            string uri = (otpauthUri ?? "").Trim();
            if (!uri.StartsWith("otpauth://totp/", StringComparison.OrdinalIgnoreCase)
                || Totp.ComputeFromUri(uri, DateTime.UtcNow) == null)
                return new SetTotpResult { status = "invalid" };

            PwDatabase db = SelectDatabase(dbFileName);
            PwEntry entry = (db == null || string.IsNullOrEmpty(uuid))
                ? null
                : BrowserAccess.FindEntry(db, new PwUuid(MemUtil.HexStringToByteArray(uuid)));
            if (entry == null)
                return new SetTotpResult { status = "notfound" };
            BrowserAccess.RejectReadOnly(db);
            if (References.ContainsPlaceholder(uri) && uri != entry.Strings.ReadSafe(Totp.OtpField))
                return new SetTotpResult { status = "invalid" };

            if (Totp.HasTotp(entry) && !overwrite)
                return new SetTotpResult { status = "exists" };

            entry.CreateBackup(db);
            entry.Strings.Set(Totp.OtpField, new ProtectedString(true, uri));
            OtpSync.OtpParams p = OtpSync.FromUri(uri);
            if (!OtpSync.WriteNative(entry.Strings, p)) OtpSync.RemoveNative(entry.Strings);
            OtpSync.RemoveTray(entry.Strings);
            entry.CustomData.Set(OtpSync.SyncedKey, OtpSync.Fingerprint(p));
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);

            TotpResult first = Totp.Compute(entry, db, DateTime.UtcNow);
            return new SetTotpResult
            {
                status = "ok",
                code = first != null ? first.code : null,
                remainingSeconds = first != null ? first.remainingSeconds : 0
            };
        }
    }

    public partial class FerryService
    {
        /// <summary>
        /// Plugin per Setup auf die Version bringen, die die Erweiterung braucht (Knopf "Jetzt aktualisieren"). Prüft kurz das
        /// Release und antwortet sofort. Download und Setup-Start laufen danach in KeePass (UI-Thread, wie „Jetzt suchen“
        /// in den Optionen), damit dieser Kanal nicht blockiert; Fehler meldet KeePass selbst.
        /// Ergebnis: "started", "uptodate", "download_failed" oder "signature_invalid".
        /// </summary>
        [JsonRpcMethod]
        public string StartPluginUpdate(string version)
        {
            string rejected = FerryUpdater.CheckRequested(version);
            FerryUpdater.Log("anfrage aus dem browser " + (rejected ?? version));
            if (rejected != null) return rejected;
            _host.MainWindow.BeginInvoke(new System.Windows.Forms.MethodInvoker(delegate { FerryUpdater.RunFromBrowser(version); }));
            return "started";
        }
    }

    public partial class FerryService
    {
        private const int MaxEntryTextLength = 64 * 1024;

        /// <summary>
        /// Legt ein Textfeld im Eintrag an (z. B. Wiederherstellungscode) oder hängt den Text an die Notizen an.
        /// Vorhandene Felder werden nicht überschrieben: ein belegter Name bekommt eine Nummer ("Name (2)").
        /// Vorher wandert der alte Stand in die Eintragshistorie. Gibt den Feldnamen zurück ("Notes" bei Notizen) oder null.
        /// </summary>
        [JsonRpcMethod]
        public string AddEntryText(string uuid, string dbFileName, string fieldName, string value, bool protect, bool toNotes)
        {
            if (!EnsureDBisOpen()) return null;
            if (string.IsNullOrEmpty(uuid) || string.IsNullOrEmpty(value) || value.Length > MaxEntryTextLength) return null;
            References.RejectNewPlaceholder(value);
            if (toNotes) References.RejectNewPlaceholder(fieldName);

            PwDatabase db = SelectDatabase(dbFileName);
            if (db == null) return null;
            PwEntry entry = BrowserAccess.FindEntry(db, new PwUuid(MemUtil.HexStringToByteArray(uuid)));
            if (entry == null) return null;
            BrowserAccess.RejectReadOnly(db);

            string name;
            ProtectedString text;
            if (toNotes)
            {
                name = PwDefs.NotesField;
                string notes = entry.Strings.ReadSafe(PwDefs.NotesField);
                string label = string.IsNullOrWhiteSpace(fieldName) ? "" : fieldName.Trim() + ": ";
                string added = label + value.Trim();
                text = new ProtectedString(db.MemoryProtection.ProtectNotes,
                    notes.Length > 0 ? notes.TrimEnd() + Environment.NewLine + Environment.NewLine + added : added);
            }
            else
            {
                name = UniqueStringName(entry, SafeFieldName(fieldName));
                if (name == null) return null;
                text = new ProtectedString(protect, value.Trim());
            }

            entry.CreateBackup(db);
            entry.Strings.Set(name, text);
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return name;
        }

        /// <summary>
        /// Eigene Textfelder (ohne Standard- und interne Felder) und Anhänge eines Eintrags, für die Liste
        /// "Im Eintrag gespeichert" im Bearbeiten-Fenster. Werte geschützter Felder werden nicht mitgeschickt.
        /// </summary>
        [JsonRpcMethod]
        public EntryExtras GetEntryExtras(string uuid, string dbFileName)
        {
            if (!EnsureDBisOpen()) return null;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return null;

            var linked = PageFieldsByString(entry.GetFerryConfigNormalised(MatchAccuracySettings.Default));

            var fields = new System.Collections.Generic.List<EntryExtraField>();
            foreach (var kv in entry.Strings)
            {
                if (IsReservedStringName(kv.Key)) continue;
                string value = kv.Value.IsProtected ? null : kv.Value.ReadString();
                Field pageField;
                string fieldId = null, fieldName = null;
                if (linked.TryGetValue(kv.Key, out pageField)) FieldTarget(pageField, out fieldId, out fieldName);
                fields.Add(new EntryExtraField
                {
                    name = kv.Key,
                    isProtected = kv.Value.IsProtected,
                    value = value,
                    // Aus Platzhaltern berechnet (#66): angezeigt wird der berechnete Wert, bearbeitet der gespeicherte
                    computedValue = value != null && References.IsComputed(entry, value, db) ? References.Resolve(entry, value, db) : null,
                    linked = pageField != null,
                    fieldId = fieldId,
                    fieldName = fieldName
                });
            }
            var attachments = new System.Collections.Generic.List<EntryExtraAttachment>();
            foreach (var kv in entry.Binaries)
                attachments.Add(new EntryExtraAttachment { name = kv.Key, size = (int)kv.Value.Length });
            return new EntryExtras
            {
                fields = fields.ToArray(),
                attachments = attachments.ToArray(),
                notes = entry.Strings.ReadSafe(PwDefs.NotesField),
                hasOtp = HasOtp(entry),
                otpLegacy = OtpSync.IsLegacyOnly(entry.Strings),
                passkey = entry.Strings.Exists(FieldCredentialId)
                    ? (entry.Strings.ReadSafe(FieldPasskeyUsername) + " · " + entry.Strings.ReadSafe(FieldRelyingParty)).Trim(' ', '·')
                    : null,
                historyKept = KeepsHistory(db)
            };
        }

        /// <summary>Inhalt eines Anhangs (Base64) zum Anzeigen oder Speichern im Browser; null, wenn nicht vorhanden</summary>
        [JsonRpcMethod]
        public string GetEntryAttachment(string uuid, string dbFileName, string name)
        {
            if (!EnsureDBisOpen() || string.IsNullOrEmpty(name)) return null;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return null;
            var binary = entry.Binaries.Get(name);
            if (binary == null) return null;
            byte[] data = binary.ReadData();
            try
            {
                return Convert.ToBase64String(data);
            }
            finally
            {
                if (binary.IsProtected) MemUtil.ZeroByteArray(data);
            }
        }

        /// <summary>
        /// Öffnet einen Anhang (Bild, PDF, Text) im Standardprogramm von Windows, z. B. Fotos.
        /// Temporäre Kopie und Aufräumen: FerryTempFiles (ohne den Import-Dialog von KeePass).
        /// </summary>
        [JsonRpcMethod]
        public bool OpenEntryAttachmentExternally(string uuid, string dbFileName, string name)
        {
            if (!EnsureDBisOpen() || string.IsNullOrEmpty(name) || !FerryTempFiles.IsViewable(name)) return false;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return false;
            ProtectedBinary binary = entry.Binaries.Get(name);
            if (binary == null) return false;

            byte[] data = binary.ReadData();
            try
            {
                FerryTempFiles.Open(name, data);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (binary.IsProtected) MemUtil.ZeroByteArray(data);
            }
        }

        /// <summary>
        /// Wert eines eigenen Felds, auch eines geschützten (Auge im Browser); null bei Standard- und internen Feldern.
        /// resolved: zum Ausfüllen und Kopieren mit aufgelösten Platzhaltern (#66), sonst der gespeicherte Wert zum Bearbeiten
        /// </summary>
        [JsonRpcMethod]
        public string GetEntryFieldValue(string uuid, string dbFileName, string name, bool resolved)
        {
            if (!EnsureDBisOpen() || string.IsNullOrEmpty(name) || IsReservedStringName(name)) return null;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return null;
            var value = entry.Strings.Get(name);
            if (value == null) return null;
            return resolved ? References.Resolve(entry, value.ReadString(), db) : value.ReadString();
        }

        /// <summary>
        /// Ändert den Wert eines vorhandenen eigenen Felds (Schutz bleibt wie er ist) oder ersetzt die Notizen (toNotes).
        /// Vorher wandert der alte Stand in die Eintragshistorie. Standard- und interne Felder bleiben unberührt.
        /// </summary>
        [JsonRpcMethod]
        public bool UpdateEntryText(string uuid, string dbFileName, string name, string value, bool toNotes)
        {
            if (!EnsureDBisOpen() || value == null || value.Length > MaxEntryTextLength) return false;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return false;
            BrowserAccess.RejectReadOnly(db);
            References.RejectNewPlaceholder(value.Trim(), entry.Strings.ReadSafe(toNotes ? PwDefs.NotesField : name ?? ""));

            ProtectedString text;
            if (toNotes)
            {
                name = PwDefs.NotesField;
                text = new ProtectedString(db.MemoryProtection.ProtectNotes, value.Trim());
            }
            else
            {
                if (string.IsNullOrEmpty(name) || IsReservedStringName(name) || value.Trim().Length == 0) return false;
                ProtectedString old = entry.Strings.Get(name);
                if (old == null) return false;
                text = new ProtectedString(old.IsProtected, value.Trim());
            }

            entry.CreateBackup(db);
            entry.Strings.Set(name, text);
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return true;
        }

        /// <summary>
        /// Schaltet den Schutz eines vorhandenen eigenen Felds um ("Wert im Speicher schützen" in KeePass).
        /// Vorher wandert der alte Stand in die Eintragshistorie. Standard- und interne Felder bleiben unberührt.
        /// </summary>
        [JsonRpcMethod]
        public bool SetEntryFieldProtection(string uuid, string dbFileName, string name, bool protect)
        {
            if (!EnsureDBisOpen() || string.IsNullOrEmpty(name) || IsReservedStringName(name)) return false;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return false;
            BrowserAccess.RejectReadOnly(db);
            ProtectedString old = entry.Strings.Get(name);
            if (old == null) return false;
            if (old.IsProtected == protect) return true;

            entry.CreateBackup(db);
            entry.Strings.Set(name, old.WithProtection(protect));
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return true;
        }

        /// <summary>
        /// Benennt ein vorhandenes eigenes Feld um; Formularfelder, die ihren Wert daraus holen ("Wert aus"), zeigen auf den
        /// neuen Namen. Vorher wandert der alte Stand in die Eintragshistorie. Standard- und interne Felder bleiben unberührt,
        /// ein schon vorhandener Name wird nicht überschrieben.
        /// </summary>
        [JsonRpcMethod]
        public bool RenameEntryField(string uuid, string dbFileName, string name, string newName)
        {
            if (!EnsureDBisOpen()) return false;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return false;
            BrowserAccess.RejectReadOnly(db);
            if (!RenameString(entry, name, newName, db)) return false;
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return true;
        }

        /// <summary>Entfernt ein eigenes Feld samt der Formularfelder, die ihren Wert daraus holen ("Wert aus").</summary>
        internal static void RemoveString(PwEntry entry, string name)
        {
            entry.Strings.Remove(name);
            var conf = entry.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (conf == null || conf.Fields == null || !conf.Fields.Any(f => f != null && f.ValuePath == name)) return;
            conf.Fields = conf.Fields.Where(f => f == null || f.ValuePath != name).ToArray();
            entry.SetFerryConfig(conf);
        }

        internal static bool RenameString(PwEntry entry, string name, string newName, PwDatabase db)
        {
            newName = (newName ?? "").Trim();
            if (string.IsNullOrEmpty(name) || newName.Length == 0 || name == newName) return false;
            if (IsReservedStringName(name) || IsReservedStringName(newName)) return false;
            ProtectedString old = entry.Strings.Get(name);
            if (old == null || entry.Strings.GetKeys().Any(k => k.Equals(newName, StringComparison.OrdinalIgnoreCase)
                && !k.Equals(name, StringComparison.OrdinalIgnoreCase))) return false;

            if (db != null) entry.CreateBackup(db);
            entry.Strings.Remove(name);
            entry.Strings.Set(newName, old);
            var conf = entry.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (conf != null && conf.Fields != null && conf.Fields.Any(f => f != null && f.ValuePath == name))
            {
                foreach (Field f in conf.Fields)
                {
                    if (f == null || f.ValuePath != name) continue;
                    f.ValuePath = newName;
                    if (f.Name == name) f.Name = newName;
                }
                entry.SetFerryConfig(conf);
            }
            return true;
        }

        /// <summary>
        /// Entfernt ein eigenes Textfeld (kind "field"), einen Anhang (kind "attachment"), den Zwei-Faktor-Schlüssel (kind "otp")
        /// oder den Passkey (kind "passkey") oder leert die Notizen (kind "notes"). Vorher wandert der alte Stand in die
        /// Eintragshistorie; "otp" und "passkey" nur, wenn die Datenbank sie behält (KeepsHistory). Standard- und interne Felder bleiben unberührt.
        /// </summary>
        [JsonRpcMethod]
        public bool RemoveEntryExtra(string uuid, string dbFileName, string kind, string name)
        {
            if (!EnsureDBisOpen() || string.IsNullOrEmpty(name)) return false;
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return false;
            BrowserAccess.RejectReadOnly(db);

            if (kind == "field")
            {
                if (IsReservedStringName(name) || !entry.Strings.Exists(name)) return false;
                entry.CreateBackup(db);
                RemoveString(entry, name);
            }
            else if (kind == "attachment")
            {
                if (entry.Binaries.Get(name) == null) return false;
                entry.CreateBackup(db);
                entry.Binaries.Remove(name);
            }
            else if (kind == "notes")
            {
                if (entry.Strings.ReadSafe(PwDefs.NotesField).Length == 0) return false;
                entry.CreateBackup(db);
                entry.Strings.Set(PwDefs.NotesField, new ProtectedString(db.MemoryProtection.ProtectNotes, ""));
            }
            else if (kind == "otp" || kind == "passkey")
            {
                // Zwei-Faktor-Schlüssel und Passkey lassen sich nicht neu erzeugen: nur mit Eintragshistorie entfernbar
                if (!KeepsHistory(db)) return false;
                var names = new System.Collections.Generic.List<string>();
                foreach (var kv in entry.Strings)
                    if (kind == "otp" ? IsOtpStringName(kv.Key) : kv.Key.StartsWith("KPEX_PASSKEY_", StringComparison.Ordinal))
                        names.Add(kv.Key);
                if (names.Count == 0) return false;
                entry.CreateBackup(db);
                foreach (string n in names) entry.Strings.Remove(n);
                if (kind == "otp") entry.CustomData.Remove(OtpSync.SyncedKey);
            }
            else return false;

            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return true;
        }

        /// <summary>
        /// Verschiebt einen Eintrag in den Papierkorb seiner Datenbank, nie endgültig. Ergebnis: "recycled",
        /// "disabled" (Papierkorb in der Datenbank ausgeschaltet, der Eintrag bleibt), "inrecyclebin" (liegt schon dort,
        /// bleibt), "notfound" oder "error".
        /// </summary>
        [JsonRpcMethod]
        public string MoveEntryToRecycleBin(string uuid, string dbFileName)
        {
            if (!EnsureDBisOpen()) return "error";
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db, true);
            if (entry == null || entry.ParentGroup == null) return "notfound";
            BrowserAccess.RejectReadOnly(db);
            if (!db.RecycleBinEnabled) return "disabled";
            if (BrowserAccess.IsInRecycleBin(db, entry)) return "inrecyclebin";
            MoveToRecycleBin(db, entry);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return "recycled";
        }

        /// <summary>Ist die Passwortprüfung bei Have I Been Pwned eingeschaltet?</summary>
        [JsonRpcMethod]
        public bool GetHibpCheck()
        {
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            return hibp != null && hibp.Enabled;
        }

        /// <summary>Passwortprüfung ein- oder ausschalten (Einstellung der Erweiterung, gespeichert in KeePass)</summary>
        [JsonRpcMethod]
        public bool SetHibpCheck(bool enabled)
        {
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            if (hibp == null) return false;
            // Sofort speichern (die Erweiterung lädt gleich danach die Einträge neu), Prüfung dann im Oberflächen-Thread anstoßen
            hibp.SetEnabledState(enabled);
            if (enabled) _host.MainWindow.BeginInvoke(new Action(hibp.Kick));
            return enabled;
        }

        /// <summary>
        /// Eintrag von der Datenleck-Prüfung ausnehmen (true) bzw. wieder prüfen (false); im Feld wie HIBP Offline Check
        /// ("Excluded"). Eine bewusste Änderung: gespeichert wie andere Änderungen aus dem Browser, Änderungsdatum bleibt.
        /// Ergebnis: "ok", "notfound" oder "disabled" (Prüfung für diese Datenbank aus)
        /// </summary>
        [JsonRpcMethod]
        public string SetHibpExcluded(string uuid, string dbFileName, bool excluded)
        {
            if (!EnsureDBisOpen()) return "notfound";
            PwDatabase db;
            PwEntry entry = FindFerryEntry(uuid, dbFileName, out db);
            if (entry == null) return "notfound";
            BrowserAccess.RejectReadOnly(db);
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            if (hibp == null || !hibp.Enabled || !hibp.IsDatabaseEnabled(db, false)) return "disabled";
            _host.MainWindow.Invoke(new Action(delegate
            {
                hibp.SetExcluded(db, entry, excluded);
                _host.MainWindow.RefreshEntriesList();
                saveDB(db);
            }));
            return "ok";
        }

        /// <summary>Abgelaufene Einträge ausblenden (true) oder nur daran erinnern (false); gespeichert in KeePass</summary>
        [JsonRpcMethod]
        public bool GetHideExpired()
        {
            return HideExpired;
        }

        [JsonRpcMethod]
        public bool SetHideExpired(bool hide)
        {
            _host.CustomConfig.SetBool(HideExpiredConfigKey, hide);
            return hide;
        }

        /// <summary>Vorwarnung vor dem Ablaufdatum in Tagen (Einstellung in den KeePassFerry-Optionen)</summary>
        [JsonRpcMethod]
        public int GetExpiryWarnDays()
        {
            return ExpiryWarnDays;
        }

        /// <summary>
        /// KeePassFerry-Optionen in KeePass öffnen (Knopf in den Einstellungen der Erweiterung). Das Fenster kommt nach
        /// vorne; ist es schon offen, wird es nur aktiviert.
        /// </summary>
        [JsonRpcMethod]
        public bool OpenOptions()
        {
            _host.MainWindow.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { _keePassRpcPlugin.ShowOptions(true); });
            return true;
        }

        /// <summary>Namen der Profile im Passwortgenerator von KeePass, in dessen Reihenfolge</summary>
        [JsonRpcMethod]
        public string[] GetGeneratorProfiles()
        {
            string[] names = new string[0];
            _host.MainWindow.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                names = GeneratorProfiles.All().ConvertAll(p => p.Key).ToArray();
            });
            return names;
        }

        /// <summary>False, wenn KeePass die Profile deaktiviert hat; sie werden dann nur angezeigt</summary>
        [JsonRpcMethod]
        public bool AreGeneratorProfilesEnabled()
        {
            bool enabled = false;
            _host.MainWindow.Invoke((System.Windows.Forms.MethodInvoker)delegate { enabled = GeneratorProfiles.Enabled(); });
            return enabled;
        }

        /// <summary>
        /// Passwort nach einem Profil von KeePass; null, wenn es das Profil nicht gibt, KeePass die Profile deaktiviert hat oder
        /// keines entsteht
        /// </summary>
        [JsonRpcMethod]
        public string GenerateFromProfile(string profileName)
        {
            string password = null;
            _host.MainWindow.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                if (!GeneratorProfiles.Enabled()) return;
                password = GeneratorProfiles.Generate(GeneratorProfiles.Find(GeneratorProfiles.All(), profileName), _host.PwGeneratorPool);
            });
            return password;
        }

        /// <summary>
        /// Passwortgenerator von KeePass öffnen, um Profile zu bearbeiten (Knopf im Generator der Erweiterung). Das Fenster
        /// kommt nach vorne; ist es schon offen, wird es nur aktiviert.
        /// </summary>
        [JsonRpcMethod]
        public bool OpenPasswordGenerator(string profileName)
        {
            _host.MainWindow.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { _keePassRpcPlugin.ShowPasswordGenerator(profileName); });
            return true;
        }

        /// <summary>Geleakte Einträge (seit "since" neu erkannte, sonst alle); leer, wenn die Prüfung aus ist</summary>
        [JsonRpcMethod]
        public Jayrock.Json.JsonArray GetHibpLeaks(string since)
        {
            var result = new Jayrock.Json.JsonArray();
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            if (hibp == null || !HibpStatus.ShowResults) return result;
            try
            {
                foreach (Dictionary<string, object> leak in hibp.Leaks(since))
                {
                    var o = new Jayrock.Json.JsonObject();
                    foreach (KeyValuePair<string, object> kv in leak) o[kv.Key] = kv.Value;
                    result.Add(o);
                }
            }
            catch (InvalidOperationException)
            {
                // KeePass ändert gerade Einträge: diesmal keine Liste
            }
            return result;
        }

        /// <summary>Fortschritt der Passwortprüfung: { total, done, leaked, running } (nur Anzahlen)</summary>
        [JsonRpcMethod]
        public Jayrock.Json.JsonObject GetHibpProgress()
        {
            var result = new Jayrock.Json.JsonObject();
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            if (hibp == null) return result;
            int total = 0, done = 0, leaked = 0;
            bool running = false;
            DateTime lastPass, lastFailure;
            // Wie die übrigen Abfragen im Thread der Verbindung (kein Warten auf die Oberfläche); ändert KeePass
            // gleichzeitig Einträge, fehlt die Anzeige eben dieses eine Mal
            try
            {
                hibp.Progress(out total, out done, out leaked, out running, out lastPass, out lastFailure, true);
            }
            catch (InvalidOperationException)
            {
                return result;
            }
            result["total"] = total;
            result["done"] = done;
            result["leaked"] = leaked;
            result["running"] = running;
            // Zeitpunkte (ISO, UTC) für "Zuletzt geprüft" bzw. "Keine Verbindung"; leer = noch nie
            result["lastPass"] = lastPass == DateTime.MinValue ? "" : lastPass.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
            result["lastFailure"] = lastFailure == DateTime.MinValue ? "" : lastFailure.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
            return result;
        }

        /// <summary>
        /// Merkmale für die Tipps der Erweiterung (keine Inhalte): Entsperren mit Windows Hello vorhanden (seit es im Plugin
        /// eingebaut ist immer, der Tipp zu KeePassWinHello entfällt damit), KeeLiveSync geladen, irgendein Eintrag mit Einmalcode in den geöffneten Datenbanken, Passwortprüfung eingeschaltet
        /// </summary>
        [JsonRpcMethod]
        public Jayrock.Json.JsonObject GetFerryTips()
        {
            var result = new Jayrock.Json.JsonObject();
            bool keeLiveSync = false;
            foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(a.GetName().Name, "KeeLiveSync", StringComparison.OrdinalIgnoreCase)) keeLiveSync = true;
            }
            bool anyOtp = false;
            bool anyPasskey = false;
            foreach (PwDatabase db in _host.MainWindow.DocumentManager.GetOpenDatabases())
            {
                foreach (PwEntry e in db.RootGroup.GetEntries(true))
                {
                    if (!anyOtp && Totp.HasTotp(e)) anyOtp = true;
                    if (!anyPasskey && !string.IsNullOrEmpty(e.Strings.ReadSafe(FieldCredentialId))) anyPasskey = true;
                    if (anyOtp && anyPasskey) break;
                }
                if (anyOtp && anyPasskey) break;
            }
            result["winHello"] = true;
            result["keeLiveSync"] = keeLiveSync;
            result["anyOtp"] = anyOtp;
            result["anyPasskey"] = anyPasskey;
            result["hibpCheck"] = GetHibpCheck();
            // Datenbanken, für die noch nicht entschieden ist, ob sie geprüft werden (Tipp mit Verweis auf die Optionen)
            var undecided = new Jayrock.Json.JsonArray();
            if (_keePassRpcPlugin.Hibp != null && _keePassRpcPlugin.Hibp.Enabled)
                foreach (string name in _keePassRpcPlugin.Hibp.UndecidedDatabases()) undecided.Add(name);
            result["hibpUndecided"] = undecided;
            return result;
        }

        private PwEntry FindFerryEntry(string uuid, string dbFileName, out PwDatabase db, bool includeDeleted = false)
        {
            db = SelectDatabase(dbFileName);
            if (db == null || string.IsNullOrEmpty(uuid)) return null;
            return BrowserAccess.FindEntry(db, new PwUuid(MemUtil.HexStringToByteArray(uuid)), includeDeleted);
        }

        // Feldname ohne Steuerzeichen, höchstens 64 Zeichen; Standard- und interne Felder sind tabu
        private static string SafeFieldName(string requested)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (requested ?? "").Trim())
                if (!char.IsControl(c)) sb.Append(c);
            string name = sb.ToString().Trim();
            if (name.Length > 64) name = name.Substring(0, 64).Trim();
            return name.Length == 0 ? "Notiz" : name;
        }

        /// <summary>Zwei-Faktor-Felder: otp (KeePassXC, KeeOtp), TimeOtp-* und HmacOtp-* (KeePass 2.47+), TOTP Seed/Settings (KeeTrayTOTP)</summary>
        internal static bool IsOtpStringName(string name)
        {
            return name.Equals(Totp.OtpField, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("TimeOtp-", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("HmacOtp-", StringComparison.OrdinalIgnoreCase)
                || OtpSync.IsTrayField(name);
        }

        internal static bool HasOtp(PwEntry entry)
        {
            foreach (var kv in entry.Strings)
                if (IsOtpStringName(kv.Key) && kv.Key != OtpSync.TraySettings) return true;
            return false;
        }

        /// <summary>
        /// Die Datenbank behält alte Stände von Einträgen (Wartung: Chronik-Anzahl bzw. -Größe nicht 0); KeePass löscht
        /// sonst den gerade angelegten Stand sofort wieder (PwEntry.MaintainBackups)
        /// </summary>
        internal static bool KeepsHistory(PwDatabase db)
        {
            return db.HistoryMaxItems != 0 && db.HistoryMaxSize != 0;
        }

        internal static bool IsReservedStringName(string name)
        {
            return PwDefs.IsStandardField(name)
                || IsOtpStringName(name)
                || name.StartsWith("KPRPC", StringComparison.OrdinalIgnoreCase) // Altfeld aus Kee: nie als Formularfeld
                || name.StartsWith("KPEX_", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(Extensions.AdditionalUrlFieldPrefix, StringComparison.OrdinalIgnoreCase) // zusätzliche Adressen
                || HibpStatus.IsStatusField(name);
        }

        /// <summary>
        /// Zusatzfelder (Text oder Passwort) gehören in die Zeichenfolgen des Eintrags (Erweitert) und sind auch ohne
        /// KeePassFerry nutzbar. Die Erweiterung liefert sie als Wert; ein Feld mit gleicher id oder gleichem name aus
        /// "previous" behält seine Zeichenfolge samt Schutz, eine neue ist nur bei Passwortfeldern geschützt. Im Feld bleibt
        /// nur der Verweis.
        /// </summary>
        internal static void MoveExtraFieldsToStrings(PwEntry entry, Field[] fields, Field[] previous, PwDatabase db = null)
        {
            if (fields == null) return;
            foreach (Field field in fields)
            {
                if (LinkToExistingString(entry, field, db)) continue;
                if (field.ValuePath != "." || string.IsNullOrEmpty(field.Value)) continue;
                if (field.Type != FieldType.Text && field.Type != FieldType.Password) continue;

                string known = KnownStringOfField(field, previous, entry);
                string name = known ?? UniqueStringName(entry, SafeFieldName(field.Name));
                if (name == null) continue;
                bool protect = known == null ? field.Type == FieldType.Password : entry.Strings.Get(known).IsProtected;
                // Ist die Zeichenfolge eine Referenz, bekommt das Original den Wert und die Referenz bleibt (#62)
                bool viaReference = known != null && db != null && References.WriteThrough(entry, known, field.Value, db, protect);
                if (!viaReference && (known == null || entry.Strings.ReadSafe(known) != field.Value))
                    entry.Strings.Set(name, new ProtectedString(protect, field.Value));
                field.ValuePath = name;
                field.Value = null;
            }
        }

        /// <summary>
        /// Feld der Seite, das die Erweiterung mit einem vorhandenen Stringfeld verknüpft ("Wert aus"): ValuePath ist der
        /// Name, Value der Wert der Seite. Wie bei einem wiedererkannten Feld bekommt das Stringfeld den Wert der Seite (Schutz
        /// bleibt, Referenz schreibt ins Original); ein leerer Wert ändert nichts. Gibt es das Stringfeld nicht (mehr), wird
        /// das Feld wie ein neues behandelt.
        /// </summary>
        private static bool LinkToExistingString(PwEntry entry, Field field, PwDatabase db)
        {
            if (field.Value == null || string.IsNullOrEmpty(field.ValuePath) || field.ValuePath == "." || PwDefs.IsStandardField(field.ValuePath))
                return false;
            if (field.Type != FieldType.Text && field.Type != FieldType.Password) return false;
            string name = field.ValuePath;
            if (IsReservedStringName(name) || !entry.Strings.Exists(name))
            {
                field.ValuePath = ".";
                return false;
            }
            bool protect = entry.Strings.Get(name).IsProtected;
            if (field.Value.Length > 0 && entry.Strings.ReadSafe(name) != field.Value
                && !(db != null && References.WriteThrough(entry, name, field.Value, db, protect)))
                entry.Strings.Set(name, new ProtectedString(protect, field.Value));
            field.Name = name;
            field.Value = null;
            return true;
        }

        private static void MoveNewEntryFieldsToStrings(PwEntry entry)
        {
            EntryConfigv2 conf = entry.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (conf == null) return;
            MoveExtraFieldsToStrings(entry, conf.Fields, null);
            entry.SetFerryConfig(conf);
        }

        private static string KnownStringOfField(Field field, Field[] previous, PwEntry entry)
        {
            if (previous == null) return null;
            foreach (Field old in previous)
            {
                if (old.ValuePath == "." || PwDefs.IsStandardField(old.ValuePath) || IsReservedStringName(old.ValuePath)) continue;
                if (!entry.Strings.Exists(old.ValuePath) || !SameFieldTarget(field, old)) continue;
                return old.ValuePath;
            }
            return null;
        }

        /// <summary>
        /// Stringfelder unter "Erweitert", denen ein Feld der Seite zugeordnet ist, mit diesem Feld. An dessen Kennung
        /// (id/name) zeigt die Erweiterung "In die Seite eintragen" (#64).
        /// </summary>
        internal static System.Collections.Generic.Dictionary<string, Field> PageFieldsByString(EntryConfigv2 conf)
        {
            var linked = new System.Collections.Generic.Dictionary<string, Field>();
            if (conf == null || conf.Fields == null) return linked;
            foreach (Field f in conf.Fields)
                if (f != null && !string.IsNullOrEmpty(f.ValuePath) && f.ValuePath != "." && !linked.ContainsKey(f.ValuePath))
                    linked.Add(f.ValuePath, f);
            return linked;
        }

        private static bool SameFieldTarget(Field a, Field b)
        {
            string aId, aName, bId, bName;
            FieldTarget(a, out aId, out aName);
            FieldTarget(b, out bId, out bName);
            return (!string.IsNullOrEmpty(aId) && aId == bId) || (!string.IsNullOrEmpty(aName) && aName == bName);
        }

        internal static void FieldTarget(Field field, out string id, out string name)
        {
            id = null;
            name = null;
            if (field.MatcherConfigs == null) return;
            foreach (FieldMatcherConfig config in field.MatcherConfigs)
            {
                if (config == null || config.CustomMatcher == null) continue;
                if (config.CustomMatcher.Ids != null) id = config.CustomMatcher.Ids.FirstOrDefault();
                if (config.CustomMatcher.Names != null) name = config.CustomMatcher.Names.FirstOrDefault();
                return;
            }
        }

        private static string UniqueStringName(PwEntry entry, string name)
        {
            for (int i = 1; i < 100; i++)
            {
                string candidate = i == 1 ? name : name + " (" + i + ")";
                if (!IsReservedStringName(candidate) && !entry.Strings.Exists(candidate)) return candidate;
            }
            return null;
        }
    }

    public partial class FerryService
    {
        private const int MaxAttachmentBytes = 20 * 1024 * 1024;

        /// <summary>
        /// Hängt ein Bild (PNG, JPEG, GIF, WebP, BMP) als Anhang an einen Eintrag, z. B. einen Screenshot
        /// der Sicherheitsfragen. Vorher wandert der alte Stand in die Eintragshistorie.
        /// Gibt den gespeicherten Dateinamen zurück oder null.
        /// </summary>
        [JsonRpcMethod]
        public string AddImageAttachment(string uuid, string dbFileName, string fileName, string dataBase64)
        {
            if (!EnsureDBisOpen()) return null;
            if (string.IsNullOrEmpty(uuid) || string.IsNullOrEmpty(dataBase64)) return null;

            byte[] data;
            try
            {
                data = Convert.FromBase64String(dataBase64);
            }
            catch (FormatException)
            {
                return null;
            }
            if (data.Length == 0 || data.Length > MaxAttachmentBytes) return null;

            string extension = ImageExtension(data);
            if (extension == null) return null;

            PwDatabase db = SelectDatabase(dbFileName);
            if (db == null) return null;
            PwEntry entry = BrowserAccess.FindEntry(db, new PwUuid(MemUtil.HexStringToByteArray(uuid)));
            if (entry == null) return null;
            BrowserAccess.RejectReadOnly(db);

            string name = UniqueAttachmentName(entry, SafeFileName(fileName, extension));

            entry.CreateBackup(db);
            entry.Binaries.Set(name, new ProtectedBinary(true, data));
            entry.Touch(true);
            _host.MainWindow.BeginInvoke(new dlgSaveDB(saveDB), db);
            return name;
        }

        // Dateityp anhand der ersten Bytes; null, wenn es kein unterstütztes Bild ist
        private static string ImageExtension(byte[] d)
        {
            if (d.Length >= 8 && d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47) return ".png";
            if (d.Length >= 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF) return ".jpg";
            if (d.Length >= 6 && d[0] == 0x47 && d[1] == 0x49 && d[2] == 0x46 && d[3] == 0x38) return ".gif";
            if (d.Length >= 12 && d[0] == 0x52 && d[1] == 0x49 && d[2] == 0x46 && d[3] == 0x46
                && d[8] == 0x57 && d[9] == 0x45 && d[10] == 0x42 && d[11] == 0x50) return ".webp";
            if (d.Length >= 2 && d[0] == 0x42 && d[1] == 0x4D) return ".bmp";
            return null;
        }

        // Nur unkritische Zeichen, passende Endung, sonst Screenshot mit Datum und Uhrzeit
        private static string SafeFileName(string requested, string extension)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (requested ?? "").Trim())
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.') sb.Append(c);
            string name = sb.ToString().Trim().TrimStart('.');
            if (name.Length > 80) name = name.Substring(0, 80);
            if (name.Length == 0) name = "Screenshot " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            if (!name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                int dot = name.LastIndexOf('.');
                if (dot > 0) name = name.Substring(0, dot);
                name += extension;
            }
            return name;
        }

        private static string UniqueAttachmentName(PwEntry entry, string name)
        {
            if (entry.Binaries.Get(name) == null) return name;
            string stem = System.IO.Path.GetFileNameWithoutExtension(name);
            string ext = System.IO.Path.GetExtension(name);
            for (int i = 2; i < 1000; i++)
            {
                string candidate = stem + " (" + i + ")" + ext;
                if (entry.Binaries.Get(candidate) == null) return candidate;
            }
            return stem + " " + Guid.NewGuid().ToString("N").Substring(0, 8) + ext;
        }
    }

    public partial class FerryService
    {
        private volatile bool _ferryUnlockInProgress;
        // Eine von KeePassFerry angestoßene Schlüsselabfrage ist offen (Kopplung wartet auf das Ergebnis)
        internal bool UnlockInProgress { get { return _ferryUnlockInProgress; } }
        private System.Windows.Forms.Timer _unlockWatchTimer;

        // Nach einem Entsperr-Anstoß 8 s lang (alle 0,3 s): Windows-Hello-Abfrage oder KeePass-Dialog nach vorne holen.
        // Unabhängig von Fensterereignissen, weil KeePassWinHello die Schlüsselabfrage direkt durch Hello ersetzt.
        // Läuft auf dem UI-Thread (Aufruf aus mw.Invoke).
        private void WatchUnlockWindows()
        {
            if (_unlockWatchTimer != null)
            {
                _unlockWatchTimer.Stop();
                _unlockWatchTimer.Dispose();
            }
            var timer = new System.Windows.Forms.Timer { Interval = 300 };
            _unlockWatchTimer = timer;
            DateTime until = DateTime.UtcNow.AddSeconds(8);
            System.Windows.Forms.Form lastBrought = null;
            timer.Tick += (s, e) =>
            {
                bool done = DateTime.UtcNow > until;
                try
                {
                    if (!done && FerryForeground.BringHelloPrompt()) done = true;
                    if (!done)
                    {
                        System.Windows.Forms.Form top = KeePass.UI.GlobalWindowManager.TopWindow;
                        if (top != null && top.Visible && top != lastBrought && !(top is KeePass.Forms.MainForm))
                        {
                            FerryForeground.Bring(top);
                            lastBrought = top;
                        }
                    }
                }
                catch (Exception)
                {
                    done = true;
                }
                if (done)
                {
                    timer.Stop();
                    timer.Dispose();
                    if (_unlockWatchTimer == timer) _unlockWatchTimer = null;
                }
            };
            timer.Start();
        }
        /// <summary>
        /// Entfernt die Kopplung des anfragenden Browsers ("Kopplung zurücksetzen" in der Erweiterung), damit sich in
        /// den Optionen keine alten Kopplungen ansammeln. Nur die eigene: die Kennung kommt aus dem Kanal.
        /// </summary>
        [JsonRpcMethod]
        public bool RemoveOwnPairing()
        {
            string clientId = ClientMetadata != null ? ClientMetadata.ClientId : null;
            if (string.IsNullOrEmpty(clientId) || _keePassRpcPlugin.FerryIdentity == null) return false;
            _keePassRpcPlugin.FerryIdentity.RemoveClient(clientId);
            var mw = _host.MainWindow;
            mw.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { mw.SaveConfig(); });
            return true;
        }

        private static readonly object _diagLock = new object();
        private const long DiagMaxBytes = 2 * 1024 * 1024;

        // Nicht unter Dokumente: Dieser Ordner wird oft mit OneDrive synchronisiert (#31)
        internal static string DefaultDiagnosticLogPath()
        {
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeePassFerry", "diagnose.log");
        }

        // Diagnosemodus der Erweiterung (SetDiagnostics): eigene Zeilen des Plugins nur, wenn er eingeschaltet ist
        private const string DiagnosticsEnabledKey = "KeePassFerry.DiagnosticsEnabled";

        /// <summary>Die Erweiterung meldet ihren Schalter "Diagnoseprotokoll" (beim Verbinden und bei jeder Änderung)</summary>
        [JsonRpcMethod]
        public bool SetDiagnostics(bool enabled)
        {
            _host.CustomConfig.SetBool(DiagnosticsEnabledKey, enabled);
            return true;
        }

        internal bool DiagnosticsEnabled
        {
            get { return _host.CustomConfig.GetBool(DiagnosticsEnabledKey, false); }
        }

        /// <summary>Zeile des Plugins selbst ins Diagnoseprotokoll, nur bei eingeschaltetem Diagnosemodus</summary>
        internal void PluginDiag(string line)
        {
            if (DiagnosticsEnabled) FerryDiagLog(new[] { line });
        }

        private string DiagnosticLogPath()
        {
            string path = _host.CustomConfig.GetString("KeePassFerry.DiagnosticLogPath", "");
            return string.IsNullOrEmpty(path) ? DefaultDiagnosticLogPath() : path;
        }

        /// <summary>
        /// Ordner des Diagnoseprotokolls im Explorer öffnen, die Datei markiert, falls vorhanden.
        /// Der Pfad kommt nur aus der eigenen Konfiguration, nie von der Erweiterung.
        /// </summary>
        [JsonRpcMethod]
        public bool OpenDiagnosticLogFolder()
        {
            try
            {
                string path = DiagnosticLogPath();
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                string arguments = System.IO.File.Exists(path) ? "/select,\"" + path + "\"" : "\"" + System.IO.Path.GetDirectoryName(path) + "\"";
                System.Diagnostics.Process.Start("explorer.exe", arguments);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Diagnoseprotokoll der Erweiterung (nur wenn dort eingeschaltet): hängt Zeilen mit Zeitstempel an
        /// %LOCALAPPDATA%\KeePassFerry\diagnose.log an (anderer Pfad: KeePassFerry.DiagnosticLogPath in der Konfiguration).
        /// Über 2 MB wird die Datei nach diagnose.old.log verschoben.
        /// </summary>
        [JsonRpcMethod]
        public bool FerryDiagLog(string[] lines)
        {
            if (lines == null || lines.Length == 0) return true;
            try
            {
                string path = DiagnosticLogPath();
                lock (_diagLock)
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                    var info = new System.IO.FileInfo(path);
                    if (info.Exists && info.Length > DiagMaxBytes)
                    {
                        string old = System.IO.Path.ChangeExtension(path, ".old.log");
                        if (System.IO.File.Exists(old)) System.IO.File.Delete(old);
                        System.IO.File.Move(path, old);
                    }
                    var sb = new System.Text.StringBuilder();
                    string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    foreach (string line in lines)
                        sb.Append(stamp).Append(' ').Append((line ?? "").Replace("\r", " ").Replace("\n", " ")).Append("\r\n");
                    System.IO.File.AppendAllText(path, sb.ToString(), new System.Text.UTF8Encoding(false));
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Zustand für die Anzeige in der Erweiterung: "open" (mindestens eine Datenbank offen),
        /// "locked" (gesperrt) oder "closed" (keine Datenbank geladen)
        /// </summary>
        [JsonRpcMethod]
        public string GetWorkspaceState()
        {
            var mw = _host.MainWindow;
            string state = "closed";
            mw.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                foreach (KeePass.UI.PwDocument doc in mw.DocumentManager.Documents)
                {
                    if (doc.Database.IsOpen) { state = "open"; return; }
                    if (mw.IsFileLocked(doc)) state = "locked";
                }
            });
            return state;
        }

        // Namen der zuletzt offenen Datenbanken (Pfad → Name): in der gesperrten Datei ist der Name verschlüsselt
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _databaseNames =
            new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

        /// <summary>
        /// Gesperrte Datenbanken (Tabs) für die Liste im Popup: fileName und name (leer, wenn seit dem Start von
        /// KeePass noch nicht geöffnet)
        /// </summary>
        [JsonRpcMethod]
        public Jayrock.Json.JsonArray GetLockedDatabases()
        {
            var mw = _host.MainWindow;
            var result = new Jayrock.Json.JsonArray();
            mw.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                foreach (KeePass.UI.PwDocument doc in mw.DocumentManager.Documents)
                {
                    if (!mw.IsFileLocked(doc)) continue;
                    string path = doc.LockedIoc.Path;
                    string name;
                    if (!_databaseNames.TryGetValue(path, out name)) name = "";
                    result.Add(new Jayrock.Json.JsonObject { { "fileName", path }, { "name", name } });
                }
            });
            return result;
        }

        /// <summary>
        /// "opening" (KeePassFerry oder KeeLiveSync öffnet noch Datenbanken, danach Signal ALL_DATABASES_OPENED), "done" oder
        /// "unknown" (keines von beiden entsperrt mehrere, oder KeeLiveSync meldet es nicht)
        /// </summary>
        [JsonRpcMethod]
        public string GetUnlockStatus()
        {
            string status = "unknown";
            _host.MainWindow.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                status = _keePassRpcPlugin.UnlockStatus.Current;
            });
            return status;
        }

        /// <summary>
        /// Entsperrt eine gesperrte Datenbank im Hintergrund über KeePass' eigene Entsperr-Routine
        /// (wie "Arbeitsbereich entsperren" im Tray-Menü): Es erscheint nur die Schlüsselabfrage, die z. B.
        /// KeePassWinHello durch die Windows-Hello-Abfrage ersetzt. Das Hauptfenster wird nicht nach vorne geholt.
        /// Ergebnis: "started", "notLocked" oder "busy". Das Entsperren selbst läuft danach asynchron.
        /// </summary>
        [JsonRpcMethod]
        public string RequestUnlock()
        {
            return StartUnlock(null);
        }

        /// <summary>
        /// Wie RequestUnlock für eine bestimmte gesperrte Datenbank (Liste im Popup)
        /// </summary>
        [JsonRpcMethod]
        public string UnlockDatabase(string fileName)
        {
            return string.IsNullOrEmpty(fileName) ? "notLocked" : StartUnlock(fileName);
        }

        /// <summary>
        /// Sperrt alle Datenbanken wie "Arbeitsbereich sperren" in KeePass. Ergebnis: "started" oder, wenn ein Fenster von
        /// KeePass offen ist (z. B. ein Eintrag in Bearbeitung), wie bei RequestUnlock "busy"/"focused". Das Sperren läuft
        /// danach asynchron, weil KeePass bei ungespeicherten Änderungen nachfragen kann.
        /// </summary>
        [JsonRpcMethod]
        public string LockWorkspace()
        {
            var mw = _host.MainWindow;
            string result = "started";
            mw.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                if (_ferryUnlockInProgress || mw.UIIsInteractionBlocked() || !mw.Enabled || KeePass.UI.GlobalWindowManager.WindowCount > 0)
                {
                    result = FocusOpenDialog();
                    return;
                }
                // Rückfrage zum Speichern nicht hinter dem Browser
                bool asks = false;
                if (!KeePass.Program.Config.Application.FileClosing.AutoSave)
                    foreach (KeePassLib.PwDatabase db in mw.DocumentManager.GetOpenDatabases())
                        if (db.Modified) asks = true;
                mw.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate
                {
                    if (asks) mw.EnsureVisibleForegroundWindow(true, true);
                    mw.LockAllDocuments();
                });
            });
            return result;
        }

        // Ein KeePass-Dialog ist schon offen (z. B. Schlüsselabfrage beim Start): diesen nach vorne holen
        private string FocusOpenDialog()
        {
            try
            {
                System.Windows.Forms.Form top = KeePass.UI.GlobalWindowManager.TopWindow;
                if (top != null && top.Visible)
                {
                    bool fg = FerryForeground.Bring(top);
                    bool hello = FerryForeground.BringHelloPrompt();
                    // Für das Diagnoseprotokoll: welches Fenster, ob vorne, ob Hello-Abfrage gefunden
                    return "focused:" + top.GetType().FullName + ",opacity=" + top.Opacity + ",vorne=" + fg + ",hello=" + hello;
                }
                return "busy:" + (top == null ? "keinFenster" : top.GetType().FullName + ",unsichtbar")
                       + ",inProgress=" + _ferryUnlockInProgress + ",mwEnabled=" + _host.MainWindow.Enabled;
            }
            catch (Exception)
            {
                return "busy";
            }
        }

        // fileName null: aktiver Tab, sonst der erste gesperrte
        private string StartUnlock(string fileName)
        {
            var mw = _host.MainWindow;
            string result = "notLocked";
            mw.Invoke((System.Windows.Forms.MethodInvoker)delegate
            {
                KeePass.UI.PwDocument active = mw.DocumentManager.ActiveDocument;
                KeePass.UI.PwDocument locked = fileName == null && active != null && mw.IsFileLocked(active) ? active : null;
                foreach (KeePass.UI.PwDocument doc in mw.DocumentManager.Documents)
                {
                    if (locked != null) break;
                    if (mw.IsFileLocked(doc) && (fileName == null || doc.LockedIoc.Path == fileName))
                    {
                        locked = doc;
                        break;
                    }
                }
                // Keine gesperrte, aber auch keine offene Datenbank (z. B. Startdialog abgebrochen):
                // zuletzt verwendete Datenbank öffnen, es erscheint dieselbe Schlüsselabfrage
                KeePassLib.Serialization.IOConnectionInfo lastFile = null;
                if (locked == null)
                {
                    if (fileName != null) return;
                    bool anyOpen = false;
                    foreach (KeePass.UI.PwDocument doc in mw.DocumentManager.Documents)
                        if (doc.Database.IsOpen) anyOpen = true;
                    var last = KeePass.Program.Config.Application.LastUsedFile;
                    if (anyOpen || last == null || string.IsNullOrEmpty(last.Path)) return;
                    lastFile = last.CloneDeep();
                }
                if (_ferryUnlockInProgress || mw.UIIsAutoUnlockBlocked() || !mw.Enabled)
                {
                    result = FocusOpenDialog();
                    return;
                }
                _ferryUnlockInProgress = true;
                result = "started";
                WatchUnlockWindows();
                mw.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate
                {
                    try
                    {
                        if (locked == null)
                        {
                            mw.OpenDatabase(lastFile, null, false);
                            return;
                        }
                        mw.DocumentManager.ActiveDocument = locked;
                        // Private Entsperr-Routine von KeePass (Tray-Menü/Hotkey); Fallback: Datenbank direkt öffnen
                        var onFileLock = typeof(KeePass.Forms.MainForm).GetMethod("OnFileLock",
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        if (onFileLock != null)
                            onFileLock.Invoke(mw, new object[] { mw, EventArgs.Empty });
                        else
                            mw.OpenDatabase(locked.LockedIoc, null, false);
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        _ferryUnlockInProgress = false;
                        // OpenDatabase kehrt erst nach geschlossener Schlüsselabfrage zurück: weiter zu = abgebrochen
                        bool open = locked != null ? locked.Database.IsOpen : false;
                        if (locked == null)
                            foreach (KeePass.UI.PwDocument doc in mw.DocumentManager.Documents)
                                if (doc.Database.IsOpen) open = true;
                        // Abgebrochen: zurück zum vorher offenen Tab
                        if (!open && active != null && active != locked && active.Database.IsOpen)
                            mw.MakeDocumentActive(active);
                        if (!open && !_keePassRpcPlugin.DatabaseUnlock.ReportsCancelLater())
                            _keePassRpcPlugin.SignalAllManagedRPCClients(KeePassFerry.Models.DataExchange.Signal.UNLOCK_CANCELLED);
                    }
                });
            });
            return result;
        }
    }

    public class EntryExtras
    {
        public EntryExtraField[] fields;
        public EntryExtraAttachment[] attachments;
        public string notes;
        // Zwei-Faktor-Schlüssel vorhanden; Passkey als "Benutzer · Website" (null ohne Passkey)
        public bool hasOtp;
        // Schlüssel nur im Format von KeeOtp oder KeeTrayTOTP: die Erweiterung bietet das Umwandeln an
        public bool otpLegacy;
        public string passkey;
        // Chronik an: nur dann lassen sich Zwei-Faktor-Schlüssel und Passkey entfernen
        public bool historyKept;
    }

    public class EntryExtraField
    {
        public string name;
        public bool isProtected;
        public string value;
        // Berechneter Wert, wenn value Platzhalter enthält (#66); null sonst und bei geschützten Feldern
        public string computedValue;
        // Ein Formularfeld des Eintrags verweist auf dieses Stringfeld
        public bool linked;
        // Kennung des zugeordneten Feldes der Seite (HTML id bzw. name), null ohne Zuordnung
        public string fieldId;
        public string fieldName;
    }

    public class EntryExtraAttachment
    {
        public string name;
        public int size;
    }

    public class SetTotpResult
    {
        public string status;
        public string code;
        public int remainingSeconds;
    }
}
