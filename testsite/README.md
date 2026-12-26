# Spielwiese für KeePassFerry

Eine kleine Test-Website, die nur auf diesem Rechner läuft: Anmelden, Registrieren, Passwort ändern, mehrstufige
Anmeldung und Zwei-Faktor (TOTP) einrichten und abfragen – ohne echte Konten und ohne Internet. Konten, Passwörter und
Zwei-Faktor-Schlüssel liegen nur im Browser (localStorage); die Übersicht zeigt sie samt aktuellem Code an.

## Starten

```
node testsite/server.mjs
```

Dann im Browser **http://127.0.0.1:8080/** öffnen. Wichtig: `127.0.0.1`, nicht `localhost` – für `localhost`
ermittelt die Erweiterung keine Domain und ignoriert zum Beispiel Zwei-Faktor-Schlüssel.

Ohne Node.js geht es auch mit Python: `py -m http.server 8080 --bind 127.0.0.1 --directory testsite/public`

In KeePass einen Testeintrag mit der Adresse `http://127.0.0.1:8080/` anlegen oder ihn über den Speichern-Hinweis
entstehen lassen. Beispielkonto beim ersten Besuch: `demo@spielwiese.test` / `Start-Passwort1`.

## Was sich damit prüfen lässt

| Szenario | So geht's | Erwartet |
| --- | --- | --- |
| Neue Zugangsdaten | Registrieren oder mit einem Konto anmelden, das noch nicht in KeePass steht | „Zugangsdaten in KeePass speichern?“ |
| Passwort woanders geändert | In der Übersicht „Passwort woanders ändern“, dann mit dem neuen Passwort anmelden | „Neues Passwort erkannt“; „Aktualisieren …“ öffnet den vorhandenen Eintrag mit neuem Passwort |
| Vertippt | Mit falschem Passwort anmelden (das Formular erscheint wieder) | kein Aktualisieren-Hinweis |
| Passwort im Kundenkonto ändern | Kundenkonto → Passwort ändern | Aktualisieren-Hinweis für den vorhandenen Eintrag |
| Anmeldung ohne Neuladen | „Anmelden ohne Neuladen“ | Hinweise erscheinen, sobald das Formular verschwunden ist |
| Formular ohne Passwortfeld (#47) | „Kundennummer“; im Eintrag der Spielwiese ein Feld mit ID `kdnr` oder Name `kundennummer` | Kundennummer wird nur mit diesem Feld eingetragen |
| Kein Anmeldeformular (#51) | „Zählerstände“ öffnen, Eintrag der Spielwiese vorhanden | kein Feld wird von selbst ausgefüllt, auch nicht das erste Zählerfeld |
| Feldreferenz (#62) | Eintrag „Original“ mit anderer URL, per Strg+K mit „Benutzernamen und Passwörter durch Referenzen ersetzen“ duplizieren, Kopie auf `http://127.0.0.1:8080/` | Anmeldung wird mit den Werten des Originals ausgefüllt, nicht mit `{REF:…}`; „Aktualisieren“ ändert das Passwort im Original, die Kopie behält die Referenz |
| Weitere Adressen | Eintrag mit anderer URL (z. B. `https://example.com`) anlegen, Spielwiese öffnen, im Popup danach suchen, „Bearbeiten“ | „Seite hinzufügen“ trägt `http://127.0.0.1:8080/` als weitere Adresse ein und zeigt den Phishing-Hinweis; nach „Speichern“ steht sie im Eintrag als `KP2A_URL_n`, die Spielwiese füllt aus. Weitere Adresse entfernen und speichern löscht das Feld |
| Anmelden mit „Weiter“ (#63) | `login-weiter.html` öffnen | Feldsymbol im E-Mail-Feld, E-Mail wird ausgefüllt; nach „Weiter“ wird das Passwort ausgefüllt |
| Passkey | `http://spielwiese.localhost:8080/passkey.html` öffnen (nicht unter 127.0.0.1: Passkeys erlauben keine IP-Adresse; `localhost` geht auch), Passkey anlegen, dann „Mit Passkey anmelden“ | KeePassFerry legt den Passkey in KeePass an bzw. bietet ihn an; die Seite meldet „Angemeldet als … – Signatur, Herausforderung und Herkunft geprüft“ |
| Fremde Seite im iframe | `http://localhost:8080/einbettung-popup.html`, im Popup einen Eintrag aufklappen und Werte eintragen | Nur fremde Felder: Popup fragt nach, danach geht der Wert nur in den Rahmen. Mit `?eigene=1`: nur die Felder der Seite werden gefüllt, ohne Nachfrage. Mit `?durchsichtig=1`: kein Knopf zum Eintragen |
| Abgeschottete Seite | `login.html?isoliert=1`, geht mit jeder Seite | Liste am Feld und Passwortgenerator erscheinen wie sonst (Cross-Origin-Embedder-Policy) |
| Bereich in einer Sandbox | `sandbox.html`, als ganze Seite `eingebettet-felder.html?sandbox=1` | nichts wird von selbst ausgefüllt; beim Eintragen aus dem Popup kommt eine Nachfrage, die Liste am Feld zeigt „Abgeschirmter Bereich“ |
| Zwei Schritte | „Anmelden in zwei Schritten“ (Passwortseite ohne Benutzerfeld) | wie bei der klassischen Anmeldung |
| Online-Banking mit Sternchen | „Online-Banking“ mit `4711000123` / `Bank-Start1`, Eintrag in KeePass vorhanden | kein „Neues Passwort erkannt“ (die Seite ersetzt das Passwort nach dem Absenden durch Sternchen, bevor die Erweiterung es liest) |
| Zwei-Faktor einrichten | Kundenkonto → Zwei-Faktor als Link, QR-Bild oder QR-SVG | „Zwei-Faktor-Schlüssel gefunden“; nach dem Speichern trägt die Erweiterung den Bestätigungscode ein |
| Schlüssel nur als Text | Kundenkonto → Zwei-Faktor als Text | kein Hinweis; Schlüssel lässt sich von Hand im Eintrag einfügen |
| Schlüssel schon gespeichert | Einrichtungsseite nach dem Speichern neu laden | kein Hinweis mehr, Code wird eingetragen |
| Code bei der Anmeldung | Konto mit aktivem Zwei-Faktor abmelden und wieder anmelden | Code wird auf der Code-Seite eingetragen |
| Einmalcode von KeeOtp oder KeeTrayTOTP (#84) | Eintrag mit `otp` = `key=<Schlüssel>` bzw. `TOTP Seed` = Schlüssel und `TOTP Settings` = `30;6` (fester Testschlüssel aus `qr-matrix.js`), Konto `keeotp@spielwiese.test` bzw. `keetray@spielwiese.test` / `Start-Passwort1` | Code wird eingetragen; „Bearbeiten“ zeigt ein Symbol zum Umwandeln in otp und TimeOtp |

Die Spielwiese prüft Einmalcodes wirklich (RFC 6238, 30 Sekunden, ± einen Zeitschritt). Link und Text erzeugen je
Einrichtung einen zufälligen Schlüssel; die beiden QR-Varianten nutzen einen festen Testschlüssel mit fertigem
QR-Code (`public/qr-matrix.js`).

„Alles zurücksetzen“ auf der Übersicht löscht alle Testkonten.
