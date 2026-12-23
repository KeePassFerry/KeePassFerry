# Release or prerelease

English · [Deutsch](#deutsch)

| | Release | Prerelease |
|---|---|---|
| For whom | Everyone | Testers who want to try new versions a few days earlier |
| On the [releases page](https://github.com/KeePassFerry/KeePassFerry/releases) | Marked "Latest" | "(Prerelease)" in the title |
| Browser extension | KeePassFerry | KeePassFerry Prerelease (its popup says "Prerelease") |
| Browsers | Edge, Chrome, Firefox | Edge, Chrome |

Both are signed and reviewed by the browser stores. Only one of the two extensions is connected to KeePass at a time;
you choose which one in KeePass.

## Use the release

Follow the [installation in the README](README.md#installation): run the setup for KeePass, then install the extension
from your browser's store. You don't need to download anything from a prerelease.

## Use the prerelease

1. Install KeePassFerry as described under "Use the release", if you don't have it yet. Your existing plugin is fine.
2. Install the extension "KeePassFerry Prerelease" for
   [Microsoft Edge](https://microsoftedge.microsoft.com/addons/detail/angolndegdelnjcpligocioppklcocni) or
   [Google Chrome](https://chromewebstore.google.com/detail/lmkmlkpfplbclknbeicmhdfgklkhlbnf). The stores only show it
   through these links, not in their search.
3. In KeePass, open **Tools → KeePassFerry → Options … → Updates**, tick **Use the extension "KeePassFerry Prerelease"**
   and click OK. In older plugins the option is called "Also offer prereleases"; in 1.0.51 it is on the **General** tab.
4. KeePass and the browser show the same six-digit code. Click **Connect** in KeePass if both codes match.
5. If the popup reports that the plugin is older, click **Update now** there and follow the setup.

From then on the extension updates itself, and its popup tells you when it needs a newer plugin. The regular KeePassFerry
extension pauses meanwhile; you can leave it installed.

## Back to the release

1. In KeePass, open **Tools → KeePassFerry → Options … → Updates**, clear the tick and click OK.
2. The regular KeePassFerry extension connects again. If you removed it, install it from the store.
3. You can remove "KeePassFerry Prerelease" from the browser. The plugin stays as it is and also works with the release.

## Reporting

Please reply in the issue you are testing. If something does not work, turn on the diagnostic log (extension settings →
Advanced), reproduce it and attach the log (button "Open log folder"). It contains no passwords or other values.

---

<a id="deutsch"></a>
# Release oder Vorabversion

| | Release | Vorabversion (Prerelease) |
|---|---|---|
| Für wen | Alle | Tester, die neue Versionen ein paar Tage früher ausprobieren möchten |
| Auf der [Release-Seite](https://github.com/KeePassFerry/KeePassFerry/releases) | Mit „Latest“ markiert | „(Prerelease)“ im Titel |
| Browser-Erweiterung | KeePassFerry | KeePassFerry Prerelease (im Popup steht „Prerelease“) |
| Browser | Edge, Chrome, Firefox | Edge, Chrome |

Beide sind signiert und von den Browser-Stores geprüft. Mit KeePass verbunden ist immer nur eine der beiden
Erweiterungen; welche, legst du in KeePass fest.

## Release verwenden

Folge der [Installation in der README](README.md#installation-1): Setup für KeePass ausführen, dann die Erweiterung aus
dem Store deines Browsers installieren. Aus einer Vorabversion musst du nichts herunterladen.

## Vorabversion verwenden

1. Installiere KeePassFerry wie unter „Release verwenden“, falls du es noch nicht hast. Dein vorhandenes Plugin genügt.
2. Installiere die Erweiterung „KeePassFerry Prerelease“ für
   [Microsoft Edge](https://microsoftedge.microsoft.com/addons/detail/angolndegdelnjcpligocioppklcocni) oder
   [Google Chrome](https://chromewebstore.google.com/detail/lmkmlkpfplbclknbeicmhdfgklkhlbnf). Die Stores zeigen sie nur
   über diese Links, nicht in der Suche.
3. Öffne in KeePass **Extras → KeePassFerry → Optionen … → Updates**, kreuze **Erweiterung „KeePassFerry Prerelease“
   verwenden** an und klicke auf OK. In älteren Plugins heißt die Option „Auch Vorabversionen anbieten“, in 1.0.51 steht
   sie im Reiter **Allgemein**.
4. KeePass und der Browser zeigen denselben sechsstelligen Code. Klicke in KeePass auf **Verbinden**, wenn beide Codes
   übereinstimmen.
5. Meldet das Popup, dass das Plugin älter ist, klicke dort auf **Jetzt aktualisieren** und folge dem Setup.

Ab dann aktualisiert sich die Erweiterung selbst, und ihr Popup meldet, wenn sie ein neueres Plugin braucht. Die normale
KeePassFerry-Erweiterung pausiert solange; du kannst sie installiert lassen.

## Zurück zum Release

1. Öffne in KeePass **Extras → KeePassFerry → Optionen … → Updates**, entferne das Häkchen und klicke auf OK.
2. Die normale KeePassFerry-Erweiterung verbindet sich wieder. Hast du sie entfernt, installiere sie aus dem Store.
3. „KeePassFerry Prerelease“ kannst du aus dem Browser entfernen. Das Plugin bleibt, wie es ist, und funktioniert auch
   mit dem Release.

## Rückmeldung

Bitte im Issue antworten, um das es geht. Klappt etwas nicht: Diagnoseprotokoll einschalten (Einstellungen der
Erweiterung → Erweitert), den Fehler nachstellen und das Protokoll anhängen (Knopf „Protokollordner öffnen“). Es enthält
keine Passwörter oder anderen Werte.
