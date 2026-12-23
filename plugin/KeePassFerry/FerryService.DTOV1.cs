using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Security;
using KeePassLib.Utility;
using KeePassFerry.Models;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;

namespace KeePassFerry
{
    public partial class FerryService
    {
        #region Utility functions to convert between KeePassFerry object schema and KeePass schema

        private LightEntry GetEntryFromPwEntry(PwEntry pwe, int matchAccuracy, bool fullDetails, PwDatabase db)
        {
            return GetEntryFromPwEntry(pwe, matchAccuracy, fullDetails, db, false);
        }

        private LightEntry GetEntryFromPwEntry(PwEntry pwe, int matchAccuracy, bool fullDetails, PwDatabase db,
            bool abortIfHidden)
        {
            EntryConfigv2 conf = pwe.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (conf == null)
                return null;
            return GetEntryFromPwEntry(pwe, conf, matchAccuracy, fullDetails, db, abortIfHidden);
        }

        private LightEntry GetEntryFromPwEntry(PwEntry pwe, EntryConfigv2 conf, int matchAccuracy, bool fullDetails,
            PwDatabase db, bool abortIfHidden)
        {
            ArrayList formFieldList = new ArrayList();
            ArrayList URLs = new ArrayList();
            bool alwaysAutoFill = false;
            bool neverAutoFill = false;
            bool alwaysAutoSubmit = false;
            bool neverAutoSubmit = false;
            int priority = 0;
            string usernameValue = "";

            if (!string.IsNullOrEmpty(pwe.Strings.ReadSafe("URL")))
            {
                URLs.Add(pwe.Strings.ReadSafe("URL"));
            }

            // Hide always blocks if matcher is even present
            if (abortIfHidden && conf.MatcherConfigs.Any(mc => mc.MatcherType == EntryMatcherType.Hide))
                return null;

            foreach (string additionalUrl in Extensions.AllAdditionalUrls(pwe.Strings, conf))
                if (!URLs.Contains(additionalUrl)) URLs.Add(additionalUrl);

            foreach (Field ff in conf.Fields)
            {
                if (!fullDetails && ff.ValuePath != PwDefs.UserNameField)
                    continue;

                string displayName = ff.Name;
                string ffValue = ff.Value;
                string htmlName = "";
                string htmlId = "";
                FormFieldType htmlType = Utilities.FieldTypeToFormFieldType(ff.Type);

                // Currently we can only have one custommatcher. If that changes and someone tries to use this old
                // version with a newer DB things will break so they will have to upgrade again to fix it.
                var customMatcherConfig =
                    ff.MatcherConfigs.FirstOrDefault(mc => mc != null && mc.CustomMatcher != null);
                if (customMatcherConfig != null)
                {
                    if (customMatcherConfig.CustomMatcher.Names != null)
                    {
                        htmlName = customMatcherConfig.CustomMatcher.Names.FirstOrDefault() ?? "";
                    }

                    if (customMatcherConfig.CustomMatcher.Ids != null)
                    {
                        htmlId = customMatcherConfig.CustomMatcher.Ids.FirstOrDefault() ?? "";
                    }

                    if (customMatcherConfig.CustomMatcher.Types != null)
                    {
                        htmlType = FormField.FormFieldTypeFromHtmlTypeOrFieldType(
                            customMatcherConfig.CustomMatcher.Types.FirstOrDefault() ?? "", ff.Type);
                    }
                }

                if (ff.Type == FieldType.Password && ff.ValuePath == PwDefs.PasswordField)
                {
                    displayName = "KeePass password";
                    htmlType = FormFieldType.FFTpassword;
                }
                else if (ff.Type == FieldType.Text && ff.ValuePath == PwDefs.UserNameField)
                {
                    displayName = "KeePass username";
                    htmlType = FormFieldType.FFTusername;
                }

                ffValue = ff.ValuePath == "." ? ff.Value : _keePassRpcPlugin.GetPwEntryString(pwe, ff.ValuePath, db);

                // Referenzen und Feld-Platzhalter immer auflösen (#62)
                string derefValue = References.Resolve(pwe, ffValue, db);

                if (fullDetails)
                {
                    if (!string.IsNullOrEmpty(ffValue))
                    {
                        var formField = new FormField(htmlName, displayName, derefValue, htmlType, htmlId, ff.Page,
                            ff.PlaceholderHandling.GetValueOrDefault(PlaceholderHandling.Default));
                        // Wert aus einem geschützten Feld des Eintrags (Stringfeld, Benutzername, Passwort): verdeckt anzeigen (#50)
                        var source = ff.ValuePath != "." && !string.IsNullOrEmpty(ff.ValuePath) ? pwe.Strings.Get(ff.ValuePath) : null;
                        formField.Protected = source != null && source.IsProtected;
                        if (References.IsComputed(pwe, ffValue, db)) formField.StoredValue = ffValue;
                        formField.InString = ff.ValuePath != "." && !string.IsNullOrEmpty(ff.ValuePath) && !PwDefs.IsStandardField(ff.ValuePath);
                        formFieldList.Add(formField);
                    }
                }
                else
                {
                    usernameValue = derefValue;
                }
            }

            string imageData = _iconConverter.iconToBase64(pwe.CustomIconUuid, pwe.IconId);

            if (fullDetails)
            {
                switch (conf.Behaviour)
                {
                    case EntryAutomationBehaviour.AlwaysAutoFill:
                        alwaysAutoFill = true;
                        alwaysAutoSubmit = false;
                        neverAutoFill = false;
                        neverAutoSubmit = false;
                        break;
                    case EntryAutomationBehaviour.NeverAutoSubmit:
                        alwaysAutoFill = false;
                        alwaysAutoSubmit = false;
                        neverAutoFill = false;
                        neverAutoSubmit = true;
                        break;
                    case EntryAutomationBehaviour.AlwaysAutoFillAlwaysAutoSubmit:
                        alwaysAutoFill = true;
                        alwaysAutoSubmit = true;
                        neverAutoFill = false;
                        neverAutoSubmit = false;
                        break;
                    case EntryAutomationBehaviour.NeverAutoFillNeverAutoSubmit:
                        alwaysAutoFill = false;
                        alwaysAutoSubmit = false;
                        neverAutoFill = true;
                        neverAutoSubmit = true;
                        break;
                    case EntryAutomationBehaviour.AlwaysAutoFillNeverAutoSubmit:
                        alwaysAutoFill = true;
                        alwaysAutoSubmit = false;
                        neverAutoFill = false;
                        neverAutoSubmit = true;
                        break;
                    case EntryAutomationBehaviour.Default:
                        alwaysAutoFill = false;
                        alwaysAutoSubmit = false;
                        neverAutoFill = false;
                        neverAutoSubmit = false;
                        break;
                }

                priority = 0;
            }

            if (fullDetails)
            {
                string realm = "";
                if (!string.IsNullOrEmpty(conf.HttpRealm))
                    realm = conf.HttpRealm;

                FormField[] temp = (FormField[])formFieldList.ToArray(typeof(FormField));
                Entry kpe = new Entry(
                    (string[])URLs.ToArray(typeof(string)), realm,
                    pwe.Strings.ReadSafe(PwDefs.TitleField), temp,
                    MemUtil.ByteArrayToHexString(pwe.Uuid.UuidBytes),
                    alwaysAutoFill, neverAutoFill, alwaysAutoSubmit, neverAutoSubmit, priority,
                    GetGroupFromPwGroup(pwe.ParentGroup), imageData,
                    GetDatabaseFromPwDatabase(db, false, true), matchAccuracy);
                SetExtrasSummary(kpe, pwe, db);
                return kpe;
            }

            var light = new LightEntry((string[])URLs.ToArray(typeof(string)),
                pwe.Strings.ReadSafe(PwDefs.TitleField),
                MemUtil.ByteArrayToHexString(pwe.Uuid.UuidBytes),
                imageData, "username", usernameValue);
            SetExtrasSummary(light, pwe, db);
            return light;
        }

        private void SetExtrasSummary(LightEntry target, PwEntry pwe, PwDatabase db)
        {
            target.HasNotes = !string.IsNullOrEmpty(pwe.Strings.ReadSafe(PwDefs.NotesField).Trim());
            target.AttachmentCount = (int)pwe.Binaries.UCount;
            target.HasPasskey = !string.IsNullOrEmpty(pwe.Strings.ReadSafe(FieldCredentialId));
            target.HasOtp = Totp.HasTotp(pwe);
            int leakCount = 0;
            HibpChecker hibp = _keePassRpcPlugin.Hibp;
            target.PasswordLeaked = HibpStatus.ShowResults && hibp != null && hibp.IsDatabaseEnabled(db, false)
                                    && HibpStatus.IsLeaked(pwe, out leakCount);
            target.PasswordLeakCount = leakCount;
            // Von der Datenleck-Prüfung ausgenommen (Popup: "Wieder prüfen" statt Warnung)
            target.PasswordLeakExcluded = HibpStatus.ShowResults && hibp != null && hibp.IsDatabaseEnabled(db, false)
                                          && HibpStatus.IsExcluded(pwe);
            target.UserNameFrom = ReferenceSourceTitle(pwe, PwDefs.UserNameField, db);
            target.PasswordFrom = ReferenceSourceTitle(pwe, PwDefs.PasswordField, db);
            target.PasswordComputed = References.IsComputed(pwe, pwe.Strings.ReadSafe(PwDefs.PasswordField), db);
            if (pwe.Expires)
            {
                target.ExpiryTime = pwe.ExpiryTime.ToUniversalTime()
                    .ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
                // Abstand zur letzten Änderung: meist der Zeitraum, mit dem das Ablaufdatum gesetzt wurde
                int days = (int)Math.Round((pwe.ExpiryTime - pwe.LastModificationTime).TotalDays);
                target.ExpiryIntervalDays = days > 0 ? days : 0;
            }
        }

        // Titel des Eintrags, aus dem eine Feldreferenz ihren Wert holt (ohne Titel: dessen Adresse); null ohne Referenz
        internal static string ReferenceSourceTitle(PwEntry pwe, string field, PwDatabase db)
        {
            string targetField;
            PwEntry source = References.FindTarget(pwe, field, db, out targetField);
            if (source == null) return null;
            string title = source.Strings.ReadSafe(PwDefs.TitleField);
            if (string.IsNullOrWhiteSpace(title)) title = source.Strings.ReadSafe(PwDefs.UrlField);
            return string.IsNullOrWhiteSpace(title) ? "?" : title;
        }

        private Group GetGroupFromPwGroup(PwGroup pwg)
        {
            string imageData = _iconConverter.iconToBase64(pwg.CustomIconUuid, pwg.IconId);
            return new Group(pwg.Name, MemUtil.ByteArrayToHexString(pwg.Uuid.UuidBytes),
                imageData, pwg.GetFullPath("/", false));
        }

        // Direkt nach dem Öffnen ändert KeePass bzw. das Plugin (Zwei-Faktor-Abgleich) noch Einträge auf dem Hauptthread;
        // liest dieser Thread gleichzeitig, scheitert das Aufzählen (InvalidOperationException). Dann kurz erneut versuchen
        private Database GetDatabaseFromPwDatabase(PwDatabase pwd, bool fullDetail, bool noDetail)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return ReadDatabase(pwd, fullDetail, noDetail);
                }
                catch (InvalidOperationException ex)
                {
                    if (attempt < 4)
                    {
                        System.Threading.Thread.Sleep(150);
                        continue;
                    }
                    return DatabaseReadFailed(ex);
                }
                catch (Exception ex)
                {
                    return DatabaseReadFailed(ex);
                }
            }
        }

        private Database DatabaseReadFailed(Exception ex)
        {
            if (_keePassRpcPlugin.logger != null)
                _keePassRpcPlugin.logger.WriteLine("Failed to parse database. Exception: " + ex);
            string message = (ex.Message ?? "").Replace("\\", "/").Replace("\"", "'");
            if (message.Length > 120) message = message.Substring(0, 120);
            PluginDiag("plugin datenbank nicht lesbar {\"art\":\"" + ex.GetType().Name + "\",\"meldung\":\"" + message + "\"}");
            return null;
        }

        // Liste ohne Details (Suche im Popup): auch Einträge ohne Adresse (#86); mit Details nur Einträge mit Adresse
        private Database ReadDatabase(PwDatabase pwd, bool fullDetail, bool noDetail)
        {
            if (fullDetail && noDetail)
                throw new ArgumentException("Don't be silly");

            PwGroup pwg = pwd.RootGroup;
            Group rt = GetGroupFromPwGroup(pwg);
            if (fullDetail)
                rt.ChildEntries = (Entry[])GetChildEntries(pwd, pwg, fullDetail, true);
            else if (!noDetail)
                rt.ChildLightEntries = GetChildEntries(pwd, pwg, fullDetail, false);

            if (!noDetail)
                rt.ChildGroups = GetChildGroups(pwd, pwg, true, fullDetail);

            return new Database(pwd.Name, pwd.IOConnectionInfo.Path, rt,
                (pwd == _host.Database) ? true : false,
                IconCache<string>.GetIconEncoding(pwd.IOConnectionInfo.Path) ?? "")
            {
                ReadOnly = IsDatabaseReadOnly(pwd)
            };
        }

        private static readonly Dictionary<string, KeyValuePair<DateTime, bool>> _readOnlyCache =
            new Dictionary<string, KeyValuePair<DateTime, bool>>();

        /// <summary>
        /// Lokale Datei schreibgeschützt (Attribut oder keine Schreibrechte, z. B. nur lesend geteilt)? Prüft durch Öffnen
        /// zum Schreiben ohne zu schreiben; Ergebnis 60 s zwischengespeichert. Im Zweifel (gesperrt, Netzwerkpfad, URL)
        /// beschreibbar, damit nichts fälschlich ausgeblendet wird. fresh: ohne den Zwischenspeicher prüfen (vor einer Änderung).
        /// </summary>
        internal static bool IsDatabaseReadOnly(PwDatabase pwd, bool fresh = false)
        {
            try
            {
                var ioc = pwd.IOConnectionInfo;
                if (ioc == null || !ioc.IsLocalFile()) return false;
                string path = ioc.Path;
                lock (_readOnlyCache)
                {
                    KeyValuePair<DateTime, bool> cached;
                    if (!fresh && _readOnlyCache.TryGetValue(path, out cached) && DateTime.UtcNow - cached.Key < TimeSpan.FromSeconds(60))
                        return cached.Value;
                }
                bool readOnly = false;
                var info = new System.IO.FileInfo(path);
                if (info.Exists && info.IsReadOnly)
                    readOnly = true;
                else if (info.Exists)
                {
                    try
                    {
                        using (new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Write,
                                   System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete)) { }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        readOnly = true;
                    }
                    catch (System.IO.IOException)
                    {
                        // gesperrt o. Ä.: nicht als schreibgeschützt werten
                    }
                }
                lock (_readOnlyCache) _readOnlyCache[path] = new KeyValuePair<DateTime, bool>(DateTime.UtcNow, readOnly);
                return readOnly;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void setPwEntryFromEntry(PwEntry pwe, Entry login)
        {
            IGuidService guidService = new GuidService();
            bool firstPasswordFound = false;
            EntryConfigv2 conf =
                (new EntryConfigv1(MatchAccuracySettings.Default))
                .ConvertToV2(new GuidService());
            List<Field> fields = new List<Field>();

            // Go through each form field, mostly just making a copy but with occasional tweaks such as default username and password selection
            // by convention, we'll always have the first text field as the username when both reading and writing from the EntryConfig
            foreach (FormField kpff in login.FormFieldList)
            {
                if (kpff.Type == FormFieldType.FFTpassword && !firstPasswordFound)
                {
                    var mc = string.IsNullOrEmpty(kpff.Id) && string.IsNullOrEmpty(kpff.Name)
                        ? new FieldMatcherConfig { MatcherType = FieldMatcherType.PasswordDefaultHeuristic }
                        : FieldMatcherConfig.ForSingleClientMatch(kpff.Id, kpff.Name, kpff.Type);
                    fields.Add(new Field
                    {
                        Page = Math.Max(kpff.Page, 1),
                        ValuePath = PwDefs.PasswordField,
                        Uuid = Convert.ToBase64String(guidService.NewGuid().ToByteArray()),
                        Type = FieldType.Password,
                        MatcherConfigs = new[] { mc }
                    });
                    if (pwe.Strings.ReadSafe(PwDefs.PasswordField) != kpff.Value) HibpChecker.Invalidate(pwe);
                    pwe.Strings.Set(PwDefs.PasswordField,
                        new ProtectedString(_host.Database.MemoryProtection.ProtectPassword, kpff.Value));
                    firstPasswordFound = true;
                }
                else if (kpff.Type == FormFieldType.FFTusername)
                {
                    var mc = string.IsNullOrEmpty(kpff.Id) && string.IsNullOrEmpty(kpff.Name)
                        ? new FieldMatcherConfig { MatcherType = FieldMatcherType.UsernameDefaultHeuristic }
                        : FieldMatcherConfig.ForSingleClientMatch(kpff.Id, kpff.Name, kpff.Type);
                    fields.Add(new Field
                    {
                        Page = Math.Max(kpff.Page, 1),
                        ValuePath = PwDefs.UserNameField,
                        Uuid = Convert.ToBase64String(guidService.NewGuid().ToByteArray()),
                        Type = FieldType.Text,
                        MatcherConfigs = new[] { mc }
                    });
                    pwe.Strings.Set(PwDefs.UserNameField,
                        new ProtectedString(_host.Database.MemoryProtection.ProtectUserName, kpff.Value));
                }
                else
                {
                    var mc = FieldMatcherConfig.ForSingleClientMatch(kpff.Id, kpff.Name, kpff.Type);
                    fields.Add(new Field
                    {
                        Name = !string.IsNullOrEmpty(kpff.DisplayName) ? kpff.DisplayName : kpff.Name,
                        Page = Math.Max(kpff.Page, 1),
                        // Verknüpfung mit einem vorhandenen Stringfeld prüft MoveExtraFieldsToStrings am Zieleintrag
                        ValuePath = string.IsNullOrEmpty(kpff.StringName) ? "." : kpff.StringName,
                        Uuid = Convert.ToBase64String(guidService.NewGuid().ToByteArray()),
                        Type = Utilities.FormFieldTypeToFieldType(kpff.Type),
                        MatcherConfigs = new[] { mc },
                        Value = kpff.Value
                    });
                }
            }

            conf.Fields = fields.ToArray();
            List<string> altURLs = new List<string>();

            for (int i = 0; i < login.URLs.Length; i++)
            {
                string url = login.URLs[i];
                if (i == 0)
                {
                    // We can't use the framework Uri.Port property here because
                    // we are interested in whether it is explicit or not - the 
                    // Port property returns the default port for a protocol if 
                    // one is not explicitly included in the URL
                    URLSummary urlsum = URLSummary.FromURL(url);

                    // Require more strict default matching for entries that come
                    // with a port configured (user can override in the rare case
                    // that they want the loose domain-level matching)
                    if (!string.IsNullOrEmpty(urlsum.Port))
                    {
                        var mc = conf.MatcherConfigs.First(emc => emc.MatcherType == EntryMatcherType.Url);
                        mc.UrlMatchMethod = MatchAccuracyMethod.Hostname;
                    }

                    pwe.Strings.Set("URL", new ProtectedString(_host.Database.MemoryProtection.ProtectUrl, url ?? ""));
                }
                else
                    altURLs.Add(url);
            }

            Extensions.SetAdditionalUrls(pwe.Strings, altURLs);
            conf.AltUrls = new string[0];
            conf.HttpRealm = string.IsNullOrEmpty(login.HTTPRealm) ? null : login.HTTPRealm;
            conf.Version = 2;

            // Set some of the string fields
            pwe.Strings.Set(PwDefs.TitleField,
                new ProtectedString(_host.Database.MemoryProtection.ProtectTitle, login.Title ?? ""));

            // update the icon for this entry (in most cases we'll 
            // just detect that it is the same standard icon as before)
            PwUuid customIconUUID = PwUuid.Zero;
            PwIcon iconId = PwIcon.Key;
            if (login.IconImageData != null
                && login.IconImageData.Length > 0
                && _iconConverter.base64ToIcon(ClientMetadata, login.IconImageData, ref customIconUUID, ref iconId))
            {
                if (ReferenceEquals(customIconUUID, PwUuid.Zero))
                    pwe.IconId = iconId;
                else
                    pwe.CustomIconUuid = customIconUUID;
            }

            pwe.SetFerryConfig(conf);
        }

        #endregion


        /// <summary>
        /// Returns a list of every entry in the database
        /// </summary>
        /// <param name="urlRequired">true = URL field must exist for a child entry to be returned, false = all entries are returned</param>
        /// <returns>all logins in the database subject to the urlRequired setting</returns>
        public Entry[] getAllLogins(bool urlRequired)
        {
            List<Entry> allEntries = new List<Entry>();

            // Make sure there is an active database
            if (!EnsureDBisOpen())
            {
                return null;
            }

            var output = _host.Database.RootGroup.GetEntries(true);

            foreach (PwEntry pwe in output)
            {
                if (EntryIsInRecycleBin(pwe, _host.Database) || IsHiddenExpired(pwe) || BrowserAccess.IsBlockedByGroup(pwe))
                    continue; // ignore if it's in the recycle bin (or expired and hidden)

                if (urlRequired && string.IsNullOrEmpty(pwe.Strings.ReadSafe("URL")))
                    continue; // ignore if it has no URL

                Entry kpe = (Entry)GetEntryFromPwEntry(pwe, MatchAccuracy.None, true, _host.Database, true);
                if (kpe != null) // is null if the entry is hidden from KeePassFerry
                {
                    allEntries.Add(kpe);
                }
            }

            allEntries.Sort(delegate(Entry e1, Entry e2) { return e1.Title.CompareTo(e2.Title); });
            return allEntries.ToArray();
        }


        /// <summary>
        /// Returns a list of every entry contained within a group (not recursive)
        /// </summary>
        /// <param name="pwd">the database to search in</param>
        /// <param name="group">the group to search in</param>
        /// <param name="fullDetails">true = all details; false = some details ommitted (e.g. password)</param>
        /// <param name="urlRequired">true = URL field must exist for a child entry to be returned, false = all entries are returned</param>
        /// <returns>the list of every entry directly inside the group.</returns>
        private LightEntry[] GetChildEntries(PwDatabase pwd, PwGroup group, bool fullDetails, bool urlRequired)
        {
            List<Entry> allEntries = new List<Entry>();
            List<LightEntry> allLightEntries = new List<LightEntry>();

            if (group != null)
            {
                PwObjectList<PwEntry> output;
                output = group.GetEntries(false);

                foreach (PwEntry pwe in output)
                {
                    if (EntryIsInRecycleBin(pwe, pwd) || IsHiddenExpired(pwe) || BrowserAccess.IsBlockedByGroup(pwe))
                        continue; // ignore if it's in the recycle bin (or expired and hidden)

                    if (urlRequired && string.IsNullOrEmpty(pwe.Strings.ReadSafe("URL")))
                        continue;
                    if (fullDetails)
                    {
                        Entry kpe = (Entry)GetEntryFromPwEntry(pwe, MatchAccuracy.None, true, pwd, true);
                        if (kpe != null) // is null if the entry is hidden from KeePassFerry
                            allEntries.Add(kpe);
                    }
                    else
                    {
                        LightEntry kpe = GetEntryFromPwEntry(pwe, MatchAccuracy.None, false, pwd, true);
                        if (kpe != null) // is null if the entry is hidden from KeePassFerry
                            allLightEntries.Add(kpe);
                    }
                }

                if (fullDetails)
                {
                    return allEntries.ToArray();
                }

                // Reihenfolge wie in KeePass gespeichert, keine Sortierung nach Titel (#44)
                return allLightEntries.ToArray();
            }

            return null;
        }

        /// <summary>
        /// Returns a list of every group contained within a group
        /// </summary>
        /// <param name="group">the unique ID of the group we're interested in.</param>
        /// <param name="complete">true = recursive, including Entries too (direct child entries are not included)</param>
        /// <param name="fullDetails">true = all details; false = some details ommitted (e.g. password)</param>
        /// <returns>the list of every group directly inside the group.</returns>
        private Group[] GetChildGroups(PwDatabase pwd, PwGroup group, bool complete, bool fullDetails)
        {
            List<Group> allGroups = new List<Group>();

            if (pwd == null || group == null)
            {
                return null;
            }

            PwObjectList<PwGroup> output;
            output = group.Groups;

            foreach (PwGroup pwg in output)
            {
                if (pwd.RecycleBinUuid.Equals(pwg.Uuid) || BrowserAccess.IsGroupHiddenItself(pwg))
                    continue; // Papierkorb und für den Browser gesperrte Gruppen

                Group kpg = GetGroupFromPwGroup(pwg);

                if (complete)
                {
                    kpg.ChildGroups = GetChildGroups(pwd, pwg, true, fullDetails);
                    if (fullDetails)
                        kpg.ChildEntries = (Entry[])GetChildEntries(pwd, pwg, fullDetails, true);
                    else
                        kpg.ChildLightEntries = GetChildEntries(pwd, pwg, fullDetails, false);
                }

                allGroups.Add(kpg);
            }

            // Reihenfolge wie in KeePass gespeichert, keine Sortierung nach Titel (#44)
            return allGroups.ToArray();
        }
    }
}