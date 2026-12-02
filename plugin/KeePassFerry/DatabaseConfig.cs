using System.Collections.Generic;
using KeePassFerry.Models.Shared;

namespace KeePassFerry
{
    public class DatabaseConfig
    {
        public int Version = 3;
        public string RootUUID;
        public MatchAccuracyMethod DefaultMatchAccuracy;
        public Dictionary<string, MatchAccuracyMethod> MatchedURLAccuracyOverrides;
        // Nicht mehr verwendet (Referenzen werden immer aufgelöst, #62); bleibt, damit gespeicherte Einstellungen weiter laden
        public PlaceholderHandling DefaultPlaceholderHandling;

        public DatabaseConfig()
        {
            DefaultMatchAccuracy = MatchAccuracyMethod.Domain;
            MatchedURLAccuracyOverrides = new Dictionary<string, MatchAccuracyMethod>();
        }
    }
}
