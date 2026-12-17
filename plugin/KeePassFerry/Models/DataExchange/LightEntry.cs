namespace KeePassFerry.Models.DataExchange
{
    public class LightEntry
    {
        public string[] URLs;
        public string Title;
        public string UniqueID;
        public string UsernameValue;
        public string UsernameName;
        public string IconImageData;
        // KeePassFerry: Hinweis in der Trefferliste, dass Notizen, Anhänge, Passkey bzw. OTP am Eintrag hängen
        public bool HasNotes;
        public int AttachmentCount;
        public bool HasPasskey;
        public bool HasOtp;
        // KeePassFerry: Passwort laut Plugin "HIBP Offline Check" in Datenlecks gefunden (Anzahl, falls bekannt)
        public bool PasswordLeaked;
        public int PasswordLeakCount;
        // KeePassFerry: von der Datenleck-Prüfung ausgenommen ("Excluded" wie in HIBP Offline Check)
        public bool PasswordLeakExcluded;
        // KeePassFerry: Ablaufdatum ("Gültig bis", ISO 8601 UTC; null = kein Ablauf) und geschätzter Zeitraum in Tagen,
        // mit dem es gesetzt wurde (0 = unbekannt)
        public string ExpiryTime;
        public int ExpiryIntervalDays;
        // KeePassFerry: Benutzername bzw. Passwort ist eine Feldreferenz ({REF:…@I:…}): Titel des Eintrags, aus dem der
        // Wert stammt (#62); null = eigener Wert
        public string UserNameFrom;
        public string PasswordFrom;
        // KeePassFerry: Passwort wird beim Ausfüllen berechnet (Platzhalter wie {TIMEOTP}, #66); die Erweiterung bietet
        // dafür kein "Aktualisieren" an, das Plugin überschreibt es nicht
        public bool PasswordComputed;

        public LightEntry() { }

        public LightEntry(
            string[] urls,
            string title,
            string uniqueId,
            string iconImageData,
            string usernameName,
            string usernameValue)
        {
            URLs = urls;
            Title = title;
            UniqueID = uniqueId;
            IconImageData = iconImageData;
            UsernameName = usernameName;
            UsernameValue = usernameValue;
        }
    }
}