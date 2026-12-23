namespace KeePassFerry.Models.DataExchange
{
    public enum Signal
    {
        /// <summary>
        /// 
        /// </summary>
        PLEASE_AUTHENTICATE = 0,
        /// <summary>
        /// deprecated?
        /// </summary>
        JSCALLBACKS_SETUP = 1,
        /// <summary>
        /// deprecated?
        /// </summary>
        ICECALLBACKS_SETUP = 2,

        DATABASE_OPENING = 3,
        DATABASE_OPEN = 4,
        DATABASE_CLOSING = 5,
        DATABASE_CLOSED = 6,
        DATABASE_SAVING = 7,
        DATABASE_SAVED = 8,
        DATABASE_DELETING = 9,
        DATABASE_DELETED = 10,
        DATABASE_SELECTED = 11,
        EXITING = 12,
        /// <summary>
        /// Von RequestUnlock angestoßene Schlüsselabfrage geschlossen, Datenbank weiter gesperrt
        /// </summary>
        UNLOCK_CANCELLED = 13,
        /// <summary>
        /// KeeLiveSync hat alle Datenbanken geöffnet (nach GetUnlockStatus "opening")
        /// </summary>
        ALL_DATABASES_OPENED = 14,
        /// <summary>
        /// Neuere Plugin-Version installiert (z. B. in einem anderen Windows-Konto), läuft erst nach einem Neustart von KeePass
        /// </summary>
        RESTART_PENDING = 15
    }
}