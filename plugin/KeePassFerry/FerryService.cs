using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using KeePass;
using KeePass.Forms;
using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Security;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using KeePassFerry.JsonRpc;
using KeePassFerry.Models;
using KeePassFerry.Models.DataExchange;
using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;

namespace KeePassFerry
{
    /// <summary>
    /// Provides an externally accessible API for common KeePass operations
    /// </summary>
    public partial class FerryService : FerryJsonRpcService
    {
        #region Class variables, constructor and destructor

        private readonly KeePassFerryExt _keePassRpcPlugin;
        private readonly IPluginHost _host;
        private readonly IconConverter _iconConverter;

        public FerryService(IPluginHost host, string[] standardIconsBase64, KeePassFerryExt plugin)
        {
            _keePassRpcPlugin = plugin;
            _host = host;
            _iconConverter = new IconConverter(host, _keePassRpcPlugin, standardIconsBase64);
        }

        #endregion

        #region KeePass GUI routines

        /// <summary>
        /// Halts thread until a DB is open in the KeePass application
        /// </summary>
        private bool EnsureDBisOpen()
        {
            // Eine offene Datenbank reicht, auch wenn in KeePass gerade ein gesperrter Tab vorne ist
            if (AnyOpenDatabase().IsOpen) return true;
            _host.MainWindow.BeginInvoke((MethodInvoker)delegate { PromptUserToOpenDb(null, true); });
            return AnyOpenDatabase().IsOpen;
        }

        // Datenbank des aktiven Tabs; ist er gesperrt, die erste offene
        private PwDatabase AnyOpenDatabase()
        {
            PwDatabase active = _host.Database;
            if (active.IsOpen) return active;
            List<PwDatabase> open = _host.MainWindow.DocumentManager.GetOpenDatabases();
            return open.Count > 0 ? open[0] : active;
        }

        private void PromptUserToOpenDb(IOConnectionInfo ioci, bool returnFocus)
        {
            //TODO: find out z-index of firefox and push keepass just behind it rather than right to the back
            //TODO: focus open DB dialog box if it's there

            IntPtr ffWindow = IntPtr.Zero;
            if (returnFocus) ffWindow = Native.GetForegroundWindowHandle();
            bool minimised = Program.MainForm.WindowState == FormWindowState.Minimized;
            bool trayed = Program.MainForm.IsTrayed();
            bool wasClosedOrLocked = !_host.Database.IsOpen || Program.MainForm.IsFileLocked(null);

            if (ioci == null)
                ioci = Program.Config.Application.LastUsedFile;

            // Aus dem Infobereich über KeePass selbst holen: Die native Wiederherstellung unten zeigt das Fenster, ohne
            // Form.Visible zu setzen. Danach blieb das X wirkungslos, wenn es in den Infobereich minimieren soll (#16)
            if (trayed)
                _host.MainWindow.EnsureVisibleForegroundWindow(true, false);

            if (!Native.IsUnix())
            {
                // We can't just Native.EnsureForegroundWindow() because most recent
                // Windows versions just flash the taskbar rather than actually focus 
                // the window without these shenanigans. We don't need to this.showOpenDB(ioci)
                // because any appropriate "enter master key" dialog is triggered after 
                // minimising and restoring the window
                Native.AttachToActiveAndBringToForeground(Program.MainForm.Handle);
            }
            else
            {
                Native.EnsureForegroundWindow(Program.MainForm.Handle);
                if (Program.MainForm.IsFileLocked(null) && !Program.MainForm.UIIsAutoUnlockBlocked())
                {
                    showOpenDB(ioci);
                }
            }

            Program.MainForm.Activate();

            // refresh the UI in case user cancelled the dialog box and/or KeePass 
            // native calls have left us in a bit of a weird state
            _host.MainWindow.UpdateUI(true, null, true, null, true, null, false);

            // Set the program state back to what is was unless the user has
            // configured "lock on minimise" in which case we always set it to Normal
            if (!Program.Config.Security.WorkspaceLocking.LockOnWindowMinimize)
            {
                minimised = false;
                trayed = false;
            }

            // Das Minimieren/Wiederherstellen oben löst bei "In den Infobereich minimieren" KeePass' eigene Logik aus: Das Fenster
            // ist zu sehen, gilt aber als versteckt (Form.Visible=false), und das X bleibt wirkungslos (#16)
            if (!trayed && !Program.MainForm.Visible)
                _host.MainWindow.EnsureVisibleForegroundWindow(true, false);

            Program.MainForm.WindowState = minimised ? FormWindowState.Minimized : FormWindowState.Normal;

            if (trayed)
            {
                Program.MainForm.Visible = false;
                Program.MainForm.UpdateTrayIcon();
            }

            // Make Firefox active again
            if (returnFocus) Native.EnsureForegroundWindow(ffWindow);

            MinimizeIfConfiguredAfterOpen(wasClosedOrLocked);
        }

        /// <summary>
        /// Honours KeePass's "Minimize main window after opening a database" option,
        /// which the window state restore in PromptUserToOpenDb would otherwise override
        /// </summary>
        private void MinimizeIfConfiguredAfterOpen(bool wasClosedOrLocked)
        {
            var workspaceLocking = Program.Config.Security.WorkspaceLocking;
            if (!wasClosedOrLocked ||
                !Program.Config.MainWindow.MinimizeAfterOpeningDatabase ||
                workspaceLocking.LockOnWindowMinimize ||
                (Program.Config.MainWindow.MinimizeToTray && workspaceLocking.LockOnWindowMinimizeToTray))
                return;

            // Deferred so it runs after the window state has been restored above
            _host.MainWindow.BeginInvoke((MethodInvoker)delegate
            {
                if (_host.Database.IsOpen && !Program.MainForm.IsFileLocked(null))
                {
                    // The native restore above can show a trayed window without updating Form.Visible,
                    // in which case WinForms ignores WindowState changes
                    if (!Program.MainForm.Visible)
                        Program.MainForm.Visible = true;
                    UIUtil.SetWindowState(Program.MainForm, FormWindowState.Minimized);
                }
            });
        }

        private bool showOpenDB(IOConnectionInfo ioci)
        {
            // KeePass does this on "show window" keypress. Not sure what it does but most likely does no harm to check here too
            if (Program.MainForm.UIIsInteractionBlocked())
            {
                return false;
            }

            // Make sure the login dialog (or options and other windows) are not already visible. Same behaviour as KP.
            if (GlobalWindowManager.WindowCount != 0) return false;

            // Prompt user to open database
            Program.MainForm.OpenDatabase(ioci, null, false);
            return true;
        }

        private delegate void dlgUpdateUINoSave();

        private void updateUINoSave()
        {
            _host.MainWindow.UpdateUI(false, null, true, null, true, null, true);
        }

        private delegate void dlgSaveDB(PwDatabase databaseToSave);

        private void saveDB(PwDatabase databaseToSave)
        {
            // store current active tab/db
            PwDocument currentActiveDoc = _host.MainWindow.DocumentManager.ActiveDocument;

            // change active tab
            PwDocument doc = _host.MainWindow.DocumentManager.FindDocument(databaseToSave);
            _host.MainWindow.DocumentManager.ActiveDocument = doc;

            // Geänderte Datenbank immer speichern
            if (_host.MainWindow.UIFileSave(false))
                _host.MainWindow.UpdateUI(false, null, true, null, true, null, false);

            // change tab back
            _host.MainWindow.DocumentManager.ActiveDocument = currentActiveDoc;
        }

        private void openGroupEditorWindow(PwGroup pg, PwDatabase db)
        {
            using (GroupForm gf = new GroupForm())
            {
                gf.InitEx(pg, false, _host.MainWindow.ClientIcons, _host.Database);

                gf.ShowInTaskbar = true;
                // Nur beim Öffnen vor den Browser holen; dauerhaft TopMost verdeckt sonst die Unterdialoge von KeePass
                gf.Shown += delegate { FerryForeground.Bring(gf); };
                if (gf.ShowDialog() == DialogResult.OK)
                    saveDB(db);
            }
        }

        private delegate void dlgOpenGroupEditorWindow(PwGroup pg, PwDatabase db);

        private void OpenLoginEditorWindow(PwEntry pe, PwDatabase db)
        {
            using (PwEntryForm ef = new PwEntryForm())
            {
                // Datenbank des Eintrags, nicht die aktive (bei mehreren offenen Datenbanken sonst falsche Symbole/Vorschläge)
                ef.InitEx(pe, PwEditMode.EditExistingEntry, db ?? _host.Database, _host.MainWindow.ClientIcons, false, false);

                ef.ShowInTaskbar = true;
                // Nur beim Öffnen vor den Browser holen. Dauerhaft TopMost legte die Unterdialoge von KeePass (z. B.
                // Stringfeld bearbeiten im Reiter "Erweitert") hinter das Fenster, KeePass hing dann
                ef.Shown += delegate { FerryForeground.Bring(ef); };
                if (ef.ShowDialog() == DialogResult.OK)
                    saveDB(db);
            }
        }

        private delegate void dlgOpenLoginEditorWindow(PwEntry pg, PwDatabase db);

        // A similar function is defined in KeePass MainForm_functions.cs but it's internal
        private IOConnectionInfo CompleteConnectionInfoUsingMru(IOConnectionInfo ioc)
        {
            if (string.IsNullOrEmpty(ioc.UserName) && string.IsNullOrEmpty(ioc.Password))
            {
                for (uint u = 0; u < _host.MainWindow.FileMruList.ItemCount; ++u)
                {
                    IOConnectionInfo iocMru = (_host.MainWindow.FileMruList.GetItem(u).Value as IOConnectionInfo);
                    if (iocMru == null)
                    {
                        continue;
                    }

                    if (iocMru.Path.Equals(ioc.Path, StrUtil.CaseIgnoreCmp))
                    {
                        ioc = iocMru.CloneDeep();
                        break;
                    }
                }
            }

            return ioc;
        }

        #endregion

        public static bool IsNet35OrNewer()
        {
            return Type.GetType("System.GCCollectionMode", false) != null;
        }

        public static bool IsNet45OrNewer()
        {
            return Type.GetType("System.Reflection.ReflectionContext", false) != null;
        }

        public static bool IsNet451OrNewer()
        {
            return Type.GetType("System.Runtime.GCLargeObjectHeapCompactionMode", false) != null;
        }

        private IOConnectionInfo SelectActiveDatabase(string fileName)
        {
            IOConnectionInfo ioci = null;

            if (!string.IsNullOrEmpty(fileName))
            {
                ioci = new IOConnectionInfo();
                ioci.Path = fileName;
                ioci = CompleteConnectionInfoUsingMru(ioci);
            }

            // Set the current document / database to be the one we've been asked to display (may already be the case)
            // This is because the minimise/restore trick utilised a few frames later prompts KeePass into raising an
            // "enter key" dialog for the currently active database. This little check makes sure that the user sees
            // the database they've asked for first (assuming the database they want is already open but locked)
            // We can't stop an unneccessary prompt being seen if the user has asked for a new database to be opened
            // and the current workspace is locked
            //
            // We do this regardless of whether the DB is already open or locked
            //
            //TODO: Need to verify this works OK with unusual circumstances like one DB open but others locked
            if (ioci != null)
                foreach (PwDocument doc in _host.MainWindow.DocumentManager.Documents)
                    if (doc.LockedIoc.Path == fileName ||
                        (doc.Database.IsOpen && doc.Database.IOConnectionInfo.Path == fileName))
                        _host.MainWindow.DocumentManager.ActiveDocument = doc;

            // before explicitly asking user to log into the correct DB we'll set up a "fake" document in KeePass
            // in the hope that the minimise/restore trick will get KeePass to prompt the user on our behalf
            // (regardless of state of existing documents and newly requested document)
            if (ioci != null
                && !(_host.MainWindow.DocumentManager.ActiveDocument.Database.IsOpen &&
                     _host.MainWindow.DocumentManager.ActiveDocument.Database.IOConnectionInfo.Path == fileName)
                && !(!_host.MainWindow.DocumentManager.ActiveDocument.Database.IsOpen &&
                     _host.MainWindow.DocumentManager.ActiveDocument.LockedIoc.Path == fileName))
            {
                PwDocument doc = _host.MainWindow.DocumentManager.CreateNewDocument(true);
                doc.LockedIoc = ioci;
            }

            return ioci;
        }

        private void OpenIfRequired(IOConnectionInfo ioci, bool returnFocus)
        {
            _host.MainWindow.BeginInvoke((MethodInvoker)delegate { PromptUserToOpenDb(ioci, returnFocus); });
        }

        // We can't just use the MatchAccuracyMethod found for the entry (in the conf parameter)
        // because the actual MAM to apply may have been modified based upon the specific URL(s) that
        // we're being asked to match against (the URLs shown in the browser rather than those 
        // contained within the entry)
        public static int BestMatchAccuracyForAnyURL(PwEntry pwe, EntryConfigv2 conf, string url, URLSummary urlSummary,
            MatchAccuracyMethod mam)
        {
            int bestMatchSoFar = MatchAccuracy.None;
            url = URLSummary.WithoutUserInfo(url);

            List<string> URLs = new List<string>(3);
            URLs.Add(pwe.Strings.ReadSafe("URL"));
            URLs.AddRange(Extensions.AllAdditionalUrls(pwe.Strings, conf));

            foreach (string storedUrl in URLs)
            {
                string entryURL = URLSummary.WithoutUserInfo(storedUrl);
                if (entryURL == url)
                    return MatchAccuracy.Best;

                // If we require very accurate matches, we can skip the more complex assessment below
                if (mam == MatchAccuracyMethod.Exact)
                    continue;

                int entryUrlQSStartIndex = entryURL.IndexOf('?');
                int urlQSStartIndex = url.IndexOf('?');
                string entryUrlExcludingQS = entryURL.Substring(0,
                    entryUrlQSStartIndex > 0 ? entryUrlQSStartIndex : entryURL.Length);
                string urlExcludingQS = url.Substring(0,
                    urlQSStartIndex > 0 ? urlQSStartIndex : url.Length);
                if (entryUrlExcludingQS == urlExcludingQS)
                    return MatchAccuracy.Close;

                // If we've already found a reasonable match, we can skip the rest of the assessment for subsequent URLs
                // apart from the check for matches against a hostname excluding query string
                if (bestMatchSoFar >= MatchAccuracy.HostnameAndPort)
                    continue;

                URLSummary entryUrlSummary = URLSummary.FromURL(entryURL);

                if (entryUrlSummary.HostnameAndPort == urlSummary.HostnameAndPort)
                    bestMatchSoFar = MatchAccuracy.HostnameAndPort;

                // If we need at least a matching hostname and port or we are missing the information needed to match
                // more loose components of the URL we have to skip these last tests
                if (mam == MatchAccuracyMethod.Hostname) continue;

                if (entryUrlSummary.Domain == null || urlSummary.Domain == null)
                {
                    if (bestMatchSoFar < MatchAccuracy.HostnameExcludingPort
                        && !string.IsNullOrWhiteSpace(entryUrlSummary.HostnameOnly)
                        && entryUrlSummary.HostnameOnly == urlSummary.HostnameOnly)
                    {
                        return MatchAccuracy.HostnameExcludingPort;
                    }

                    continue;
                }

                if (bestMatchSoFar < MatchAccuracy.HostnameExcludingPort
                    && entryUrlSummary.Domain.Hostname == urlSummary.Domain.Hostname)
                    bestMatchSoFar = MatchAccuracy.HostnameExcludingPort;

                if (bestMatchSoFar < MatchAccuracy.Domain
                    && entryUrlSummary.Domain.RegistrableDomain == urlSummary.Domain.RegistrableDomain)
                    bestMatchSoFar = MatchAccuracy.Domain;
            }

            return bestMatchSoFar;
        }

        private bool matchesAnyBlockedURL(PwEntry pwe, EntryConfigv2 conf, string url)
        {
            return conf.BlockedUrls != null && conf.BlockedUrls.Any(rule => IsUrlBlockedBy(rule, url));
        }

        private static readonly TimeSpan PatternTimeout = TimeSpan.FromMilliseconds(250);

        /// <summary>
        /// Passt die Adresse (ohne Benutzername und Passwort vor dem Server) zum Muster (regulärer Ausdruck) des Eintrags?
        /// Rechnet das Muster zu lange, gilt onTimeout.
        /// Ungültiges Muster: ArgumentException.
        /// </summary>
        internal static bool IsPatternMatch(string url, string pattern, bool onTimeout)
        {
            if (string.IsNullOrEmpty(pattern)) return false;
            try
            {
                return Regex.IsMatch(URLSummary.WithoutUserInfo(url), pattern, RegexOptions.None, PatternTimeout);
            }
            catch (RegexMatchTimeoutException)
            {
                return onTimeout;
            }
        }

        /// <summary>
        /// Gesperrte Adresse: derselbe Server samt Port (Subdomains zählen nicht), die Adresse selbst und alles darunter.
        /// http und https gelten gleich, in der Sperre darf das Protokoll fehlen.
        /// </summary>
        internal static bool IsUrlBlockedBy(string rule, string url)
        {
            if (string.IsNullOrWhiteSpace(rule) || string.IsNullOrEmpty(url)) return false;
            Uri blocked, page;
            if (!Uri.TryCreate(rule.Contains("://") ? rule.Trim() : "https://" + rule.Trim(), UriKind.Absolute, out blocked)
                || !Uri.TryCreate(url, UriKind.Absolute, out page))
                return rule == url;

            if (!(IsHttp(blocked) && IsHttp(page)) && blocked.Scheme != page.Scheme) return false;
            if (!string.Equals(blocked.IdnHost, page.IdnHost, StringComparison.OrdinalIgnoreCase)) return false;
            if (blocked.Port != page.Port && !(blocked.IsDefaultPort && page.IsDefaultPort)) return false;

            string start = (blocked.PathAndQuery + blocked.Fragment).TrimEnd('/');
            string rest = page.PathAndQuery + page.Fragment;
            if (!rest.StartsWith(start, StringComparison.Ordinal)) return false;
            return rest.Length == start.Length || "/?#&".IndexOf(rest[start.Length]) >= 0;
        }

        private static bool IsHttp(Uri uri)
        {
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }

        /// <summary>
        /// Finds the group that matches a UUID, else return the root group
        /// </summary>
        /// <param name="uuid">the unique ID of the group we're interested in.</param>
        /// <returns>Group that matches the UUID, else the root group.</returns>
        private PwGroup findMatchingGroup(string uuid)
        {
            PwGroup matchedGroup;
            if (!string.IsNullOrEmpty(uuid))
            {
                PwUuid pwuuid = new PwUuid(MemUtil.HexStringToByteArray(uuid));

                matchedGroup = BrowserAccess.FindGroup(_host.Database, pwuuid);
            }
            else
            {
                matchedGroup = _host.Database.RootGroup;
            }

            if (matchedGroup == null)
                throw new Exception("Could not find the group.");

            return matchedGroup;
        }

        // Abgelaufene Einträge "Ausblenden" (wie KeePassXC, Issue #10): solche Einträge gibt das Plugin nirgends an den
        // Browser (Ausfüllen, Treffer, Kontextmenü, Suche, Passkeys). Sonst "Erinnern" (macht die Erweiterung).
        internal const string HideExpiredConfigKey = "KeePassFerry.HideExpired";
        // Vorwarnung vor dem Ablaufdatum in Tagen (0 = keine); liest die Erweiterung für ihre Hinweise
        internal const string ExpiryWarnDaysConfigKey = "KeePassFerry.ExpiryWarnDays";
        internal static readonly int[] ExpiryWarnDaysChoices = { 0, 3, 7, 14, 30 };

        internal static int ExpiryWarnDays
        {
            get
            {
                long days = KeePass.Program.Config.CustomConfig.GetLong(ExpiryWarnDaysConfigKey, 7);
                return Array.IndexOf(ExpiryWarnDaysChoices, (int)days) >= 0 ? (int)days : 7;
            }
        }

        internal static bool HideExpired
        {
            get { return KeePass.Program.Config.CustomConfig.GetBool(HideExpiredConfigKey, false); }
        }

        internal static bool IsHiddenExpired(PwEntry pwe)
        {
            return pwe.Expires && pwe.ExpiryTime <= DateTime.UtcNow && HideExpired;
        }

        // Neues Ablaufdatum aus dem Speichern-Dialog der Erweiterung: null = unverändert, "never" = kein Ablauf,
        // sonst Zeitpunkt (ISO 8601, UTC)
        internal static void ApplyNewExpiry(PwEntry pwe, string newExpiry)
        {
            if (string.IsNullOrEmpty(newExpiry)) return;
            if (newExpiry == "never")
            {
                pwe.Expires = false;
                return;
            }
            DateTime when;
            if (!DateTime.TryParse(newExpiry, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
                    out when))
                return;
            pwe.Expires = true;
            pwe.ExpiryTime = DateTime.SpecifyKind(when, DateTimeKind.Utc);
        }

        private bool EntryIsInRecycleBin(PwEntry pwe, PwDatabase db)
        {
            PwGroup parent = pwe.ParentGroup;
            while (parent != null)
            {
                if (db.RecycleBinUuid.Equals(parent.Uuid))
                    return true;
                parent = parent.ParentGroup;
            }

            return false;
        }


        private bool ConfigIsCorrectVersion(PwDatabase db)
        {
            if (db.GetFerryConfig().Version == 3)
            {
                return true;
            }

            return false;
        }


        /// <summary>
        /// Symbol beim Aktualisieren: Ein eigenes Symbol des Eintrags bleibt. Nur ein Eintrag mit dem Standard-Schlüssel
        /// bekommt ein mitgeschicktes Website-Symbol; ohne Symbol in der Anfrage bleibt alles, wie es ist (#43)
        /// </summary>
        internal static void MergeIcon(PwEntry destination, PwEntry source)
        {
            bool destinationHasOwnIcon = !destination.CustomIconUuid.Equals(PwUuid.Zero) || destination.IconId != PwIcon.Key;
            bool sourceHasIcon = !source.CustomIconUuid.Equals(PwUuid.Zero) || source.IconId != PwIcon.Key;
            if (destinationHasOwnIcon || !sourceHasIcon) return;
            destination.IconId = source.IconId;
            destination.CustomIconUuid = source.CustomIconUuid;
        }

        /// <summary>
        /// Benutzername und Passwort beim Aktualisieren übernehmen. Referenzen (#62) bleiben stehen, wie bei KeePassXC:
        /// ein neues Passwort landet im Original, ein Benutzername als Referenz bleibt unverändert. Berechnete Werte
        /// (#66) schickt die Erweiterung zum Speichern als gespeicherten Wert (StoredValue) zurück: übernommen wird, was ankommt.
        /// </summary>
        internal static void MergeCredentials(PwEntry destination, PwEntry source, PwDatabase db, bool protectUserName,
            bool protectPassword)
        {
            string userName = source.Strings.ReadSafe(PwDefs.UserNameField);
            string userNameTarget;
            if (References.FindTarget(destination, PwDefs.UserNameField, db, out userNameTarget) == null)
                destination.Strings.Set(PwDefs.UserNameField, new ProtectedString(protectUserName, userName));
            string password = source.Strings.ReadSafe(PwDefs.PasswordField);
            if (!References.WriteThrough(destination, PwDefs.PasswordField, password, db, protectPassword))
                destination.Strings.Set(PwDefs.PasswordField, new ProtectedString(protectPassword, password));
        }

        /// <summary>
        /// Prüft einen aus Browserdaten gebauten Eintrag vor dem Speichern: Kein Wert darf einen neuen KeePass-Platzhalter
        /// enthalten. Erlaubt ist ein Platzhalter nur, wenn derselbe Wert schon an derselben Stelle im Zieleintrag steht
        /// (destination null: neuer Eintrag, dann gar nicht). Wirft PlaceholderRejectedException, bevor sich etwas ändert.
        /// </summary>
        internal static void RejectNewPlaceholders(PwEntry source, PwEntry destination)
        {
            EntryConfigv2 destConfig = destination == null ? null : destination.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            var storedUrls = new List<string>();
            if (destination != null)
            {
                storedUrls.Add(destination.Strings.ReadSafe(PwDefs.UrlField));
                storedUrls.AddRange(Extensions.AllAdditionalUrls(destination.Strings, destConfig));
            }

            foreach (KeyValuePair<string, ProtectedString> kv in source.Strings)
            {
                bool isUrl = kv.Key == PwDefs.UrlField || kv.Key.StartsWith(Extensions.AdditionalUrlFieldPrefix, StringComparison.OrdinalIgnoreCase);
                string[] stored = destination == null ? null
                    : isUrl ? storedUrls.ToArray()
                    : new[] { destination.Strings.Exists(kv.Key) ? destination.Strings.ReadSafe(kv.Key) : null };
                References.RejectNewPlaceholder(kv.Value.ReadString(), stored);
            }

            EntryConfigv2 sourceConfig = source.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (sourceConfig == null) return;
            References.RejectNewPlaceholder(sourceConfig.HttpRealm, destConfig == null ? null : destConfig.HttpRealm);
            if (sourceConfig.Fields == null) return;
            foreach (Field field in sourceConfig.Fields)
            {
                if (field == null || string.IsNullOrEmpty(field.Value)) continue;
                string name = null;
                if (destination != null)
                {
                    if (!string.IsNullOrEmpty(field.ValuePath) && field.ValuePath != "." && destination.Strings.Exists(field.ValuePath))
                        name = field.ValuePath;
                    else if (destConfig != null)
                        name = KnownStringOfField(field, destConfig.Fields, destination);
                }
                References.RejectNewPlaceholder(field.Value, name == null ? null : destination.Strings.ReadSafe(name));
            }
        }

        private void MergeEntries(PwEntry destination, PwEntry source, int urlMergeMode, PwDatabase db)
        {
            // We're updating the entry so can always convert the entry to v2 config format
            EntryConfigv2 destConfig = destination.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (destConfig == null)
                return;

            EntryConfigv2 sourceConfig = source.GetFerryConfigNormalised(MatchAccuracySettings.Default);
            if (sourceConfig == null)
                return;

            destination.CreateBackup(db);

            destination.Strings.Set("Title", new ProtectedString(
                _host.Database.MemoryProtection.ProtectTitle, source.Strings.ReadSafe("Title")));
            destConfig.HttpRealm = sourceConfig.HttpRealm;
            MergeIcon(destination, source);
            MergeCredentials(destination, source, db, _host.Database.MemoryProtection.ProtectUserName,
                _host.Database.MemoryProtection.ProtectPassword);
            Field[] previousFields = destConfig.Fields;
            destConfig.Fields = sourceConfig.Fields;
            MoveExtraFieldsToStrings(destination, destConfig.Fields, previousFields, db);

            // This algorithm could probably be made more efficient (lots of O(n) operations
            // but we're dealing with pretty small n so I've gone with the conceptually
            // easiest approach for now).

            List<string> destURLs = new List<string>();
            destURLs.Add(destination.Strings.ReadSafe("URL"));
            destURLs.AddRange(Extensions.AllAdditionalUrls(destination.Strings, destConfig));

            List<string> sourceURLs = new List<string>();
            sourceURLs.Add(source.Strings.ReadSafe("URL"));
            sourceURLs.AddRange(Extensions.AllAdditionalUrls(source.Strings, sourceConfig));

            switch (urlMergeMode)
            {
                case 1:
                    MergeInNewURLs(destURLs, sourceURLs);
                    break;
                case 2:
                    destURLs.RemoveAt(0);
                    MergeInNewURLs(destURLs, sourceURLs);
                    break;
                case 3:
                    if (sourceURLs.Count > 0)
                    {
                        foreach (string sourceUrl in sourceURLs)
                            if (!destURLs.Contains(sourceUrl))
                                destURLs.Add(sourceUrl);
                    }

                    break;
                case 4:
                    // No changes to URLs
                    break;
                case 5:
                    destURLs = sourceURLs;
                    break;
            }

            // These might not have changed but meh
            destination.Strings.Set("URL",
                new ProtectedString(_host.Database.MemoryProtection.ProtectUrl, destURLs[0]));
            // Zusätzliche Adressen stehen in den Feldern KP2A_URL_n (Extensions.SetAdditionalUrls); die frühere Liste
            // in den eigenen Einstellungen wird dabei geleert
            Extensions.SetAdditionalUrls(destination.Strings, destURLs.GetRange(1, destURLs.Count - 1));
            destConfig.AltUrls = new string[0];

            destination.SetFerryConfig(destConfig);
            destination.Touch(true);
        }

        private static void MergeInNewURLs(List<string> destURLs, List<string> sourceURLs)
        {
            if (sourceURLs.Count > 0)
            {
                for (int i = sourceURLs.Count - 1; i >= 0; i--)
                {
                    string sourceUrl = sourceURLs[i];

                    if (!destURLs.Contains(sourceUrl))
                    {
                        destURLs.Insert(0, sourceUrl);
                    }
                    else if (i == 0)
                    {
                        // Promote the URL from alternative URL list to primary URL
                        destURLs.Remove(sourceUrl);
                        destURLs.Insert(0, sourceUrl);
                    }
                }
            }
        }
        
        private PwDatabase SelectDatabase(string dbFileName)
        {
            PwDatabase chosenDB = AnyOpenDatabase();
            if (!string.IsNullOrEmpty(dbFileName))
            {
                try
                {
                    List<PwDatabase> allDBs = _host.MainWindow.DocumentManager.GetOpenDatabases();
                    foreach (PwDatabase db in allDBs)
                        if (db.IOConnectionInfo.Path == dbFileName)
                        {
                            chosenDB = db;
                            break;
                        }
                }
                catch (Exception)
                {
                    // If we fail to find a suitable DB for any reason we'll just continue as if no restriction had been requested
                }
            }

            return chosenDB;
        }
    }
}