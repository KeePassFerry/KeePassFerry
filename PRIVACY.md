# Privacy policy / Datenschutzerklärung

_Last updated / Stand: 2027-01-01_

## English

KeePassFerry is a browser extension that connects your browser to **KeePass Password Safe running on your own
computer**. It does not have servers and does not send any data to the KeePassFerry authors or to third parties.

**What the extension processes, locally only**
- The address and the form fields of the page you visit, to find matching entries in your KeePass database and
  to fill in logins, one-time codes and passkeys.
- Data you submit in login forms, to offer saving it to KeePass. It is kept in memory for the open tab only.
- Screenshots you paste on purpose, to store them as an attachment in a KeePass entry you choose.
- To recognise a two-factor setup, a visible part of the current page may be captured and decoded locally
  (QR code). The image is not stored or transmitted.

**Where the data goes**
- Only to the KeePassFerry plugin inside your local KeePass, through the browser's native messaging and a named
  pipe that only your Windows user account can open. The connection is end-to-end encrypted and paired with a
  verification code that you confirm in KeePass.
- Your passwords, one-time-code secrets and passkey private keys stay in your KeePass database.

**What is stored by the extension**
- Settings, a pairing key (as a non-exportable browser key) and the public key of your KeePass, in the
  browser's local extension storage.
- Optional, only if you enable it: a diagnostic log written by the plugin to your local application data folder. It contains
  events and field properties, never passwords, codes or field contents.

**No tracking.** KeePassFerry contains no analytics, advertising or telemetry. Its own network requests are limited
to the following, and none of them contains passwords or other content of your KeePass database:
- Website icons (favicons) of the page you are on, if you choose to save them with an entry.
- Two-factor setup: a QR code image shown on the current page may be loaded again by the extension to read it; images
  from other addresses than the page are loaded without cookies.
- "Change password": when you expand an entry, the extension may ask that entry's website whether it supports the
  standard address `/.well-known/change-password` (without cookies), to show a button that opens the right page.
  For many websites the address comes from a built-in list instead (Apple's Password Manager Resources) and no
  request is made.
- Passkeys: when a website uses a passkey of another domain, the extension asks that domain at the standard address
  `/.well-known/webauthn` whether the website is allowed to do so (without cookies and without naming the website).

**KeePass plugin: checking passwords for data breaches (optional, off by default).** Only if you turn on "Check
passwords for data breaches", the plugin in KeePass checks your passwords at "Have I Been Pwned"
(`api.pwnedpasswords.com`, k-anonymity model): for each password it computes a SHA-1 checksum locally and sends only
the **first 5 characters** of it; the service answers with all known checksums that start with them, and the
comparison happens on your computer. The password itself, the full checksum, usernames and addresses are never sent.
The result (found or not) is stored in the entry in your KeePass database.

**KeePass plugin: Windows Hello (optional, off by default).** Only if you turn on Windows Hello for a database, the plugin
stores the master key of this database in the Windows Credential Manager of your Windows account on this device. It is
encrypted, and it can only be decrypted after you confirm with Windows Hello (face, fingerprint or PIN). The key is never
sent anywhere. You can delete the stored keys at any time in the KeePassFerry options ("Delete keys..."). For the master
password reminder, the plugin also notes in the KeePass settings on this device when you last entered the password.

**KeePass plugin: updates.** The plugin does not search for new versions on its own. It contacts GitHub only when you
start an update yourself (*Update now* in the extension or *Check now* in the KeePassFerry options) and then downloads
the release files. These requests contain no personal data beyond what any web request contains (IP address, program
name). Plugins before 1.0.53 read `version.txt` from GitHub at startup and once a day.

Questions: please open an issue at <https://github.com/KeePassFerry/KeePassFerry/issues>.

## Deutsch

KeePassFerry ist eine Browser-Erweiterung, die deinen Browser mit **KeePass Password Safe auf deinem eigenen
Computer** verbindet. Es gibt keine Server; es werden keine Daten an die Entwickler oder an Dritte übertragen.

- **Verarbeitet (nur lokal):** Adresse und Formularfelder der besuchten Seite (zum Finden und Ausfüllen),
  abgeschickte Anmeldedaten (nur im Speicher des Tabs, zum Angebot „In KeePass speichern“), absichtlich
  eingefügte Screenshots (als Anhang eines gewählten Eintrags), bei der Einrichtung von Zwei-Faktor-Codes ggf.
  ein Bildausschnitt der Seite zum lokalen Lesen eines QR-Codes (wird weder gespeichert noch übertragen).
- **Weitergabe:** ausschließlich an das KeePassFerry-Plugin in deinem lokalen KeePass, über Native Messaging und
  eine nur für dein Windows-Konto zugängliche Named Pipe, Ende-zu-Ende-verschlüsselt und per Prüfcode gekoppelt.
  Passwörter, OTP-Schlüssel und private Passkey-Schlüssel bleiben in deiner KeePass-Datenbank.
- **Gespeichert in der Erweiterung:** Einstellungen, ein nicht exportierbarer Kopplungsschlüssel und der
  öffentliche Schlüssel deines KeePass. Optional (nur wenn eingeschaltet) ein Diagnoseprotokoll im
  lokalen Anwendungsdaten-Ordner, ohne Passwörter, Codes oder Feldinhalte.
- **Kein Tracking**, keine Werbung, keine Telemetrie. Eigene Netzwerkzugriffe nur für Folgendes, nie mit
  Passwörtern oder anderen Inhalten deiner KeePass-Datenbank: das Website-Symbol (Favicon), wenn du es mit einem
  Eintrag speicherst; bei der Zwei-Faktor-Einrichtung ggf. erneutes Laden des QR-Bilds der aktuellen Seite (Bilder von
  anderen Adressen ohne Cookies); beim Aufklappen eines Eintrags ggf. eine Anfrage an dessen Website, ob sie die
  Standardadresse `/.well-known/change-password` unterstützt (ohne Cookies), für den Knopf „Passwort ändern“. Für viele
  Websites stammt die Adresse stattdessen aus einer mitgelieferten Liste (Apples „Password Manager Resources“), dann
  gibt es keine Anfrage. Nutzt eine Website einen Passkey einer anderen Domain, fragt die Erweiterung bei dieser Domain
  unter der Standardadresse `/.well-known/webauthn` ab, ob die Website das darf (ohne Cookies und ohne Angabe der
  aufrufenden Website).
- **KeePass-Plugin, Prüfung auf Datenlecks (optional, standardmäßig aus):** Nur wenn du „Passwörter auf Datenlecks
  prüfen“ einschaltest, prüft das Plugin in KeePass deine Passwörter bei „Have I Been Pwned“
  (`api.pwnedpasswords.com`, k-Anonymität): Für jedes Passwort wird lokal eine SHA-1-Prüfsumme berechnet und nur deren
  **erste 5 Zeichen** gesendet; der Dienst antwortet mit allen bekannten Prüfsummen, die so beginnen, verglichen wird
  auf deinem Computer. Das Passwort selbst, die vollständige Prüfsumme, Benutzernamen und Adressen werden nie gesendet.
  Das Ergebnis (gefunden oder nicht) steht im Eintrag in deiner KeePass-Datenbank.
- **KeePass-Plugin, Windows Hello (optional, standardmäßig aus):** Nur wenn du Windows Hello für eine Datenbank
  einschaltest, speichert das Plugin den Hauptschlüssel dieser Datenbank in der Anmeldeinformationsverwaltung deines
  Windows-Kontos auf diesem Gerät. Er ist verschlüsselt und lässt sich nur nach deiner Bestätigung mit Windows Hello
  (Gesicht, Fingerabdruck oder PIN) entschlüsseln. Der Schlüssel wird nirgendwohin gesendet. Du kannst die gespeicherten
  Schlüssel jederzeit in den KeePassFerry-Optionen löschen („Schlüssel löschen...“). Für die Erinnerung ans
  Hauptpasswort merkt sich das Plugin außerdem in den KeePass-Einstellungen auf diesem Gerät, wann du es zuletzt
  eingegeben hast.
- **KeePass-Plugin, Updates:** Das Plugin sucht nicht von selbst nach neuen Versionen. Es ruft GitHub nur auf, wenn du ein
  Update selbst startest („Jetzt aktualisieren“ in der Erweiterung oder „Jetzt suchen“ in den KeePassFerry-Optionen), und
  lädt dann die Dateien des Releases. Dabei werden keine persönlichen Daten übertragen, außer dem, was jede Webanfrage
  enthält (IP-Adresse, Programmkennung). Plugins vor 1.0.53 lesen beim Start und einmal täglich `version.txt` von GitHub.

Fragen bitte als Issue: <https://github.com/KeePassFerry/KeePassFerry/issues>.
