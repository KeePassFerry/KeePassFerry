using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using KeePass.Forms;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Serialization;

namespace KeePassFerry
{
    /// <summary>
    /// Entsperren mit Windows Hello und gemeinsames Entsperren der Datenbanken aus der Liste in den Optionen (UnlockList).
    /// Beim Start von KeePass bekommt jede einen Tab; die mit Haken „Automatisch entsperren“ werden geöffnet, die übrigen
    /// bleiben gesperrt, bis man ihren Tab anklickt. Entsperrt man nach dem Sperren eine Datenbank, folgen alle gesperrten mit
    /// Haken: zuerst die mit Windows Hello nach einer Bestätigung, danach die übrigen über die Abfrage von KeePass.
    /// Andere Datenbanken bleiben unberührt. Öffnet KeeLiveSync gerade seine Datenbanken, wartet KeePassFerry, bis es fertig
    /// ist. Ablauf aus KeeLiveSync. Nur im UI-Thread benutzen.
    /// </summary>
    internal sealed class DatabaseUnlock : IDisposable
    {
        /// <summary>Meldungsfenster vor die anderen Programme holen (MB_SETFOREGROUND, MB_TOPMOST)</summary>
        private const MessageBoxOptions InFront = (MessageBoxOptions)0x50000;
        private const BindingFlags NonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo PromptIoc = typeof(KeyPromptForm).GetField("m_ioInfo", NonPublic);
        private static readonly FieldInfo PromptKey = typeof(KeyPromptForm).GetField("m_pKey", NonPublic);
        private static readonly FieldInfo AutoTyping = typeof(MainForm).GetField("m_bIsAutoTyping", NonPublic);
        private static readonly FieldInfo DocList = typeof(DocumentManagerEx).GetField("m_lDocs", NonPublic);
        private static readonly MethodInfo RecreateTabs = typeof(MainForm).GetMethod("RecreateUITabs", NonPublic);
        private static readonly MethodInfo SelectTab = typeof(MainForm).GetMethod("SelectUITab", NonPublic);

        /// <summary>Ein Durchgang, in dem mehrere Datenbanken nacheinander geöffnet werden</summary>
        private sealed class Run
        {
            /// <summary>Datenbank, deren Abfrage den Durchgang ausgelöst hat; sie ist danach aktiv</summary>
            internal UnlockDatabase Trigger;
            /// <summary>Windows Hello wurde gerade nicht bestätigt: nicht gleich noch einmal fragen</summary>
            internal bool Declined;
            /// <summary>Datenbank, deren Abfrage gerade abgebrochen wurde; sie bleibt gesperrt</summary>
            internal string Skip;
            /// <summary>Während des Wartens wieder gesperrt: nichts mehr öffnen</summary>
            internal bool Aborted;
            internal IntPtr ActiveWindow;
            /// <summary>Tab, der danach wieder aktiv ist</summary>
            internal PwDocument Return;
            internal Action Finished;
            internal readonly List<UnlockDatabase> Opened = new List<UnlockDatabase>();
            internal readonly Queue<UnlockDatabase> Open = new Queue<UnlockDatabase>();
            internal readonly Dictionary<string, CompositeKey> Keys = new Dictionary<string, CompositeKey>();
        }

        private readonly MainForm _main;
        private readonly KeeLiveSyncStatus _status;
        private readonly Action _cancelled;

        private Run _run;
        /// <summary>KeePassFerry öffnet gerade selbst eine Datenbank (eigene Abfragen nicht beantworten)</summary>
        private volatile bool _opening;
        private bool _confirming;
        private bool _shown;
        private bool _started;
        private bool _disposed;
        /// <summary>KeePass wurde mit gesperrten Datenbanken gestartet („Minimiert und gesperrt starten“)</summary>
        private bool _startLocked;
        private volatile UnlockDatabase _startTrigger;
        private string _startCancelled;
        /// <summary>Abfrage geschlossen, KeePassFerry öffnet die Datenbank gleich selbst (sicherer Desktop)</summary>
        private volatile bool _takeover;
        private bool _reportCancelled;
        /// <summary>Datenbank, deren Abfrage mit dem gespeicherten Schlüssel beantwortet wurde und die noch nicht offen ist</summary>
        private string _answered;
        /// <summary>Datenbank, die sich mit dem gespeicherten Schlüssel nicht öffnen ließ</summary>
        private string _rejected;
        /// <summary>Datenbank, für die Windows Hello zuletzt nicht bestätigt wurde; danach erscheint die normale Abfrage</summary>
        private string _declined;
        /// <summary>Datenbank, deren Hauptschlüssel gerade in der Abfrage von KeePass eingegeben wurde und die noch nicht offen ist</summary>
        private volatile string _typed;
        /// <summary>Datenbank, deren Tab beim Sperren aktiv war, wenn AfterLocking einen anderen aktiviert hat (_lockedFront)</summary>
        private UnlockDatabase _lockedTab;
        private string _lockedFront;
        private bool _lockPending;
        private readonly List<Action> _afterRun = new List<Action>();

        /// <param name="cancelled">wird aufgerufen, wenn ein selbst übernommenes Entsperren ohne offene Datenbank endet</param>
        internal DatabaseUnlock(MainForm main, KeeLiveSyncStatus status, Action cancelled)
        {
            _main = main;
            _status = status;
            _cancelled = cancelled;
            GlobalWindowManager.WindowAdded += OnWindowAdded;
            _main.FileOpened += OnFileOpened;
            _main.FileClosed += OnFileClosed;
            _main.FileSaved += OnFileSaved;
            _main.Shown += OnShown;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            GlobalWindowManager.WindowAdded -= OnWindowAdded;
            _main.FileOpened -= OnFileOpened;
            _main.FileClosed -= OnFileClosed;
            _main.FileSaved -= OnFileSaved;
            _main.Shown -= OnShown;
            RememberFront();
            HelloVault.Forget();
        }

        /// <summary>Datenbanken der Liste ohne die, die KeeLiveSync entsperrt</summary>
        private static List<UnlockDatabase> Databases
        {
            get { return UnlockList.All.Where(d => !UnlockList.BelongsToKeeLiveSync(d.Path)).ToList(); }
        }

        private static UnlockDatabase Find(IOConnectionInfo ioc)
        {
            if (ioc == null || string.IsNullOrEmpty(ioc.Path)) return null;
            return Databases.FirstOrDefault(d => UnlockList.Same(d.Path, ioc.Path));
        }

        /// <summary>
        /// Ausführen, sobald KeePass alle anstehenden Nachrichten verarbeitet hat. Während einer Windows-Hello-Abfrage (auch der
        /// von KeeLiveSync) verarbeitet Windows eingereihte Aufrufe weiter, meldet aber keinen Leerlauf: so beginnt nichts
        /// Neues, solange eine Abfrage offen ist.
        /// </summary>
        private void Post(Action action)
        {
            if (_disposed || _main.IsDisposed || !_main.IsHandleCreated) return;
            try
            {
                _main.BeginInvoke(new Action(delegate
                {
                    EventHandler idle = null;
                    idle = delegate
                    {
                        Application.Idle -= idle;
                        if (!_disposed && !_main.IsDisposed) action();
                    };
                    Application.Idle += idle;
                }));
            }
            catch (InvalidOperationException)
            {
                // KeePass wird gerade beendet
            }
        }

        #region Abfrage des Hauptschlüssels

        private void OnWindowAdded(object sender, GwmWindowEventArgs e)
        {
            var form = e.Form as KeyPromptForm;
            if (form == null || PromptIoc == null || UnlockList.All.Count == 0) return;
            try
            {
                var ioc = PromptIoc.GetValue(form) as IOConnectionInfo;
                if (ioc == null) return;
                WatchTyped(form, ioc);
                if (_opening) return;
                WatchCancel(form, ioc);
                UnlockDatabase database = Find(ioc);
                // geöffnete Datenbank: KeePass lässt sich den Hauptschlüssel bestätigen (z. B. vor dem Exportieren)
                if (database == null || Document(database) != null || !UsesHello(database)) return;
                IntPtr active = HelloOwner.ActiveWindow;
                if (_shown)
                {
                    if (!_main.InvokeRequired && PromptKey != null) Answer(form, database, active);
                    else TakeOver(form, database, active);
                    return;
                }
                // Start von KeePass: andere Plugins sind noch nicht an der Reihe gewesen, erst danach übernehmen
                double opacity = form.Opacity;
                form.Opacity = 0;
                form.BeginInvoke(new Action(delegate
                {
                    if (TakeOver(form, database, active)) return;
                    if (!form.IsDisposed) form.Opacity = opacity;
                }));
            }
            catch (Exception)
            {
                // die Abfrage von KeePass bleibt
            }
        }

        /// <summary>Die Abfrage ist noch offen, also nicht schon von einem anderen Plugin beantwortet</summary>
        private static bool IsUnanswered(Form form)
        {
            return !form.IsDisposed && !form.Disposing && form.DialogResult == DialogResult.None;
        }

        /// <summary>
        /// Abfrage schließen und die Datenbank selbst öffnen: beim Start von KeePass (Windows Hello braucht ein sichtbares
        /// Fenster) und auf dem sicheren Desktop (dort kann Windows Hello nicht fragen)
        /// </summary>
        private bool TakeOver(KeyPromptForm form, UnlockDatabase database, IntPtr active)
        {
            if (!IsUnanswered(form) || _run != null) return false;
            _takeover = true;
            CloseForm(form, DialogResult.Cancel);
            if (_started) Post(delegate { Start(new Run { Trigger = database, ActiveWindow = active }); });
            else _startTrigger = database;
            return true;
        }

        private static void CloseForm(Form form, DialogResult result)
        {
            form.Visible = false;
            form.Opacity = 0;
            form.DialogResult = result;
            form.Close();
        }

        /// <summary>
        /// Abfrage von KeePass mit dem gespeicherten Schlüssel beantworten. Sie bleibt bis zur Bestätigung offen: Wer das
        /// Entsperren angestoßen hat, hält es nicht für abgebrochen. Ohne Bestätigung erscheint sie wie gewohnt. Ausnahme:
        /// Wurde das Entsperren aus einem anderen Programm angestoßen (Browser, Auto-Type) und Windows Hello abgebrochen,
        /// gilt das ganze Entsperren als abgebrochen. Die übrigen Datenbanken folgen in OnFileOpened.
        /// </summary>
        private void Answer(KeyPromptForm form, UnlockDatabase database, IntPtr active)
        {
            if (_run != null || _confirming || !IsUnanswered(form)) return;
            if (_answered != null)
            {
                // der letzte Versuch führte zu keiner geöffneten Datenbank: normale Abfrage; der Tresor bleibt dabei für die übrigen offen
                if (_answered == database.Id) _rejected = database.Id;
                _answered = null;
                return;
            }
            _declined = null;
            if (WantsToType(new[] { database }, active) != null || !IsUnanswered(form)) return;
            CompositeKey key = null;
            bool cancelled = false;
            _confirming = true;
            try
            {
                Confirm(Databases.Where(d => UsesHello(d) && (d.Id == database.Id || IsDue(d))).ToList(), active);
                key = HelloVault.Load(database);
            }
            catch (HelloException ex)
            {
                cancelled = ex.Cancelled;
            }
            finally
            {
                _confirming = false;
            }
            if (!IsUnanswered(form)) return;
            if (key == null)
            {
                _declined = database.Id;
                ForgetIfAllClosed();
                if (cancelled && HelloOwner.IsOtherProgram(active)) CloseForm(form, DialogResult.Cancel);
                return;
            }
            _answered = database.Id;
            PromptKey.SetValue(form, key);
            CloseForm(form, DialogResult.OK);
            Post(delegate { CheckAnswered(database); });
        }

        /// <summary>
        /// Der gespeicherte Schlüssel passt nicht mehr (z. B. Hauptschlüssel auf einem anderen Gerät geändert): löschen, die
        /// Datenbank über die Abfrage von KeePass öffnen und mit den übrigen weitermachen
        /// </summary>
        private void CheckAnswered(UnlockDatabase database)
        {
            if (_answered != database.Id || Document(database) != null) return;
            if (_main.UIIsInteractionBlocked())
            {
                // KeePass lädt die Datei noch
                Post(delegate { CheckAnswered(database); });
                return;
            }
            _answered = null;
            HelloVault.Remove(database);
            if (_run == null) Start(new Run { Trigger = database });
        }

        /// <summary>Windows-Hello-Bestätigung für diese Datenbanken (entfällt, wenn sie im selben Entsperren schon erfolgt ist)</summary>
        private void Confirm(List<UnlockDatabase> databases, IntPtr active)
        {
            using (var owner = new HelloOwner(_main, active))
                HelloVault.Unlock(owner, databases.Count == 1
                    ? FerryText.T("KeePassFerry: unlock \"{0}\"", databases[0].Name)
                    : FerryText.T("KeePassFerry: unlock {0} databases", databases.Count));
        }

        /// <summary>
        /// An das Hauptpasswort erinnern, wenn es bei einer dieser Datenbanken lange nicht eingegeben wurde, und fragen, ob man
        /// es jetzt eingeben möchte. Als Meldungsfenster von Windows, damit währenddessen nichts Neues beginnt (siehe Post).
        /// </summary>
        /// <returns>Datenbank, die über die Abfrage von KeePass geöffnet werden soll, sonst null</returns>
        private UnlockDatabase WantsToType(IEnumerable<UnlockDatabase> databases, IntPtr active)
        {
            DateTime now = DateTime.UtcNow;
            UnlockDatabase database = databases.FirstOrDefault(d => UnlockList.IsReminderDue(d, now));
            if (database == null) return null;
            UnlockList.ReminderShown(now);
            _confirming = true;
            try
            {
                using (var owner = new HelloOwner(_main, active))
                    return MessageBox.Show(owner, FerryText.T("You have not entered the master password of \"{0}\" for {1} days. Enter it now so that you do not forget it?", database.Name, UnlockList.DaysSinceTyped(database, now)) +
                        "\n\n" + FerryText.T("With \"No\" you unlock with Windows Hello as usual, and KeePassFerry asks again tomorrow at the earliest."),
                        "KeePassFerry", MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, InFront) == DialogResult.Yes ? database : null;
            }
            finally
            {
                _confirming = false;
            }
        }

        /// <summary>Merken, dass der Hauptschlüssel eingegeben und nicht von einem Plugin eingesetzt wurde</summary>
        private void WatchTyped(KeyPromptForm form, IOConnectionInfo ioc)
        {
            form.FormClosed += delegate
            {
                UnlockDatabase database = form.DialogResult == DialogResult.OK && form.Opacity > 0 ? Find(ioc) : null;
                _typed = database != null ? database.Id : null;
            };
        }

        /// <summary>Abfrage von KeePass beobachten: Bricht man sie ab, kommt die nächste Datenbank an die Reihe</summary>
        private void WatchCancel(KeyPromptForm form, IOConnectionInfo ioc)
        {
            form.FormClosed += delegate
            {
                // unsichtbar geschlossen: von einem Plugin, nicht vom Benutzer
                if (form.DialogResult != DialogResult.Cancel || form.HasClosedWithExit || form.Opacity == 0) return;
                // sicherer Desktop: die Abfrage läuft in einem eigenen Thread
                if (_main.InvokeRequired) Post(delegate { AfterCancelled(ioc); });
                else AfterCancelled(ioc);
            };
        }

        /// <summary>
        /// Abfrage abgebrochen: mit den übrigen gesperrten Datenbanken mit Haken weitermachen, wenn KeePass entsperrt werden
        /// sollte, also noch keine offen ist
        /// </summary>
        private void AfterCancelled(IOConnectionInfo ioc)
        {
            UnlockDatabase database = Find(ioc);
            string id = database != null ? database.Id : null;
            if (!_shown)
            {
                _startCancelled = id;
                return;
            }
            bool declined = id != null && _declined == id;
            _declined = null;
            if (!_started || _run != null || _opening) return;
            List<PwDocument> docs = _main.DocumentManager.Documents;
            if (!docs.Any(IsUnlocked) && docs.Any(d => _main.IsFileLocked(d) && UnlockList.Same(d.LockedIoc.Path, ioc.Path)) &&
                IsAnyDue(id, declined)) Start(new Run { Declined = declined, Skip = id });
            else ForgetWhenDone();
        }

        #endregion

        #region Start von KeePass

        private void OnShown(object sender, EventArgs e)
        {
            _shown = true;
            // Stand festhalten, bevor KeeLiveSync eigene gesperrte Tabs anlegt
            _startLocked = _main.DocumentManager.Documents.Any(d => _main.IsFileLocked(d));
            // im Leerlauf: KeeLiveSync beginnt im selben Ereignis und kommt zuerst an die Reihe
            Post(OnStarted);
        }

        private void OnStarted()
        {
            // als Letzter eintragen: Hat ein anderes Plugin eine Abfrage schon beantwortet, fragt KeePassFerry nicht
            GlobalWindowManager.WindowAdded -= OnWindowAdded;
            GlobalWindowManager.WindowAdded += OnWindowAdded;
            // schon jetzt melden: sonst gälte das Öffnen zwischen KeeLiveSync und KeePassFerry kurz als beendet
            if (Databases.Count > 0 && (!_startLocked || _startTrigger != null)) _status.SetOwn(true);
            _status.WhenKeeLiveSyncIdle(delegate { Post(OpenAtStart); });
        }

        private void OpenAtStart()
        {
            _started = true;
            UnlockDatabase trigger = _startTrigger;
            _startTrigger = null;
            if (Databases.Count == 0)
            {
                _takeover = false;
                _status.SetOwn(false);
                return;
            }
            AddLockedTabs(Databases);
            if (_startLocked && trigger == null)
            {
                SortTabs(false);
                return;
            }
            Start(new Run
            {
                Trigger = trigger,
                Skip = _startCancelled,
                Finished = delegate
                {
                    // Datenbank von KeeLiveSync oder eine andere, nicht verwaltete im Vordergrund: dort lassen
                    PwDocument front = _main.DocumentManager.ActiveDocument;
                    SortTabs(front == null || !IsUnlocked(front) || Find(front.Database.IOConnectionInfo) != null);
                }
            });
        }

        /// <summary>Gesperrten Tab für jede Datenbank ohne Tab anlegen, wie KeePass mit „Minimiert und gesperrt starten“</summary>
        private void AddLockedTabs(IEnumerable<UnlockDatabase> databases)
        {
            List<UnlockDatabase> missing = databases.Where(d => Document(d) == null && Locked(d) == null && File.Exists(d.Path)).ToList();
            if (missing.Count == 0) return;
            foreach (UnlockDatabase d in missing)
                _main.DocumentManager.CreateNewDocument(false).LockedIoc = IOConnectionInfo.FromPath(d.Path);
            _main.UpdateUI(true, null, true, null, true, null, false);
        }

        /// <summary>
        /// Tabs in die Reihenfolge der Liste bringen; Tabs anderer Datenbanken behalten ihren Platz. KeePass baut die Tabs
        /// aus seiner Dokumentliste neu auf.
        /// </summary>
        /// <param name="activate">die oberste geöffnete mit Haken „Automatisch entsperren“ in den Vordergrund holen</param>
        private void SortTabs(bool activate)
        {
            var docs = DocList != null ? DocList.GetValue(_main.DocumentManager) as List<PwDocument> : null;
            if (docs == null || RecreateTabs == null || SelectTab == null) return;
            List<UnlockDatabase> order = Databases;
            Func<PwDocument, int> rank = d =>
            {
                IOConnectionInfo ioc = IsUnlocked(d) ? d.Database.IOConnectionInfo : d.LockedIoc;
                return ioc == null ? -1 : order.FindIndex(x => UnlockList.Same(x.Path, ioc.Path));
            };
            List<int> slots = Enumerable.Range(0, docs.Count).Where(i => rank(docs[i]) >= 0).ToList();
            List<PwDocument> sorted = slots.Select(i => docs[i]).OrderBy(rank).ToList();
            if (!slots.Select(i => docs[i]).SequenceEqual(sorted))
            {
                for (int n = 0; n < slots.Count; n++) docs[slots[n]] = sorted[n];
                RecreateTabs.Invoke(_main, null);
                SelectTab.Invoke(_main, null);
            }
            if (!activate) return;
            PwDocument front = sorted.FirstOrDefault(d => IsUnlocked(d) && order[rank(d)].AutoUnlock);
            if (front != null && _main.DocumentManager.ActiveDocument != front) _main.MakeDocumentActive(front);
        }

        /// <summary>
        /// Beim Beenden: KeePass öffnet beim nächsten Start die zuletzt verwendete Datenbank. Steht sie in der Liste, wird die
        /// oberste mit Haken „Automatisch entsperren“ eingetragen, ohne eine solche keine. Eine andere bleibt eingetragen.
        /// </summary>
        private static void RememberFront()
        {
            var config = KeePass.Program.Config.Application;
            if (Find(config.LastUsedFile) == null) return;
            UnlockDatabase front = Databases.FirstOrDefault(d => d.AutoUnlock && File.Exists(d.Path));
            config.LastUsedFile = front != null ? IOConnectionInfo.FromPath(front.Path) : new IOConnectionInfo();
        }

        #endregion

        #region Öffnen, Schließen und Sperren

        private void OnFileOpened(object sender, FileOpenedEventArgs e)
        {
            PwDatabase db = e.Database;
            if (db == null || db.IOConnectionInfo == null) return;
            UnlockDatabase database = Find(db.IOConnectionInfo);
            string id = database != null ? database.Id : null;
            if (id != null && _rejected == id)
            {
                // mit der normalen Abfrage geöffnet: AfterOpened speichert den Schlüssel neu
                HelloVault.Remove(database);
                _rejected = null;
            }
            if (id != null && _answered == id) _answered = null;
            // selbst einen anderen Tab entsperrt: dort bleiben
            if (!_opening && id != _lockedFront) _lockedTab = null;
            bool declined = id != null && _declined == id;
            _declined = null;
            if (_started && !_opening && _run == null && IsAnyDue(id, declined)) Start(new Run { Declined = declined });
            if (id == null)
            {
                Post(ForgetWhenDone);
                return;
            }
            bool typed = _typed == id;
            _typed = null;
            Action after = delegate { AfterOpened(id, db, typed); };
            if (_run != null) _afterRun.Add(after);
            else
            {
                Post(after);
                Post(ForgetWhenDone);
            }
        }

        private void OnFileClosed(object sender, FileClosedEventArgs e)
        {
            ForgetIfAllClosed();
            if ((e.Flags & FileEventFlags.Locking) == 0) return;
            // mitten im gemeinsamen Entsperren gesperrt: nicht weiter öffnen
            if (_run != null && !_opening) _run.Aborted = true;
            if (_lockPending) return;
            // KeePass markiert die Tabs erst nach diesem Ereignis als gesperrt
            _lockPending = true;
            Post(AfterLocking);
        }

        /// <summary>
        /// KeePass fragt beim Entsperren zuerst nach dem aktiven Tab. Nach dem Sperren deshalb die oberste Datenbank mit Haken
        /// „Automatisch entsperren“ aktivieren; nach dem Entsperren ist wieder der vorherige Tab aktiv, wenn er offen ist.
        /// War eine Datenbank aktiv, die nicht in der Liste steht, bleibt sie es.
        /// </summary>
        private void AfterLocking()
        {
            _lockPending = false;
            _lockedTab = null;
            _lockedFront = null;
            PwDocument active = _main.DocumentManager.ActiveDocument;
            if (active == null || !_main.IsFileLocked(active)) return;
            UnlockDatabase tab = Find(active.LockedIoc);
            UnlockDatabase front = Databases.FirstOrDefault(IsDue);
            if (tab == null || front == null || tab.Id == front.Id) return;
            _main.MakeDocumentActive(Locked(front));
            _lockedTab = tab;
            _lockedFront = front.Id;
        }

        /// <summary>
        /// Tresor nach dem Entsperren oder Ablegen verschließen, auch wenn Datenbanken offen sind: Jedes spätere Entsperren
        /// braucht eine neue Bestätigung. Läuft noch ein Durchgang, verschließt er ihn am Ende.
        /// </summary>
        private void ForgetWhenDone()
        {
            if (_run == null && _answered == null && !_confirming) HelloVault.Forget();
        }

        /// <summary>Tresor verschließen, wenn keine Datenbank der Liste mehr entsperrt ist</summary>
        private void ForgetIfAllClosed()
        {
            if (!_main.DocumentManager.Documents.Any(d => IsUnlocked(d) && Find(d.Database.IOConnectionInfo) != null)) HelloVault.Forget();
        }

        #endregion

        #region Gemeinsames Entsperren

        /// <summary>
        /// Durchgang beginnen: wartet auf Auto-Type (sonst landet der Text in einer Abfrage) und auf KeeLiveSync. Der Status
        /// für die Browser gilt ab sofort.
        /// </summary>
        private void Start(Run run)
        {
            _run = run;
            _status.SetOwn(true);
            Post(delegate { WhenAutoTypeDone(delegate { Continue(Prepare); }); });
        }

        private void Continue(Action<Run> step)
        {
            Run run = _run;
            _status.WhenKeeLiveSyncIdle(delegate
            {
                Post(delegate
                {
                    if (run == null || _run != run) return;
                    try
                    {
                        step(run);
                    }
                    catch (Exception)
                    {
                        Finish(run);
                    }
                });
            });
        }

        private void WhenAutoTypeDone(Action action)
        {
            if (!IsAutoTyping)
            {
                action();
                return;
            }
            EventHandler idle = null;
            idle = delegate
            {
                if (IsAutoTyping) return;
                Application.Idle -= idle;
                action();
            };
            Application.Idle += idle;
        }

        private bool IsAutoTyping
        {
            get { return AutoTyping != null && (bool)AutoTyping.GetValue(_main); }
        }

        /// <summary>
        /// Reihenfolge festlegen: zuerst die mit Windows Hello nach einer gemeinsamen Bestätigung, danach die übrigen. Ohne
        /// Bestätigung bleiben die mit Windows Hello gesperrt; nur die auslösende fragt KeePass dann normal ab.
        /// </summary>
        private void Prepare(Run run)
        {
            if (run.Aborted)
            {
                Finish(run);
                return;
            }
            PwDocument active = _main.DocumentManager.ActiveDocument;
            if (active != null && IsUnlocked(active)) run.Return = active;
            Func<UnlockDatabase, bool> isTrigger = d => run.Trigger != null && d.Id == run.Trigger.Id;
            List<UnlockDatabase> targets = Databases.Where(d => Document(d) == null && (isTrigger(d) || (d.Id != run.Skip && IsDue(d)))).ToList();
            List<UnlockDatabase> hello = targets.Where(UsesHello).ToList();
            IntPtr window = run.ActiveWindow != IntPtr.Zero ? run.ActiveWindow : HelloOwner.ActiveWindow;
            if (!run.Declined)
            {
                UnlockDatabase typed = WantsToType(hello, window);
                hello.Remove(typed);
                if (run.Aborted)
                {
                    Finish(run);
                    return;
                }
            }
            if (hello.Count > 0 && !run.Declined)
            {
                _confirming = true;
                try
                {
                    Confirm(hello, window);
                    foreach (UnlockDatabase d in hello)
                    {
                        CompositeKey key = HelloVault.Load(d);
                        if (key != null) run.Keys[d.Id] = key;
                    }
                }
                catch (HelloException)
                {
                    run.Declined = true;
                }
                finally
                {
                    _confirming = false;
                }
            }
            if (run.Declined) targets.RemoveAll(d => !isTrigger(d) && hello.Any(h => h.Id == d.Id));
            foreach (UnlockDatabase d in targets.Where(d => run.Keys.ContainsKey(d.Id))) run.Open.Enqueue(d);
            foreach (UnlockDatabase d in targets.Where(d => !run.Keys.ContainsKey(d.Id)).OrderBy(d => isTrigger(d) ? 0 : 1)) run.Open.Enqueue(d);
            Next(run);
        }

        private void Next(Run run)
        {
            if (run.Aborted || run.Open.Count == 0)
            {
                Finish(run);
                return;
            }
            UnlockDatabase database = run.Open.Dequeue();
            if (Document(database) == null)
            {
                CompositeKey key;
                run.Keys.TryGetValue(database.Id, out key);
                Open(database, key);
                // in der Abfrage „Beenden“ gewählt oder KeePass von außen beendet
                if (_disposed || _main.IsDisposed) return;
                if (Document(database) != null) run.Opened.Add(database);
            }
            // auf das Öffnen kann KeeLiveSync mit eigenen Datenbanken folgen: danach weiter
            Continue(Next);
        }

        private void Finish(Run run)
        {
            if (_run != run) return;
            _run = null;
            _takeover = false;
            try
            {
                if (run.Trigger != null && run.Trigger.Id != _lockedFront) _lockedTab = null;
                PwDocument front = _lockedTab != null ? Document(_lockedTab) : null;
                _lockedTab = null;
                if (front == null && run.Trigger != null) front = Document(run.Trigger);
                if (front == null && run.Return != null && IsUnlocked(run.Return)) front = run.Return;
                if (front == null) front = run.Opened.Select(d => Document(d)).FirstOrDefault(d => d != null);
                if (front != null && _main.DocumentManager.ActiveDocument != front) _main.MakeDocumentActive(front);
                if (run.Finished != null) run.Finished();
            }
            catch (Exception)
            {
                // Tabs bleiben, wie sie sind
            }
            _status.SetOwn(false);
            if (_reportCancelled)
            {
                _reportCancelled = false;
                if (!_main.DocumentManager.Documents.Any(IsUnlocked)) _cancelled();
            }
            foreach (Action action in _afterRun) Post(action);
            _afterRun.Clear();
            Post(ForgetWhenDone);
        }

        /// <summary>
        /// Ein Entsperren aus dem Browser endete ohne offene Datenbank. true: KeePassFerry öffnet sie noch selbst und meldet
        /// einen Abbruch am Ende
        /// </summary>
        internal bool ReportsCancelLater()
        {
            if (!_takeover && _answered == null) return false;
            _reportCancelled = true;
            return true;
        }

        /// <summary>Öffnen oder entsperren; ohne Schlüssel oder mit ungültigem Schlüssel über die Abfrage von KeePass</summary>
        private void Open(UnlockDatabase database, CompositeKey key)
        {
            PwDocument locked = Locked(database);
            IOConnectionInfo ioc = locked != null ? locked.LockedIoc.CloneDeep() : IOConnectionInfo.FromPath(database.Path);
            _opening = true;
            try
            {
                _main.OpenDatabase(ioc, key, false);
                if (key == null || _main.IsDisposed || Document(database) != null) return;
                HelloVault.Remove(database);
                _main.OpenDatabase(ioc, null, false);
            }
            finally
            {
                _opening = false;
            }
        }

        /// <summary>Gesperrt und mit Haken „Automatisch entsperren“</summary>
        private bool IsDue(UnlockDatabase d)
        {
            return d.AutoUnlock && Locked(d) != null && File.Exists(d.Path);
        }

        /// <param name="except">diese Datenbank zählt nicht</param>
        /// <param name="declined">Windows Hello nicht bestätigt: Datenbanken mit Windows Hello zählen nicht</param>
        private bool IsAnyDue(string except, bool declined)
        {
            return Databases.Any(d => d.Id != except && IsDue(d) && !(declined && UsesHello(d)));
        }

        private static bool UsesHello(UnlockDatabase d)
        {
            return d.Hello && HelloVault.Available && HelloVault.Has(d);
        }

        private static bool IsUnlocked(PwDocument d)
        {
            return d.Database != null && d.Database.IsOpen;
        }

        /// <summary>Entsperrter Tab der Datenbank oder null</summary>
        private PwDocument Document(UnlockDatabase database)
        {
            return _main.DocumentManager.Documents.FirstOrDefault(d =>
                IsUnlocked(d) && d.Database.IOConnectionInfo != null && UnlockList.Same(d.Database.IOConnectionInfo.Path, database.Path));
        }

        /// <summary>Gesperrter Tab der Datenbank oder null</summary>
        private PwDocument Locked(UnlockDatabase database)
        {
            return _main.DocumentManager.Documents.FirstOrDefault(d => _main.IsFileLocked(d) && UnlockList.Same(d.LockedIoc.Path, database.Path));
        }

        #endregion

        #region Schlüssel speichern

        /// <summary>Hauptschlüssel geändert und gespeichert: gespeicherten Schlüssel erneuern</summary>
        private void OnFileSaved(object sender, FileSavedEventArgs e)
        {
            PwDatabase db = e.Database;
            if (!e.Success || db == null || !db.IsOpen || db.IOConnectionInfo == null) return;
            UnlockDatabase database = Find(db.IOConnectionInfo);
            if (database == null || !database.Hello || !IsKeyOutdated(database, db)) return;
            string id = database.Id;
            Post(delegate { AfterOpened(id, db, false); });
        }

        private static bool IsKeyOutdated(UnlockDatabase database, PwDatabase db)
        {
            return !HelloVault.Has(database) ||
                Math.Abs((database.KeyChanged.ToUniversalTime() - db.MasterKeyChanged.ToUniversalTime()).TotalSeconds) > 1;
        }

        /// <summary>Nach dem Öffnen: Eingabe des Hauptpassworts merken, Schlüssel für Windows Hello ablegen oder erneuern</summary>
        private void AfterOpened(string id, PwDatabase db, bool typed)
        {
            UnlockDatabase database = Databases.FirstOrDefault(d => d.Id == id);
            if (database == null || !database.Hello || !db.IsOpen || db.MasterKey == null) return;
            // ohne bekannten Zeitpunkt (ältere Version) zählt ab jetzt
            bool noted = (typed || database.PasswordTyped == DateTime.MinValue) && HasPassword(db);
            if (noted) database.PasswordTyped = DateTime.UtcNow;
            bool stored = HelloVault.Available && IsKeyOutdated(database, db) && Store(_main, new[] { database });
            if (!noted && !stored) return;
            UnlockList.Save(UnlockList.All);
            _main.SaveConfig();
        }

        /// <summary>Der Hauptschlüssel enthält ein Passwort, nicht nur eine Schlüsseldatei oder das Windows-Konto</summary>
        private static bool HasPassword(PwDatabase db)
        {
            return db.MasterKey != null && db.MasterKey.ContainsType(typeof(KcpPassword));
        }

        /// <summary>Hauptschlüssel offener Datenbanken ablegen; höchstens eine Bestätigung</summary>
        private bool Store(Form owner, ICollection<UnlockDatabase> databases)
        {
            try
            {
                using (var window = new HelloOwner(owner, HelloOwner.ActiveWindow))
                    HelloVault.Unlock(window, FerryText.T("KeePassFerry: set up Windows Hello"));
                foreach (UnlockDatabase d in databases)
                {
                    PwDocument doc = Document(d);
                    if (doc == null) continue;
                    HelloVault.Store(d, doc.Database.MasterKey);
                    d.KeyChanged = doc.Database.MasterKeyChanged.ToUniversalTime();
                    d.PasswordTyped = HasPassword(doc.Database) ? DateTime.UtcNow : DateTime.MinValue;
                }
                return true;
            }
            catch (Exception ex)
            {
                var hello = ex as HelloException;
                if (hello == null || !hello.Cancelled)
                    MessageBox.Show(owner, FerryText.T("Windows Hello could not be set up: {0}", ex.Message), "KeePassFerry",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                Post(ForgetWhenDone);
            }
        }

        /// <summary>
        /// Liste aus den Optionen übernehmen. Für offene Datenbanken, bei denen Windows Hello neu eingeschaltet ist, wird der
        /// Schlüssel sofort gespeichert, sonst beim nächsten Entsperren.
        /// </summary>
        /// <returns>false: Windows Hello wurde nicht bestätigt, nichts übernommen</returns>
        internal bool Apply(Form owner, List<UnlockDatabase> items)
        {
            List<UnlockDatabase> before = UnlockList.All;
            Func<UnlockDatabase, UnlockDatabase> previous = d => before.FirstOrDefault(b => b.Id == d.Id);
            List<UnlockDatabase> enabled = items.Where(d => d.Hello && Document(d) != null && (previous(d) == null || !previous(d).Hello)).ToList();
            if (enabled.Count > 0 && !Store(owner, enabled)) return false;
            foreach (UnlockDatabase old in before.Where(b => !items.Any(d => d.Id == b.Id && d.Hello))) HelloVault.Remove(old);
            // ohne Datenbank mit Windows Hello auch der Tresor: beim nächsten Einschalten entsteht ein neuer ohne Abfrage
            if (!items.Any(d => d.Hello)) HelloVault.RemoveAll();
            foreach (UnlockDatabase d in items.Where(d => !d.Hello)) d.KeyChanged = d.PasswordTyped = DateTime.MinValue;
            UnlockList.Save(items);
            ForgetIfAllClosed();
            AddLockedTabs(items.Where(d => previous(d) == null && !UnlockList.BelongsToKeeLiveSync(d.Path)));
            SortTabs(false);
            return true;
        }

        #endregion
    }
}
