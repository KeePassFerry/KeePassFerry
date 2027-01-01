using System;
using System.Reflection;

namespace KeePassFerry
{
    /// <summary>
    /// Werden gerade mehrere Datenbanken nacheinander geöffnet? Von KeePassFerry selbst (DatabaseUnlock) oder von KeeLiveSync
    /// (KeeLiveSync.UnlockStatus ab 0.6.2, per Reflection ohne Verweis). Nur im UI-Thread von KeePass benutzen.
    /// </summary>
    internal sealed class KeeLiveSyncStatus
    {
        private readonly Action _allOpened;
        private PropertyInfo _busy;
        private EventInfo _changed;
        private EventHandler _handler;
        private bool _own;
        private Action _waiting;

        /// <param name="allOpened">wird aufgerufen, sobald die letzte Datenbank offen oder ihre Abfrage abgebrochen ist</param>
        internal KeeLiveSyncStatus(Action allOpened)
        {
            _allOpened = allOpened;
        }

        /// <summary>
        /// "opening" (es werden noch Datenbanken geöffnet, mit Windows Hello oder Masterpasswort), "done" oder "unknown"
        /// (keine Liste in KeePassFerry, und KeeLiveSync fehlt oder ist älter)
        /// </summary>
        internal string Current
        {
            get
            {
                if (_own) return "opening";
                string other = KeeLiveSync;
                return other == "unknown" && UnlockList.All.Count > 0 ? "done" : other;
            }
        }

        /// <summary>KeePassFerry beginnt oder beendet das gemeinsame Entsperren</summary>
        internal void SetOwn(bool opening)
        {
            if (_own == opening) return;
            _own = opening;
            if (Current != "opening") _allOpened();
        }

        /// <summary>Sofort ausführen oder, solange KeeLiveSync Datenbanken öffnet, sobald es fertig ist</summary>
        internal void WhenKeeLiveSyncIdle(Action action)
        {
            if (KeeLiveSync == "opening") _waiting += action;
            else action();
        }

        private string KeeLiveSync
        {
            get
            {
                try
                {
                    if (_busy == null && !Connect()) return "unknown";
                    return (bool)_busy.GetValue(null, null) ? "opening" : "done";
                }
                catch (Exception)
                {
                    return "unknown";
                }
            }
        }

        private bool Connect()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "KeeLiveSync") continue;
                Type type = assembly.GetType("KeeLiveSync.UnlockStatus", false);
                if (type == null) continue;
                PropertyInfo busy = type.GetProperty("Busy", BindingFlags.Public | BindingFlags.Static);
                EventInfo changed = type.GetEvent("Changed", BindingFlags.Public | BindingFlags.Static);
                if (busy == null || busy.PropertyType != typeof(bool) || changed == null || changed.EventHandlerType != typeof(EventHandler)) continue;
                EventHandler handler = OnChanged;
                changed.AddEventHandler(null, handler);
                _handler = handler;
                _changed = changed;
                _busy = busy;
                return true;
            }
            return false;
        }

        private void OnChanged(object sender, EventArgs e)
        {
            if (KeeLiveSync == "opening") return;
            Action waiting = _waiting;
            _waiting = null;
            if (waiting != null) waiting();
            if (Current != "opening") _allOpened();
        }

        internal void Disconnect()
        {
            if (_changed != null) _changed.RemoveEventHandler(null, _handler);
            _changed = null;
            _busy = null;
        }
    }
}
