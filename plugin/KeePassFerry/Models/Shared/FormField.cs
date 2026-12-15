using KeePassFerry.Models.DataExchange;

namespace KeePassFerry.Models.Shared
{
    public class FormField
    {
        public string Name;
        public string DisplayName;
        public string Value;
        public FormFieldType Type;
        public string Id;
        public int Page;
        public PlaceholderHandling PlaceholderHandling;
        // Der Wert stammt aus einem in KeePass geschützten Feld: die Erweiterung zeigt ihn verdeckt (#50)
        public bool Protected;
        // Wert vorhanden, aber nicht mitgeschickt (FindLoginsWithoutSecrets, #56): die Erweiterung holt ihn erst beim Ausfüllen
        public bool ValueOmitted;
        // Gespeicherter Wert, wenn er beim Ausfüllen berechnet wird (Platzhalter wie {TIMEOTP}, #66); Value ist dann der
        // berechnete Wert. Zum Bearbeiten und Speichern nimmt die Erweiterung StoredValue, zum Ausfüllen und Kopieren Value
        public string StoredValue;
        // Der Wert liegt in einem eigenen Stringfeld des Eintrags (Reiter "Erweitert"): die Erweiterung zeigt das Feld dort
        // ("Im Eintrag") statt bei Benutzername und Passwort
        public bool InString;
        // Von der Erweiterung gewählt ("Wert aus"): ein vorhandenes Stringfeld des Eintrags, mit dem das Feld der Seite verknüpft wird
        public string StringName;

        public FormField() { }

        public FormField(string name,
            string displayName,
            string value,
            FormFieldType type,
            string id,
            int page,
            PlaceholderHandling placeholderHandling)
        {
            Name = name;
            DisplayName = displayName;
            Value = value;
            Type = type;
            Id = id;
            Page = page;
            PlaceholderHandling = placeholderHandling;
        }

        // Assumes funky Username type has already been determined so all textual stuff is type text by now
        public static FormFieldType FormFieldTypeFromHtmlTypeOrFieldType(string t, FieldType ft)
        {
            switch (t) {
                case "password":
                    return FormFieldType.FFTpassword;
                case "radio":
                    return FormFieldType.FFTradio;
                case "checkbox":
                    return FormFieldType.FFTcheckbox;
                case "select-one":
                    return FormFieldType.FFTselect;
                default:
                    return Utilities.FieldTypeToFormFieldType(ft);
            }
        }
    }
}