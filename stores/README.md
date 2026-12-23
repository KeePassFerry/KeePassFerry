# Upload in die Stores

`upload.ps1` lädt eine veröffentlichte Version zu Edge, Chrome und Firefox und reicht sie zur Prüfung ein. Die Schlüssel
gibst du einmal mit `keys.ps1` ein. Sie liegen verschlüsselt (Windows-Anmeldung, DPAPI) in
`%USERPROFILE%\.keepassferry\store-keys.json` und gehören nie ins Repo: Wer sie hat, kann Versionen einreichen.

```powershell
.\stores\keys.ps1 firefox              # Schlüssel eingeben und prüfen (ebenso edge, chrome)
.\stores\upload.ps1 1.0.53 -DryRun     # Pakete und Schlüssel prüfen, nichts hochladen
.\stores\upload.ps1 1.0.53 -Prerelease # Eintrag „KeePassFerry Prerelease“ (Edge, Chrome)
.\stores\upload.ps1 1.0.53             # normale Einträge (Edge, Chrome, Firefox)
```

Bilder und Beschreibungen bei Edge und Chrome lassen sich nur auf deren Seiten ändern. Ist die vorige Version bei Edge
noch in Prüfung, lehnt Edge eine neue ab: im Partner Center beim Eintrag „Cancel submission“ klicken. Bei Chrome zieht
`upload.ps1 … -Replace` sie zurück.

## Update-Hinweis für Plugins bis 1.0.52

Ab 1.0.53 nennt die Erweiterung dem Plugin die Version, die sie braucht. Plugins bis 1.0.52 lesen `version.txt` bzw.
`version-prerelease.txt`: Beide müssen einmal auf mindestens 1.0.53 steigen und bleiben danach dauerhaft liegen, denn auch
Nachzügler brauchen sie. Danach entfallen `prepare-notice.ps1`, `live.mjs`, `pending.json` und die Action „Store-Freigabe“.
Das Release, das `version-prerelease.txt` nennt, darf nie gelöscht werden (alte Plugins laden genau dieses).

Nach dem Upload legt `prepare-notice.ps1` die signierten Versionsdateien in `pending.json` ab (committen und pushen). Die
GitHub-Action „Store-Freigabe“ prüft stündlich die öffentlichen Versionsnummern der Stores. Ist die Version überall
online, gibt sie den Hinweis einen Tag später frei. Über „Run workflow“ mit „sofort“ entfällt der Tag.

## Schlüssel anlegen

### Firefox
1. <https://addons.mozilla.org/developers/addon/api/key/> öffnen und Zugangsdaten erzeugen.
2. `.\stores\keys.ps1 firefox`: JWT-Aussteller (`user:…`) und JWT-Geheimnis eingeben.

### Edge
1. [Partner Center](https://partner.microsoft.com/dashboard/microsoftedge/overview) → **Publish API**. Wird „enable the new
   experience“ angeboten, **Enable** klicken. Dann **Create API credentials**.
2. Client ID und API key notieren (der Schlüssel hat ein Ablaufdatum, danach neu erzeugen und eingeben).
3. Product ID beider Erweiterungen: Erweiterung öffnen, Abschnitt **Extension identity** (steht auch in der Adresszeile).
4. `.\stores\keys.ps1 edge`

### Chrome
1. [Google Cloud Console](https://console.cloud.google.com/): neues Projekt anlegen, z. B. „KeePassFerry Stores“.
2. Nach „Chrome Web Store API“ suchen → **Aktivieren**.
3. **IAM & Verwaltung → Dienstkonten → Dienstkonto erstellen**, Name z. B. `store-upload`. Keine Rollen vergeben.
4. Dienstkonto öffnen → **Schlüssel → Schlüssel hinzufügen → Neuen Schlüssel erstellen → JSON**. Die Datei wird geladen.
5. [Entwickler-Dashboard](https://chrome.google.com/webstore/devconsole) → **Konto**: E-Mail-Adresse des Dienstkontos
   eintragen. Publisher-ID unter **Publisher → Einstellungen** kopieren.
6. `.\stores\keys.ps1 chrome`: Publisher-ID und Pfad der JSON-Datei eingeben; die Datei danach löschen lassen.
