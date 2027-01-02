# Changelog

English · [Deutsch](#deutsch)

## 1.0.65 – 2027-01-02

- KeePass: unlocking with Windows Hello is better protected. If you use it with KeePassFerry, please update the plugin.
- KeePassFerry is now available in Italian: extension, KeePass plugin, setup and installer. Thanks to @Ruskie-it for proofreading. (#92)
- KeePass: the update check now shows whether the plugin fits your browser extension, instead of "Unknown". KeePass still does not open this window because of KeePassFerry; you get updates with one click in the extension.
- KeePass: if KeePassFerry cannot start because a second KeePass is running or the plugin is in the KeePass folder twice, the message now says which of the two it is and what to do. (#93)
- Installer: new look, matching the windows of the plugin.

## 1.0.64 – 2027-01-01

- KeePass: if you only unlock a database with Windows Hello for a while, KeePassFerry asks whether you want to enter the master password again, so that you do not forget it. By default it asks after 14 days and at most once a day; "No" unlocks with Windows Hello as usual. You can choose 7, 14 or 30 days or "Never" on the "Databases" tab of the options. Thanks to @azukhatri for the suggestion. (#90)
- KeePass: the column "KeePassFerry OTP" shows the remaining seconds behind the code during the last 5 seconds.
- Texts: the options now say more clearly that the ticked databases are unlocked together whenever you unlock KeePass.

## 1.0.63 – 2027-01-01

- KeePass: KeePassFerry can now unlock databases with Windows Hello (face, fingerprint or PIN), without another plugin. Turn it on per database on the new "Databases" tab of the KeePassFerry options. The keys are stored encrypted on this device; only Windows Hello releases them. If you change the master key, the stored key is renewed automatically. Use only one plugin for Windows Hello per database, such as KeePassFerry or KeePassWinHello.
- KeePass: several databases can be unlocked together when KeePass starts and after locking. One confirmation is enough for all databases with Windows Hello; KeePass asks for the master key of the others one after the other. Cancelling moves on to the next database. All other databases stay available as a locked tab.
- Both features are off until you turn them on.

## 1.0.62 – 2026-12-30

- KeePass: entries have a new menu "KeePassFerry" for passkeys and one-time codes. It copies, moves and removes them, also between two open databases and without using the clipboard. It also shows the details of a passkey, copies the current code and shows the key as a QR code for a second device.
- KeePass: a new column "KeePassFerry OTP" shows the current one-time code in the entry list. It can be switched on under "View → Configure Columns...".
- One-time codes: if several entries of a website have a code, you now choose the entry at the code field.
- One-time codes: the icon at the code field now also appears on fields that are added later, and it follows locking and unlocking of KeePass. The countdown disappears once you change or delete the code.
- Password generator: a switch above the list selects between the profiles of KeePassFerry and your own profiles in KeePass. A button opens the password generator of KeePass to edit them. This needs the plugin of this version. Thanks to @azukhatri for the report. (#88)
- Saving: "Not now" now discards the offer completely, including the icon and the popup. Without a click, the offer stays in the popup for a while, as before. Thanks to @azukhatri for the suggestion. (#90)
- Setup: KeePass 2.61.1 or newer is required. The setup now checks this before changing anything, and the extension only offers an update that the installed KeePass can load.

## 1.0.61 – 2026-12-26

- Password generator: new profile "Words" with random words that are easy to type, for example on a TV or phone. The number of words, the separator, capital letters and a digit can be set. With German as the language the words are German, otherwise English. "Recommended" stays the default.
- Settings: a button at the top right to support KeePassFerry voluntarily via PayPal. It is only a link; there are no reminders, and no features depend on it.
- List at the field and password generator: they stayed empty on websites that isolate themselves from other content, such as Filen. Thanks to @azukhatri for reporting this. (#87)
- Images from websites (QR codes and website icons) are now loaded in one place, with the same rules everywhere.
- Plugin: a second exchange format taken over from KeePassRPC, which the extension never used, was removed.

## 1.0.60 – 2026-12-23

- Popup search: entries without a website address, such as Wi-Fi passwords or licenses, are now found by title and user name. This needs the plugin of this version. Thanks to @jrafaelg for the report. (#86)
- Tips: hidden tips are listed below the other tips and can be expanded to read them again.
- Tips: if KeePassFerry is not available in the browser's language yet, a tip offers to help with proofreading a translation.
- Popup: on special days, the logo is decorated and shows a short greeting. Which days these are depends on the date and time zone of the computer; nothing is sent.
- Popup: the logo now looks the same when KeePass is not running.

## 1.0.59 – 2026-12-23

- Pairing: the notice shown when a different KeePass answers is now easier to understand and says what to do.
- KeePassFerry is now available in Simplified Chinese: extension, KeePass plugin, setup and installer. The extension follows the browser language, the plugin the language of KeePass, setup and installer the Windows language. Thanks to @brokenpoems for the first translation and for proofreading. (#84)
- KeePass windows: heights, columns and buttons now adapt to the text, so nothing is cut off in any language.
- Embedded pages: filling in from the popup has been improved. If the matching field is only in an embedded page of another website or in an isolated area (sandbox), KeePassFerry now asks first.
- Login fields: the tooltip on the KeePassFerry icon disappears when the list opens and no longer sits half behind it.

## 1.0.58 – 2026-12-23

- Setup: with "Install for me only", the setup now checks right away whether it may write to the KeePass folder. If KeePass is installed under Program Files, it asks you to start again and choose "Install for all users" instead of failing later with an access error.
- Passkeys: signing in now also works on websites that strictly check the reply, such as Pocket ID. KeePassFerry no longer sends the registration detail `credProps` when signing in, and when creating a passkey only if the website asks for it. Existing passkeys keep working. (#82)
- Sign-in forms whose account field is marked as "new password" (`autocomplete="new-password"`): the user name now goes into the account field and the password into the password field, both when filling in and when saving. (#85)
- Passkeys: if KeePass already contains a passkey for the account, a window now shows it and offers "Use another device", for example to create a second passkey on a phone. Until now, KeePassFerry rejected the request without asking. (#83)
- KeePass menu: the options now open directly via "Tools → KeePassFerry Options...", without a submenu. (#81)
- One-time codes: KeePassFerry now also reads two-factor keys created with the KeePass plugins KeeOtp, KeeOtp2 and KeeTrayTOTP, including Steam. The entry stays unchanged, so these plugins keep working. In the edit window, an icon next to the key converts it to the KeePass format. Thanks to @brokenpoems for the idea. (#84)

## 1.0.57 – 2026-12-21

- Download: the new installer `KeePassFerry-Installer.exe` stays the same across versions; it downloads the setup of the latest release, checks its signature and starts it. Because the file does not change, Windows SmartScreen warns less often over time. The extension's welcome page offers it; `KeePassFerry-Setup.exe` remains available as before.
- Passkeys: new passkeys are created with KeePassFerry's own AAGUID, which is registered with the FIDO Alliance, so websites can attribute them to KeePassFerry. Until now, some websites such as Google showed them as "iCloud Keychain". (#69)
- Login fields that are not inside a form are now also recognized when the page has a search field outside a form as well (e.g. dns-shop.ru). (#76)
- Toolbar icon: when KeePass starts again locked, the icon now shows the lock right away instead of the normal icon.
- Plugin update notice: if Smart App Control is turned on in Windows, the notice mentions that Windows may block the update.
- KeePass options: the checkbox "Allow the test version of the extension" was removed.

## 1.0.56 – 2026-12-20

- Website addresses are read consistently when matching entries: finding, filling in and one-time codes always use the actual server of an address. A user name or password in front of the server is left out.
- Entries whose saved address contains sign-in data (e.g. `http://name:password@192.168.1.1/`) are now also found when the page is opened without it, also with the matching method "Exact".
- New entries no longer take over a user name or password from the page address.

## 1.0.55 – 2026-12-19

- Security: values that come from the browser are no longer saved if they contain a KeePass placeholder such as `{REF:…}`. This applies to saving and updating logins, the edit window, added fields, two-factor keys, passkeys and new groups. Placeholders that are already in an entry stay and keep working, also when the entry is updated from the browser. In the edit window, the field shows a notice and "Next" or "Save" stays disabled until the placeholder is removed. Placeholders can still be entered in KeePass directly.
- Security: the search for matching entries, field hints, one-time codes and the offer to save a login only use the page address the browser reports for the frame.
- Security: if an entry is only saved for https and the page is opened via http, its one-time code is no longer filled in automatically, as already applies to the password. The icon appears in the field, and a click on it fills in the code.
- Passkeys: when creating one, an entry that already has a passkey is no longer preselected. Replacing the existing passkey now takes a click on "Replace"; Enter and double-click no longer do it.
- Passkeys: in pages embedded from another website, KeePassFerry only answers if the outer page allows passkeys there, as the browser requires. Otherwise the request goes to the browser.
- Browser sign-in dialogs: with the option to sign in without asking, KeePassFerry does so on http pages only if the entry contains an address of exactly this server that is not saved for https. Otherwise the selection appears.
- Read-only databases (e.g. shared view-only): changes from the browser are now rejected before anything in the entry changes, with a notice. Entries of such databases are no longer offered for new passkeys, two-factor keys and texts from the context menu. If only read-only databases are open, the browser or Windows handles the creation of a passkey. Filling in and signing in with existing passkeys still work.
- Entries in the KeePass recycle bin can no longer be reached from the browser, not even if they were used there shortly before.
- Chrome and Edge: websites can no longer detect KeePassFerry by the fixed address of the list at the field; the address now changes with every browser start, as in Bitwarden. Firefox already uses a random address.
- Address patterns (regular expressions, KeePassFerry tab of an entry): a pattern that takes too long for an address is stopped after a quarter of a second, so that it no longer blocks the search. For matching it then counts as not matching, for blocking the entry is not offered.
- Security: the background only accepts the popup and the list at the field from the extension's own pages.
- Entries hidden from the browser (access per group and per entry) are now also left out for passkeys, for entries looked up by their ID and in the list of leaked passwords.
- Blocked addresses (KeePassFerry tab of an entry) apply to the address and everything below it on the same server; http and https count the same. Before, the addresses were only compared as text.
- Browser sign-in dialogs via a proxy: with the option to sign in without asking, KeePassFerry does so only with an entry for exactly that proxy.
- New setting under "Security": clear copied passwords from the clipboard after 30 seconds, 1, 2 or 5 minutes (default: never). It applies to passwords, protected fields and generated passwords, not to one-time codes. As in Bitwarden, the clipboard is only cleared if it still contains the copied value. This needs the permission to read the clipboard; if it has not been granted yet, the browser asks once. The tooltip of the copy button shows when the value is cleared. The Windows clipboard history (Win+V) cannot be cleared.
- Passkeys: the flag "user verified" is no longer set if the website states that it does not want a verification (`userVerification: "discouraged"`). Otherwise it stays set as before, since the unlocked database counts as verification, as in KeePassXC.
- Popup: switching the leak check of an entry on or off updates the notice, the counter at the bottom and the warning at the entry right away. Before, this needed the popup to be reopened.
- Removed the option "Save new entries in the last used group without asking" and the check box "Always save new entries here". New entries always show the group selection, with the last used group preselected; this also applies to passkeys.
- The plugin no longer offers the unused calls `RemoveEntry` and `RemoveGroup`.
- Privacy policy: mentions the request of passkey sign-ins to `/.well-known/webauthn`.

## 1.0.54 – 2026-12-19

- Security: if a website embeds the sign-in form of another website, KeePassFerry no longer fills it in automatically, including one-time codes. You choose the entry in the list yourself; a notice above it names both websites. Related domains such as iCloud and Apple are not affected.
- The list at the field can be used with the keyboard again (arrow keys, Enter). Chrome and Edge from version 158 on no longer let it take the focus.
- Setup: the last page offers to add the extension to your browsers only on a first installation. On an update it no longer does, as the extension is already there (the regular one or the prerelease).
- For sign-ins embedded in another page, the list now opens directly at the field and is only as high as needed, instead of in the middle of the page.
- After cancelling a passkey sign-in, the icons in the sign-in fields are refreshed. On PayPal the one in the user name field was missing until you switched tabs.
- Sign-in forms with another text field before the user name (e.g. a selection list on eltern.kitaplus.de): the user name now goes into the recognised user name field. Before, only the password was filled in.
- Sign-in to the learning platform ANTON (anton.app): its sign-in field is an editable text area instead of an input field. KeePassFerry now shows its icon there and fills in the entry you choose: the user name or, for entries without one, the password (sign-in code).
- Several Windows accounts on one computer: if KeePassFerry was updated in another account while KeePass was running here, KeePass keeps using the old version until it is restarted. The extension now detects this, shows a notice with the orange dot and offers "Restart KeePass". KeePass asks about unsaved changes first. This applies to updates installed after this version.
- After such an update, the browser connects again once KeePass has been restarted. Previously the extension reported "KeePass is not running" until the browser was restarted.

## 1.0.53 – 2026-12-18

- Plugin updates now come from the extension (#72): it knows which plugin version it needs, reports it in the popup and, on "Update now", has the plugin download exactly that version. The plugin verifies signature, checksum and version as before and never installs an older one. KeePass itself no longer reports plugin updates, and the plugin no longer searches for them in the background; "Check now" in the KeePass options remains. Older plugins update as before; if their own update finds nothing yet, the browser downloads the matching setup.
- New users: the welcome page downloads the plugin that matches the extension, also for "KeePassFerry Prerelease". If the plugin is missing in KeePass, the popup shows the button "Install plugin", which opens the welcome page. Firefox now also reports a missing plugin instead of "KeePass is not running".
- KeePass options, tab "Updates": the option for testers is now called "Use the extension "KeePassFerry Prerelease"" and only selects which extension connects. An existing setting is kept.
- Password generator: there are now two profiles, "Recommended" (20 characters with upper-case and lower-case letters, digits and common special characters, shorter if the password field accepts fewer) and "Custom" with length, kinds of characters, excluding look-alike characters and excluding given characters. Your settings stay in the browser. "Suitable for …" for websites with known password rules remains.
- Password generator: KeePassFerry no longer reads or changes the generator profiles of KeePass. Since KeePass 2.62, changing the profile for new entries from the browser (1.0.52) made KeePass report at the next start that the password generator profiles had been disabled. Your own KeePass profiles, for example with a pattern, are available in the generator of KeePass.
- The generator in the popup can also be used while KeePass is locked or not running.

## 1.0.52 – 2026-12-18

- Prerelease extension: it now uses the same icon as the normal one. On the orange icon, the orange dot for notices and the orange "something to save" state were hard to see. The tooltip of the icon and a "Prerelease" label in the popup tell the two apart; the paused one shows "OFF".
- Fewer update notices (#72): the plugin keeps its version when only the extension has changed, and KeePass then does not report an update. KeePass reports a new plugin only once the matching extension is available in the stores.
- Passkeys with both the normal and the prerelease extension installed: the Windows window no longer opens next to the KeePassFerry window. The paused extension now passes the request on to the other one; the browser only gets it if you choose "Use another device" or neither is connected to KeePass.
- Saving a two-factor key or adding a selection or field to an entry while the database is locked: the window now shows "KeePass is locked" with an "Unlock" button like the normal popup. After unlocking, the window opens again if it was closed and lists the matching entries. Previously it said "No matching entry found" and suggested a new entry. A two-factor key that turns out to be saved already is reported as such.
- Popup: notices, for example that the plugin needs an update, no longer replace the view below them. "Unlock", "Start KeePass", the pairing code and "Reconnect" stay visible. "Unlock" also stays when the popup reports unsaved changes. While KeePass is not running, the update notice says that you can update once KeePass is connected.
- Toolbar icon: a notice such as a plugin update is now shown as an orange dot at the top right until it is done. The icon only ever has one addition: while KeePass is locked or not running, you see just the lock or "OFF", and the dot returns once KeePass is unlocked. Previously the whole icon turned orange, back to normal on opening the popup and orange again on closing it. An entirely orange icon now always means that there is something to save in the tab.
- Password generator: rules that a website states on the password field itself (`passwordrules`) are used in addition to the known rules for websites; the matching profile "Suitable for …" is then preselected.
- Password generator: the KeePass profile "Automatically generated passwords for new entries" is in the list, with the same options as in KeePass: length, upper case, lower case, digits, minus, underline, space, special characters, brackets, Latin-1 and additional characters, and under "Advanced" each character at most once, exclude look-alike characters and exclude given characters. It is the same profile as in KeePass: changes apply there too, to the password of new entries. It is preselected unless you last chose another one; previously it was the first profile from KeePass, often "Hex Key - 40-Bit", which many websites reject. If the password is longer than the website's password field allows, a note says so.
- Setting up a two-factor key: the code of another account is no longer entered into the confirmation field when the QR code appears right after a password prompt. If the QR code is recognized only later, a code that was entered automatically is removed again.
- One-time codes: the code field in customer portals based on WHMCS (used by many hosting providers, for example United Hoster) is recognized. The field itself has no label there; only its form says that it is a two-factor prompt.
- Several accounts on one website: after saving a new account, password prompts and one-time codes in that tab use the new entry instead of the one filled in there before.
- Browser sign-in dialogs (HTTP sign-in, e.g. routers): with the option to sign in without asking when there is exactly one match, KeePassFerry now does so only for the page you opened (and your proxy). If embedded content from another server asks for a sign-in, the dialog appears with the entry and you decide.
- Passkeys: the plugin never passes the private key of a passkey to the browser as a field value, even if a form field, a placeholder or a reference in an entry points to it. Signing in with passkeys works as before.
- Changing a password: KeePassFerry no longer fills fields that the website marks as "new password" (`autocomplete="new-password"`) on its own, like Bitwarden. Previously the old password could end up there. Clicking the entry still fills them, and the new password is offered for updating as before.
- Plugin update ("Update now" in the extension, "Check now" in KeePass): the setup now opens visibly and guides you through the installation instead of running on its own. It asks before closing KeePass, and you can cancel at any point before installing. It behaves the same however you start it. This applies to updates started from version 1.0.52 on.
- KeePass options: new tab "Updates". The extension "KeePassFerry Prerelease" for testers is linked there for Edge and Chrome; turning on "Also offer prereleases" no longer opens store pages by itself.

## 1.0.51 – 2026-12-15

- "Add this field to the entry" with existing fields (#70): when a page field is added to an entry, the edit window offers the entry's existing string fields under "Value from", e.g. "Postleitzahl" for a ZIP code field. The page field is then linked to it instead of creating a second field. If the field is already assigned to a page field (for example under an old ID), the assignment moves to the new one. The field's form opens right away; a string field with the same name is already suggested under "Value from", and its value from KeePass stays until you change it. The entry changes only with "Apply"; X undoes adding the field. Like "Value from" in the KeePassFerry tab in KeePass.
- String fields in the edit window can be renamed: pencil → "Name in KeePass". Page fields that take their value from the field keep working under the new name. String fields assigned to a page field are marked "Linked"; the pencil can unlink them again (the value is kept). Deleting a string field also removes the page fields that took their value from it.
- Access per group and per entry (#71): edit a group or entry → KeePassFerry tab → "Allow access by KeePassFerry". Denying access to a group applies to all its subgroups and entries; their own settings are kept and take effect again once access to the group is allowed. This replaces sharing a single group with the browser; databases that shared one group are converted once so the browser sees the same entries as before (like KeePassXC: "Hide entries from browser extension").
- Less load in every tab: the part of KeePassFerry that runs in each page and frame is now about 150 KB instead of 770 KB. The list of domain endings (Public Suffix List) and the per-website lists (password rules, change-password addresses) stay in the extension's background, which tells each page its domain when it connects. The page script is also shipped minified. On a slower PC, pages finished loading noticeably later with KeePassFerry before (#70).
- Setup: starts in the Windows language if it is German, otherwise in English (#74). Since 1.0.48 it started in German on other languages, because without the entry under "Installed apps" it no longer remembers the language of the previous installation.
- Prereleases for testers (#72): KeePass options → "Also offer prereleases". KeePass then also offers new versions a few days before the release, and KeePassFerry opens the store page of the extension "KeePassFerry Prerelease" (Edge, Chrome). The regular extension pauses meanwhile; clearing the tick switches back. Regular users get only releases, which come less often from now on (like KeePassXC: "Include beta releases when checking for updates").
- Diagnostic log: one line "seiten-last" per page and frame with how often and how long KeePassFerry searched for fields, checked for two-factor setups and handled page changes.

## 1.0.50 – 2026-12-13

- Less load in the browser: the two-factor QR detection no longer copies pictures in the page and no longer reads the whole page source on every change. Square pictures go to the background once each, by address; it decodes only those that are black and white like a QR code, so photos, thumbnails and product pictures are skipped. Screenshots of the tab and the search in the whole page source happen only on pages with a code field, as two-factor setup pages almost always ask for a confirmation code. The check runs at most every two seconds. All of this works without reading the page text, so in any language. An `otpauth` link is still recognised on any page.
- New context menu item "Save QR code as two-factor key": right-click the QR code (or anywhere on the page) to read it on demand, also on pages the automatic detection does not recognise. KeePassFerry reads the clicked picture, otherwise the visible tab, and then offers the key as usual. If no QR code is found or the key is already saved, a notification says so.
- New tip under "News and tips": the KeePass plugin KeeLiveSync syncs a shared database (for example on OneDrive) live. Shown only when KeeLiveSync is not installed.

## 1.0.49 – 2026-12-12

- Saving: a password made visible with the eye icon still counts as a password, not as the user name; a text field with `autocomplete="new-password"` or `"current-password"` too. Previously, on a sign-up page such as Telekom's second step, the password ended up in both fields and the e-mail address from the first step was lost.
- Saving: of several different passwords (e.g. password and security answer, or old and new password) only one is taken, as in KeePassXC: the one KeePassFerry did not fill in itself, otherwise the first. A field whose value is the password is never taken as the user name.
- Saving: an unlabelled button with "password" in its ID or class (eye icon) no longer counts as the submit button, so clicking it no longer offers to save.
- Edit window: all addresses of an entry can be edited – the main address and any additional ones (stored as `KP2A_URL_n`, as read by KeePassXC and Keepass2Android), each removable. "Add page" adds a field prefilled with the current tab (scheme, host and port only; empty if the page is already in the entry) and shows the phishing hint if it belongs to another website – delete it if it was not wanted. Without a main address, the page becomes the main address.
- Popup: the line "Address doesn't match the entry" with "Add address and fill in" under search results is gone; adding the page now works in the edit window, also on pages without a login form. The plugin no longer offers `AddEntryUrl`.
- Setup: works while KeePass is open in another Windows account (for example a second user on the same PC). The setup closes only the KeePass of the selected folder in your own account, with a targeted exit message instead of `-exit-all`, so a portable KeePass from another folder stays open; previously the Restart Manager closed nothing at all as soon as a KeePass ran in another account, and the plugin files stayed locked. Files still in use there are renamed to `*.old` and replaced; that KeePass keeps working with the old version until its next start, and the next setup deletes the `*.old` files. The page "KeePass is open" now also offers to leave KeePass open (the new version then applies from its next start).
- Connection status: if the extension was loaded unpacked (e.g. the ZIP from GitHub) and is not allowed in KeePass, the popup, the welcome page and the settings now say so and name the fix. Previously they showed "KeePass is not running" or "KeePassFerry plugin not found". The popup and the welcome page now also report a missing plugin.
- Saving: a login submitted while KeePass is locked is compared with your entries after unlocking, and only then offered for saving or updating. Previously "Save login to KeePass?" also appeared for passwords that were already saved. After signing in with a passkey, the password in the same form is no longer offered.
- Several databases with KeeLiveSync (0.6.2 or later): passkeys, browser sign-in dialogs and the save notice wait until KeeLiveSync has opened all databases. If the login turns out to be in KeePass already when you click "Save", KeePassFerry says so instead of creating a second entry.
- Unlocking from the browser: KeePassFerry unlocks the active tab in KeePass if it is locked, otherwise the first locked one. Previously it always took the first.
- Popup: the list of databases at the bottom left shows which are unlocked and which are locked, instead of which tab is active in KeePass. A click on "locked" unlocks that database; "Lock workspace" locks all.
- An open database can be used in the browser even if a locked tab is in front in KeePass. Previously KeePass then asked for the key of the locked one.

## 1.0.48 – 2026-12-05

- Setup: no more entry under "Installed apps" and no uninstaller, as with KeeLiveSync; the entry of earlier versions is removed on update. To remove KeePassFerry, delete the folder `Plugins\KeePassFerry` while KeePass is closed. The folder page shows the exact target folder and suggests the folder of a running KeePass first; no license page.
- Setup: same look as the KeeLiveSync setup – start page with logo instead of "Ready to install", the folder page installs, texts addressed with "du" in German and about KeePass, standard window size; the finish page keeps the hint about the six-digit code.
- Passkey dialog: at most about 560 px high; the list of entries shows four to five and scrolls.
- KeePass options: the option "Save the database automatically when KeePassFerry changes it" is gone; KeePassFerry always saves (it was on by default, and sync plugins such as KeeLiveSync only pick up saved changes). The section is now called "New entries".
- Setup: a running KeePass is now also detected and closed on the first installation (previously only on updates, because the Restart Manager only checks files that are replaced); the page says "KeePass is open".
- Release: only one setup, `KeePassFerry-Setup.exe`; the second copy with the version in its name is gone. The signed `SHA256SUMS.txt` still names the version, so the update in earlier plugin versions keeps working.
- Plugin: automatic update check, can be turned off in the options (General → Updates), as with KeeLiveSync. KeePassFerry checks at startup and once a day; a new version appears once as a Windows notification and stays in the menu as "KeePassFerry → Update to version …". "Check now" moved from the bottom of the options into this section; the menu "KeePassFerry → Check for updates" is gone, the menu shows "Update to version …" only while a new version is available.
- Sign-in forms without a password field whose only field looks like a login (for example the email field of the
  Microsoft sign-in, which Microsoft sometimes serves without `autocomplete`) now get the field icon and the list, by
  the same rule as "Fill into page" for the user name in the popup. Such forms are filled only on click, not automatically, so an
  email field of a newsletter form is never filled by itself; a sign-in form on the same page takes precedence.

## 1.0.47 – 2026-12-04

- Breach check (Have I Been Pwned) no longer changes the database just by checking. Before, every check wrote a
  timestamp into each checked entry and saved the database, and with a shared database every Windows account did so
  on its own, so synchronising showed changes nobody had made. Now, like the plugin HIBP Offline Check, only the
  status is written to the entry (same field), and only when it changes; the modification date stays. Which entry
  versions were checked is kept in this Windows account's KeePass configuration, so changes merged from a phone or
  another PC are checked even if their date is older than the last check. Checks run only when there is a reason: a
  database is opened or saved (also after merging changes from elsewhere), an entry is saved in KeePass, or the check
  is turned on, with a full check every 30 days at those moments. No more background timer. The old timestamps
  (KeePassFerry.HibpChecked/HibpLeakedAt) are removed from entries and their history when a database is opened or
  saved, without a new modification date or history copy, also if a copy from a device with an older version brings
  them back.
- Breach check per entry: a switch on the breach row of the expanded entry in the popup and a checkbox on the entry's
  KeePassFerry tab exclude an entry (for example a test account), written as "Excluded" like HIBP Offline Check, whose
  exclusions KeePassFerry now also respects. Switching it back on removes the exclusion. Requires the plugin of this
  version.
- KeePass options: the database list of the breach check sits indented under its checkbox and is greyed out while the
  check is off; it applies to this Windows account.
- Edit an entry: delete a stored two-factor key (TOTP) or passkey under "In this entry", and edit the two-factor key
  with the pencil (shows its otpauth link; paste a new one or a QR code). Only possible if the database keeps entry
  history (KeePass: database settings, maintenance), so the previous state stays restorable. An entry has at most one
  two-factor key; while it has one, "Add" no longer offers the type. Requires the plugin of this version.
- Edit an entry: new "Website" field for the entry's address; further addresses stay unchanged.
- Edit an entry: the view no longer jumps back to the list after two minutes of editing; the two-minute limit only
  applies to reopening the popup.
- Add to an entry: recovery codes need only the content (name and protection are fixed). "Paste from clipboard" is
  offered only for image and two-factor key and is active only when the clipboard holds a matching image, QR code or
  key (checked when the clipboard changes). Two-factor key and image work alike: paste, choose a file or drop an
  image, then "Add". Text is pasted with Ctrl+V or the context menu. Existing notes are changed with the pencil;
  "Add" offers "Notes" only while the entry has none.
- Expanded entry in the popup: uses the full width, sections separated by short lines; breach warning as one row with
  a switch, expiry ("Password expired" / "expires soon") as one row as well, both together with the address row in
  one block between two lines; "Address doesn't match the entry" only on pages with a login form, as one row whose
  button asks before adding the address; the sub line shows user and group separately (the root group is left out).
- Popup: the same font and sizes everywhere (fields, labels, checkboxes, tooltips, notes, drop-down lists).

## 1.0.46 – 2026-12-03

- #64: Fields added to an entry (e.g. customer number, postcode) now also get the "Fill into page" button in the
  popup when the page shows the field they belong to, as user name, password and code already did. Protected values
  and placeholders are filled resolved.
- signin.ea.com (#63): the user name sometimes went into an invisible decoy field placed off-screen before the real
  email field, so choosing the entry in the list filled nothing visible. Fields outside the screen or fully transparent
  no longer count as visible when choosing where to fill (as in Bitwarden); they only receive a value if the entry
  stores them as its target. The diagnostic log now lists which fields were filled (without contents).
- The list at the field icon sometimes opened empty: since 1.0.45 every click on a page with a hidden password field
  started a new search, which briefly cleared the list. Pages are now searched again only when a field of a login form
  is actually shown or hidden (reported by the browser), also for login forms behind a "Sign in" menu.
- Placeholders are resolved again (#66), always and without a setting, with the same set as KeePassXC: entry fields,
  references, `{TIMEOTP}`, date/time and text transformations (`{T-CONV}`, `{T-REPLACE-RX}`), e.g. `{TIMEOTP}` in an
  extra field for a code field or single digits of the code for separate inputs. Not resolved: anything that opens a
  dialog (`{PICKCHARS}`), changes the entry (`{NEWPASSWORD}`, `{HMACOTP}`), starts a program (`{CMD}`) or would hand
  local paths or environment variables to web pages. Correction: 1.0.43 said KeePassXC resolves only field values and
  references; it resolves this set, and 1.0.43 had dropped it.
- Filling in and copying always use the calculated value (also the context menu, the list at the field icon and copying
  under "In this entry"); editing and saving always use the stored value with its placeholder. The extension does not
  offer "Update" for a password calculated from a placeholder (e.g. `secret{TIMEOTP}`), because the code changes by
  itself. In the popup such fields are marked "calculated"; the tooltip names the placeholder (not for passwords).
- Edit window of an existing entry: only user name and password at the top; all other fields only below under "In this
  entry", with their stored value. Fields taken from the page with "Add this field to the entry" appear there as new
  or changed until saved. Removing a stored field there also removes its assignment to the page field. Requires the
  plugin of this version.

## 1.0.45 – 2026-12-02

- Sign-in pages whose password field is already in the form but only shown after "Next" (e.g. signin.ea.com): the
  user name field is recognised in the first step and filled; the password is filled once the field is shown (#63).
  A hidden password field no longer receives a password automatically, as in Bitwarden.
- Security (from a review): the plugin now checks itself which extension and which browser started the native
  messaging host (from the host's command line and parent process), regardless of the host manifest under
  %LOCALAPPDATA%. Only KeePassFerry from the stores (and the test build if allowed) may connect. The pairing dialog
  shows the browser and warns if the host was not started by a known browser.
- New pairings require the commitment to the verification code (sent by every extension since 1.0.14); existing
  pairings are not affected.
- The panels inside web pages (password generator, list at the field icon) only connect with a one-time key that
  KeePassFerry's own page script requested for this tab, as in Bitwarden. A website that embeds the panel page itself
  gets no data. Requires the plugin of this version for the first two points.
- After unlocking, the extension sometimes kept showing "KeePass is locked": right after opening, the plugin could
  not read the database yet because KeePass was still changing entries. The plugin now retries, and the extension
  asks again shortly after the database was opened or when KeePass reports it is not locked.
- "Start KeePass" in the popup now also starts unlocking as soon as KeePass is connected.

## 1.0.44 – 2026-12-02

- Search in the popup: an entry that doesn't match the current page shows both addresses side by side and offers
  "Add address and fill in" (#61). It adds the page's address (scheme, host, port) to the entry as a further URL, with
  the previous state in the entry history, and fills in the login. The page only receives the password once the entry
  matches its address, as before. Requires the plugin of this version.
- Field references (#62): if the password comes from another entry, the update notice on the page and in the popup
  says that this original entry will be changed. In the popup, user name and password show "from …" with the title
  of the original. Requires the plugin of this version.
- Popup: an entry for this website that also matches the search term showed no details when expanded. Fixed.

## 1.0.43 – 2026-12-02

- Pages with a single matching entry are filled automatically again (#60). Since 1.0.42 the matches arrive without
  their passwords, and the check whether enough fields of the form match the entry no longer counted the password
  field, so the entry was only filled after clicking the field icon.
- Field references such as `{REF:P@I:…}` (for example from "Duplicate entry" with "Replace user names and passwords by
  references") are now always resolved: pages get the user name and password of the referenced entry instead of the
  reference text (#62). Like KeePassXC, the plugin resolves only field values and references, nothing that opens a
  dialog or changes an entry. The setting "Placeholder handling" (database settings, KeePassFerry tab) is removed.
- Saving a new password into an entry whose password is such a reference updates the referenced entry and keeps the
  reference. A user name that is a reference stays as it is.
- Values sent by a page or the extension must not contain a field reference: otherwise a page could get a user name
  such as `{REF:P@T:Bank}` saved and receive another entry's password the next time. Requires the plugin of this
  version.
- KeePassFerry options: banner as in the KeePass dialogs, sections with headings instead of frames, height fitted to the
  content, notes in the Windows hint colour. The KeePassFerry tab in the entry and group dialogs has the same
  background as the other KeePass tabs.

## 1.0.42 – 2026-11-27

- Test builds: every change on `main` that passes the tests is published as a pre-release "Test build (main)", with a
  guide in `TESTING.md`. KeePass options, "Addresses and browsers": "Allow the test version of the extension" lets an
  extension loaded unpacked in Edge or Chrome connect (it still has to pair). Needs the new plugin.

- New entry from the two-factor selection or from "Add … to entry": if the popup closes before saving (for example
  when switching to another window), clicking the toolbar icon in that tab returns to the same editor with everything
  entered so far, and "Save" creates the entry. Before, the popup showed "Edit entry" and "Save" did nothing (#54).
- If the popup closes while choosing an entry for a two-factor key or a selection, clicking the toolbar icon in that tab
  returns there. The chosen group and everything under "Add" (open, typed, staged, removed) are kept as well, also
  when editing an existing entry. "Cancel" or saving ends this. The popup button now reads "Save …", as on the page.
- The toolbar icon stays highlighted while something is still to be saved: on the current tab login data dismissed
  with "Not now", a detected two-factor key or a new entry that hasn't been saved yet; in every tab, like the search,
  an entry being edited that was neither saved nor cancelled. The icon is now updated when switching tabs.
- Two-factor keys work in KeePass itself (#55): setting up a key now writes it both as `otp` (read and written by
  KeePassXC, KeePassDX, Keepass2Android, KeePassium) and as KeePass's own `TimeOtp-*` fields, so Ctrl+T, Ctrl+Shift+T
  and `{TIMEOTP}` work. When a database is opened and before it is saved, the plugin keeps both in step: a missing
  format is added, and if the key was changed in one place (for example on the phone), the other is updated. Which one
  changed is known from a marker on the entry, otherwise from the entry history. Nothing is removed, and every change
  keeps the previous state in the history. Steam codes and codes with more than 8 digits stay in `otp` only, because
  KeePass can't compute them. Requires the plugin of this version.
- Passwords are no longer sent to pages in advance (#56). When a page opens, KeePass now returns the matching entries
  without passwords and protected values; the extension fetches them only when filling, copying or showing the chosen
  entry. Before, the passwords of all matching entries were in the page's memory as long as it was open, even if none
  of them was used. Only entries found for that page can be fetched this way. Requires the plugin of this version for
  the full effect; with an older plugin the extension removes the values right after receiving them.
- When KeePass is locked, all databases are closed or KeePass exits, the extension now discards the entries it fetched
  for open pages, including their passwords, in the background and in every tab. Before, they stayed in memory until
  the page was left. Pages search again after unlocking (#56).
- Plugin: with KeePass set to its built-in English, the plugin now uses English too, even on a German Windows.
  Before, it fell back to the Windows language (#57).
- Two-factor setup: if there is no entry for the site yet, "New entry for this page" creates one (title, user name,
  password, group) and saves the key into it in one step (#54). It is preselected when no entry matches.
- Clicking the KeePassFerry notice, a field icon or the entry list on a page no longer closes the page's own pop-up
  windows (e.g. a two-factor setup dialog) as a "click outside" (#53). Before, the one-time code from the field icon
  ended up in a dialog that had just closed.
- An entry moved to the recycle bin no longer appears in the popup as the entry last used on the site. Requires the
  plugin of this version for entries deleted in KeePass itself.

- Popup: login data you dismissed with "Not now" on the page is now shown at the top of the popup as "Login … not
  saved yet" (or "New password for … not saved yet") with "Save" / "Update" and "Discard". Before, the only hint was
  the highlighted toolbar icon and a short pulse of the "+" button. "Update" saves the new password directly, as on
  the page. The toolbar icon stays highlighted until the login data is saved, updated or discarded; opening the
  popup alone no longer resets it.

## 1.0.41 – 2026-11-20

- The save notice is no longer lost when a login page redirects to another website, as with a separate sign-in
  service (for example mvg.de → login.muenchen.de → mvg.de). Up to two minutes after submitting, the notice also
  appears on the website the tab returns to and names the website where the credentials were entered.
- Forms without a password and without a username field, such as a meter reading form with a contact e-mail, no
  longer get the user name filled into their first text field (#51).

## 1.0.40 – 2026-11-17

- A browser is paired with KeePass for the first time only while a database is unlocked (pointed out by CennoxX).
  If every database is locked, KeePass first offers to unlock it and then shows the verification code; already
  paired browsers connect as before. Needs the new plugin.
- After a declined pairing or a cancelled unlock the extension no longer asks again on its own every minute. The
  popup says what happened and offers "Connect again"; after a decline it shows how long KeePass still refuses a
  new pairing from this browser.
- Values of protected KeePass fields (for example a PIN stored as a protected string field) are masked in the popup
  like the password and can be shown with the eye button (#50). Needs the new plugin.
- The entry and group editors opened from the browser no longer stay on top of everything: the "Edit" dialog on the
  "Advanced" tab is no longer hidden behind them, which made KeePass unusable. Needs the new plugin.
- The setup and the README link to KeePassFerry on Firefox Add-ons (#34).
- More code fields are recognised by their name, for example `wpOATHToken` (Wikipedia), `app_otp` or `pin1` (#49, thanks
  to CennoxX). General names such as `code` or `pin` still count only when the page talks about two-factor login.

## 1.0.39 – 2026-11-15

- One-time codes in single-digit boxes are filled again when the page wraps every box in its own containers, as
  UI frameworks such as MUI do (#48, Autodesk). Boxes that follow each other on the page now count as one code input,
  however deeply they are nested.

## 1.0.38 – 2026-11-15

- KeePass, entry dialog, tab "KeePassFerry" → "Form fields" (#46): a form field now takes its value from the entry.
  "Value from" chooses the user name, the password, an existing string field or a new string field (created on the
  "Advanced" tab). Fields added with "Add this field to the entry …" no longer show an empty value. The kind of field
  follows the DOM type; type, page, DOM selector and the per-field placeholder option are no longer shown (stored
  values are kept, placeholders are set per database). Form fields whose string field was deleted are marked, and
  saving the entry asks whether to remove them. Every row has a tooltip. Needs the new plugin.
- Popup: a string field that is used by a form field is shown once, with its name, among the fields to fill.
- A field assigned to an entry is now also filled in forms without a password field (#47), in fields with the same id
  or name only. The include list under "Finding forms" is no longer needed and has been removed; the exclude list stays.
- Entries and groups keep the order stored in KeePass (#44): equally good matches for a page, the popup search (after
  relevance) and the group lists. The change in 1.0.37 did not take effect. Needs the new plugin.
- The German texts say "Stringfeld" as KeePass does (was "Zeichenfolge").

## 1.0.37 – 2026-11-14

- Security: the in-page passkey dialog only accepts real input from the user. Before, a script on the page could
  confirm the preselected passkey by sending a synthetic Enter key (reported privately, GHSA-3v3v-566f-2q4x).
  Clicks, double-click and Escape are checked the same way.
- Passkeys: a new entry for a passkey now asks for its group like a new login does, in a collapsible group tree with
  the last used group preselected (no question when "remember group" is on). Passkeys are only looked up and created
  within the group shared with the browser. Needs the new plugin.
- Entries that match a page equally well keep their order from KeePass instead of being sorted by title (#44). Needs
  the new plugin.
- Diagnostic log: passkey requests and their outcome.

## 1.0.36 – 2026-11-13

- Updating an entry no longer replaces its icon (#43). An icon you chose yourself, or the one set when the entry was
  created, stays. Only entries that still have the default key icon get the website's icon, and only from the
  entry's own website; before, an entry could get the icon of the page that happened to be open. This applies to the
  edit window, "Add this field to the entry …" and "Update" in the "New password detected" notice. Needs the new
  plugin. In Chrome and Edge, "Update" in the notice cannot use SVG-only website icons; the edit window can.
- Automatic filling no longer fails on forms with hidden fields (#45): fields that are not visible no longer count when
  deciding whether a form matches an entry well enough.

## 1.0.35 – 2026-11-13

- Additional addresses of an entry are now stored in string fields of the entry, as other KeePass apps do (#41):
  `KP2A_URL_1`, `KP2A_URL_2` … (Keepass2Android, KeePassXC). They are visible on the "Advanced" tab of the entry and
  to those apps. Also read: `KP2A_URL` and fields whose name starts with `URL` (KeePassNatMsg, e.g. `URL2`), so
  databases used with these apps work without entering the addresses again. Existing additional addresses keep
  working and move to the fields the next time the entry is saved through KeePassFerry. Blocked addresses and
  patterns (RegEx) stay in the KeePassFerry settings of the entry. Needs the new plugin.
- Automated tests for the KeePass plugin, the host and the encrypted channel, run on every push, pull request and
  release (#36): cryptography against published test vectors, handshake and pairing over a real pipe, rejection of
  tampered, replayed and malformed messages, passkey data and signatures, and the extension's channel client against
  the plugin. Details and what is not covered: `tests/README.md`. No change for users.
- "New password detected": "Update" now saves right away, without opening the edit window. Only the password of the
  entry changes; title, user name, addresses and other fields stay as they are, the old password remains in the
  entry's history. The main address of an entry is no longer replaced by the page on which the password was changed.
- The save and update notices also appear on hosts without a domain ending (e.g. `localhost`).
- List at a field: copying the user name, password or a field is now done in the background like the one-time code.
  Before, it sometimes did not arrive in the clipboard because the list closed first.

## 1.0.34 – 2026-11-12

- KeePass, entry dialog, tab "KeePassFerry" → "URLs": the choice Domain / Hostname / Exact for this entry is back (#39).
  An exception for the domain in the KeePassFerry options still takes precedence. Needs the new plugin.

## 1.0.33 – 2026-11-11

- Popup: the tooltip of the "Website" button shows the address of the entry on its own line: the full domain, the path
  (shortened if long), parameters only hinted at as "?…" (#33).
- "Show international domains readably": with the option on, the xn-- spelling is no longer shown next to the readable
  one, neither in tooltips nor in the lists; the path is shown readably too (#33).
- Settings: the version is shown next to the name (#38).

## 1.0.32 – 2026-11-10

- Firefox: own build with the fixed add-on ID keepassferry@keepassferry (Firefox 128 or later). Pairing failed before because
  Firefox rejects notifications with the option requireInteraction; the pairing code was never shown and the connection
  paused (issue #34). The KeePassFerry plugin already registers the host for this ID, no plugin update is needed.
- Build and test tooling updated, unused packaging and test packages removed (about 1,100 → 400 packages);
  `npm audit` reports no findings (#35, #37). The previous findings were all in build/test tools, not in the
  shipped extension.
- Pages no longer report errors after the extension was reloaded, disabled or updated; a closed connection is only
  logged as info.
- Edit window: entries without a password show empty username and password fields again.
- Option "Show international domains readably" (off by default, #33): shows e.g. `xn--e1afmkfd.xn--p1ai` as
  `пример.рф` in the field list and the popup; the real spelling is always in the tooltip, filling still uses the
  address saved in the entry.

## 1.0.31 – 2026-11-09

- The diagnostic log moved from the Documents folder, which is often synced to the cloud, to %LOCALAPPDATA%\KeePassFerry (issue #31).
  An existing log in the old place is left there; you can delete it.
- Settings: "Open log folder" opens that folder in Explorer.
- Updated the Public Suffix List and the list of related websites.

## 1.0.30 – 2026-11-08

- The toolbar icon and the field icons tell apart "locked" (lock), "no database loaded" (dash) and "KeePass not running"
  (OFF, no field icon).
- The toolbar icon always opens the popup. It offers "Unlock", "Open KeePass" or, if KeePass is not running, "Start KeePass".
- The extension no longer keeps its own record of the last-used database; the stored path is removed on update (issue #30).
  Whether a file is remembered is up to KeePass.
- Forms moved off the page (for example left: -9999px) are ignored when choosing the login form (Zalando).
- KeePass stays in front when opened with no database, and its close button keeps working after being brought back from the tray.

## 1.0.29 – 2026-11-08

- New defaults for new installations (saved settings stay as they are): KeePassFerry asks for the group of a new
  entry, shows no confirmation after saving and fills the browser's sign-in dialogs (automatic sign-in stays off).
- Settings name the browser in use (Edge, Chrome, Brave, Opera, Vivaldi) instead of always "Edge"; the pairing name
  in KeePass does too.
- Tips: "Paste from the clipboard with a button" appears while the permission is missing and opens the setting.
- KeePass options: the list of paired browsers updates as soon as a browser pairs or connects.

## 1.0.28 – 2026-11-08

- Browser sign-in windows (HTTP authentication, e.g. router, NAS) with the option "Fill the browser's sign-in dialogs":
  - A locked database is unlocked first (for the page itself, not for embedded content from other servers).
  - If KeePass has no entry yet, KeePassFerry asks for username and password. With "Save in KeePass" the save
    popup opens once the server has accepted the sign-in. The realm is stored with the entry.
  - The window looks like the passkey dialog and opens centred over the browser window. "Enter manually" is now
    "Cancel"; the browser then shows its own window.
  - Basic and Digest only; Windows sign-in (NTLM, Kerberos) and proxies stay with the browser.
  - A rejected automatic sign-in shows the window instead of trying again and again.
- If you cancel the unlock prompt in KeePass, the browser no longer waits up to 45 seconds (passkeys too).

## 1.0.27 – 2026-11-07

- Database settings, tab "KeePass placeholders": the text now explains what the option does (issue #26).

## 1.0.26 – 2026-11-07

- Entry icons are sharper (issue #23). KeePassFerry received every custom icon from KeePass at 16 x 16 and enlarged it. The plugin now
  provides icons in their stored size, up to 32 x 32, and the extension shows them at 16 px, like KeePass and browser tabs do.

## 1.0.25 – 2026-11-07

- Fields added with "Add this field to the entry" are now stored under Advanced → String fields of the KeePass entry, so they
  stay usable without KeePassFerry (issue #25). Password fields are protected; you can change that in KeePass at any time.
  Older added fields move there the next time the entry is saved from the browser. A field that only shows asterisks or dots
  is not taken over, because its real value is not in the field.
- Popup: a click on a search result now expands it and no longer leaves the current page. An expanded entry has "Website"
  (new tab), "Change password" and "Edit" in a row of their own, so the title and icons have more room (issue #24).
  Ctrl+click and the middle mouse button still open a new tab.
- Popup: the line below the title is the same when collapsed and expanded: username, group and, with several databases open,
  the database. An empty username is no longer shown.
- Dark theme: dark entry icons with a transparent background get a light tile and stay visible (issue #23).
- Data breaches: entries of a database with the check turned off no longer show a warning.
- Data breach list: a click shows the entry right there, with an arrow back to the list. "Change password" only appears where a
  change-password page is known, in the entry's action row.
- Settings: the headings of the two form lists are no longer cut off by their frame.

## 1.0.24 – 2026-11-07

- Data breaches: results from databases with the check turned off no longer appear in the list.
- Data breaches: for entries without a website address, such as a KeeAutoExec AutoOpen entry, the list no longer shows a
  file path or a "Change password" button. The warning itself stays.
- Entry view: "Change password" only appears for entries with a website address; before, a file path led to an error page.

## 1.0.23 – 2026-11-07

- KeePassFerry options and the pairing window now grow with the Windows display scaling of the main screen. Above 100 %
  texts and buttons were cut off (issue #21).
- Options: the same distance below the last group on both tabs.
- Name of a pairing: you can enter it in the pairing window and change it later under Tools → KeePassFerry options →
  "Addresses and browsers" → "Rename" (issue #22).

## 1.0.22 – 2026-11-07

- The URL match accuracy (default for new entries and exceptions per domain) moved from the database settings to Tools →
  KeePassFerry options, tab "Addresses and browsers" (issue #20). It applies to all databases on this PC and no longer
  requires saving a database. Existing values are taken over once per database; if they differ, the stricter one wins. The
  setting no longer travels with the database, so set it again on another PC.
- Saving a new entry only takes the username and password from the form. Address data, checkboxes and similar fields of a
  registration no longer end up in the entry. If an email field exists, it is preferred over any other text field as the
  username.
- New in the context menu of input fields: "Add this field to the entry" for fields KeePassFerry doesn't recognise, such
  as a PIN. The field then appears in the entry's edit window and is filled in from then on, with the KeePassFerry icon.
- Additional fields of an entry are only filled into their own input field (same "id" or "name"), no longer into any other
  field of the same type.
- Two-factor setup detection: a key shown as plain text no longer triggers the notice (issue #19). Only a QR code or an
  otpauth link whose content is a valid key does. A QR code is first read directly from the page; a picture of the
  visible tab is only taken if that finds no key.
- Add → Two-factor key: "Paste from clipboard" and Ctrl+V accept a screenshot of the QR code. It is checked for a valid
  key; the image itself is not stored. A key or link can still be pasted as text.
- Add → Image: a QR code only counts as a two-factor key if its content is valid; otherwise it is saved as an image.
- Popup: "Open KeePass" moved from the footer to the database menu at the bottom left, which also opens without an open
  database.
- Related domains: Apple's one-way relations are taken over, e.g. entries of trello.com are offered on
  id.atlassian.com, but not the other way round.

## 1.0.21 – 2026-11-05

- List at a field, ⋯ view: also shows your own fields from KeePass (Advanced → String fields, e.g. PIN, customer
  number); protected ones are fetched only when clicked. Fill and copy work for them too.
- ⋯ view: "Open in KeePass" instead of "Edit entry" – opens the entry in KeePass' own edit window.
- ⋯ view: the entry stays where it is when the view opens (no jump), the view starts at the top.
- KeePass edit window opened from the browser uses the entry's own database (with several databases open it used
  the active one's icons and suggestions).

## 1.0.20 – 2026-11-05

- Breach check per database (plugin): a newly opened database is never checked on its own. A tip in the popup
  points to the KeePass options, where each open database can be turned on (setting per PC, not stored in the
  database). On the first start, databases that already have check results stay on.
- One-time code fields built as password fields (e.g. `name="totp"`) are recognised: they get the code instead of
  the password, and submitting them no longer offers to replace the entry's password with the code.
- List at a login field: one action button (⋯) per entry instead of a row of buttons. It opens "Fill into this
  field" with username, password, one-time code and the entry's other fields – the value goes into the field the list
  belongs to (e.g. the code into a code field that was taken for a password field); a small ⧉ copies instead; "Edit"
  below. Without a field (list opened by shortcut) a click copies.
- No more false "Two-factor key found" notices on ordinary pages (e.g. a project name that happens to be valid
  Base32 next to "2FA" in a review): a key in lower case must be grouped, and it must be close to the setup text.
- "Capture page for diagnostics" also records extension/plugin version, browser, the requested frames, and per field
  the page's label/placeholder, maximum length, input mode, whether it counts as a code field, its role in the
  detection and whether KeePassFerry filled it (still never field contents).

## 1.0.19 – 2026-11-04

- Multi-step logins (e.g. Google): the username from the first step is remembered for the tab. On the password step
  KeePassFerry picks the entry with that username; if there is none (new account), nothing is filled in automatically
  and after signing in it offers to save the new account – even if it uses the same password as an existing one
  (like Bitwarden).
- Pages without a form (e.g. Google): pressing Enter and German button labels ("Weiter", "Anmelden") count as
  submitting; a hidden field that already holds the site's username is no longer overwritten.
- Pairing and the security warning show only one Windows notification instead of two.
- KeePass options, paired browsers: new column "Last connected"; an unpacked developer build is named
  "KeePassFerry (Edge, dev)"; "Reset pairing" in the extension removes its old pairing in KeePass first (plugin 1.0.19).
- Read-only databases (e.g. shared view-only, plugin 1.0.19): not offered as a save target, no "update?" offer for
  their entries, the pen is disabled with a reason, and the breach check skips them.
- Popup footer: the active database's name, or "2 databases" with a list (active, read-only); with more than one
  database open, each entry shows which database it is in.
- Pages with several forms on top of each other (e.g. 4pda.to): a form hidden with `visibility: hidden` no longer wins;
  icon position no longer taken from an invisible layout container (SourceForge).
- Diagnostic log on: popup button "Capture page for diagnostics" writes the page's field structure (no contents).

## 1.0.18 – 2026-11-03

- List of logins at a field: a click on the page next to the list closes it (like KeePassXC-Browser, only real
  clicks); before, only × closed it.
- List of logins at a field: entries with a one-time code have a button "Copy one-time code"; the code is fetched from
  KeePass only when clicked (issue #14).
- List of logins at a field: aligned with the visible frame of the field; on pages where the input is narrower than
  its frame (e.g. the Microsoft sign-in) it started in the middle of the field.
- Field icon next to a page button that only shows while the mouse is in the field (e.g. the eye on the Microsoft
  sign-in): the icon no longer jumps back and forth; once moved aside it stays there.
- Code cleanup: the extension passes ESLint again (Vue 3 rule set, no functional changes).
- Related domains come only from Apple's Password Manager Resources; the own list is gone. Apple covers all providers
  whose login pages are on different domains (e.g. Microsoft, Amazon, eBay, Apple, Stack Exchange).

## 1.0.17 – 2026-11-03

- List of logins at a field (issue #14): the ⋯ button did nothing visible (its menu opened outside the visible
  area). It is replaced by a pencil button that opens the entry in the edit window of the popup.
- Settings that take effect in KeePass are now set in KeePass (Tools → KeePassFerry options): the breach check (with
  its progress), expired entries and the advance warning. They apply to all browsers connected to that KeePass. The
  extension's settings show a "Set in KeePass" button at these places that opens the dialog directly (issue #10). The
  advance warning starts at 7 days; a value chosen in the browser before is not taken over.
- Generated passwords are no longer backed up in KeePass (issue #15): every generated password, even unused ones,
  created a backup entry. Copy or insert the password and save the entry as usual. Existing backups stay in the
  database; the group "Generated passwords" can be deleted if not needed. The setting is gone.
- The tip "Check passwords for data breaches" opens the KeePassFerry options in KeePass.
- Requires the plugin of this version for the options dialog; the extension asks for the plugin update.
- Welcome page: with an outdated plugin it showed "KeePass is locked"; it now says that the plugin needs an update and
  step 1 has an "Update now" button (without a plugin it keeps the download button). The settings page shows the same
  button next to "New version for KeePass available".
- "Update now" shows a spinner while KeePass checks for the update and reports when no newer plugin has been released
  yet; the button can then be clicked again.
- "Open KeePass" from the browser while KeePass was in the notification area: afterwards the close button (X) did
  nothing when it is set to minimize to the notification area (issue #16).
- List of logins at a field: entries with the line "Related domain" no longer make the list scroll with only a few
  entries.

## 1.0.16 – 2026-11-03

- Fixed: with a KeePassFerry plugin older than 1.0.15, the extension 1.0.15 showed only "KeePass is not running" and no
  update notice (the new protocol names were not recognised). It now shows the notice "The KeePassFerry plugin is
  older than this extension" with "Update now"; everything else stays off until the plugin is updated.
- Fixed: "Update now" in the popup notice did nothing; the click never reached the background of the extension.
- "Update now": the notice stays when the setup is cancelled (it can be started again) and disappears by itself as
  soon as the updated plugin is connected.
- Fixed: answers "no" from the plugin (e.g. "Hide expired entries" is off) were dropped, so the request waited
  forever. The settings page therefore showed plugin options (breach check, expired entries) as off for a while and
  the connection status stayed grey. Options stored in KeePass are now greyed out until KeePass has answered.
- KeePass plugin: the breach check is set up before the browser can connect, so an early request no longer reports
  it as off.
- Signing scripts use the renamed plugin folder.
- Related domains: Apple's list of websites sharing one login (Password Manager Resources, MIT, about 200 groups,
  e.g. all Envato sites) is now included next to KeePassFerry's own list; only registrable domains are taken over.
  Removed from the own list: disneymoviesanywhere.com (now Movies Anywhere, a separate account) and aliyun.com
  (Alibaba Cloud, separate from the alibaba.com account).
- Password rules and change-password addresses updated to Apple's current version.

## 1.0.15 – 2026-11-02

- **Update the extension and the KeePass plugin together:** the connection between them now uses KeePassFerry's own
  protocol names, so version 1.0.15 of the extension only works with version 1.0.15 of the plugin and vice versa. The
  extension asks for the plugin update; until then it cannot connect.
- KeePass plugin: KeePassFerry now stores its settings per entry and per database in its own fields
  (`KeePassFerry.Entry`, `KeePassFerry.Config`). When a database is opened for the first time with this version,
  existing settings from Kee/KeePassRPC (`KPRPC JSON`, `KeePassRPC.Config`) are copied over once, so nothing is lost.
  After that KeePassFerry no longer reads Kee's fields and never changes them. The result (database settings, number
  of entries taken over) is written once to the diagnostic log (Documents\KeePassFerry\diagnose.log).
- KeePass plugin, "KeePassFerry" tab in the entry dialog: only what is needed. "General" keeps hide / never fill in /
  never submit, "URLs" stays, "Form fields" only appears when the entry has more than username and password, the
  match accuracy per entry (the database default applies) and the realm (only shown when set) are gone.
- KeePass plugin: the Public Suffix List (used to tell e.g. `login.amazon.co.uk` and `amazon.co.uk` apart from
  `co.uk`) is now built into the plugin from the same, current file as the extension (as of 2026-10-31). Before, the
  bundled `DomainPublicSuffix.dll` downloaded it from publicsuffix.org at KeePass start; that download and the DLL are
  gone. IP addresses no longer get a "domain" (before, 192.168.0.1 counted as domain "0.1", so a router entry could be
  offered on other IP addresses).
- Passkey dialog: now opens as a modal dialog in the browser's top layer, so it appears above websites that show their
  own passkey prompt as a modal dialog (e.g. Sony) and can be clicked; before, it stayed behind it.
- Fixed: creating a passkey failed on sites that use the relying party ID of another domain via Related Origin
  Requests (e.g. GMX: RP ID auth.gmx.net on passkey-admin.gmx.net). KeePassFerry rejected the request with a
  SecurityError before its dialog appeared. It now checks https://<RP ID>/.well-known/webauthn as the WebAuthn
  standard requires (without cookies or referrer, redirects only to HTTPS, status 200 with application/json, at most
  5 domain names) and accepts the origins listed there.
- Leaked passwords: a red warning icon with the number of affected entries in the popup's bottom bar opens the list of
  all leaked passwords at any time (the "newly found" card still appears only once). The list shows one compact line
  per entry with the number of breaches as a small badge; clicking a line opens the edit window to enter the new
  password, a small button opens the website's change-password page.
- Confirmation after saving an entry: only "Close", no "Open in KeePass" button any more.
- "News and tips": the tips now come first (they guide you to what is still missing), the news per version below.
  The button in the bottom bar pulses gently and shows a dot while there are tips you have not hidden yet, otherwise
  it stays quiet (no animation when the system asks for reduced motion). The keyboard shortcut tip now shows the
  shortcut (the text had an empty gap: "Press  to fill …").
- Public Suffix List updated to the current version from publicsuffix.org (2026-10-31, about 1,900 new entries); it
  decides which addresses belong to the same website. It is now a separate data file with an update script.
- Code cleanup: all names inherited from Kee/KeePassRPC replaced (plugin folders, files, classes, protocol names,
  stored keys of the extension's settings, which are moved once), the unused WebSocket connection and its settings,
  old security level settings and unused Kee/KeeFox migrations removed. Existing settings are kept.
- "News and tips" no longer freezes the popup after a tip was hidden: the list of hidden tips was stored in a form
  that could not be read back (this also kept the button from pulsing). Already stored values are read correctly.
- No more error entries after reloading or updating the extension: tabs that extensions may not access (e.g. edge://
  pages, add-on stores) are skipped quietly, and the passkey bridge stays out of frames without a real origin
  (sandboxed iframes, about:blank), where it caused "Invalid target origin 'null'".
- Edit window opened from the list of leaked passwords: the back arrow and "Cancel" return to the list. The list keeps
  its scroll position while the popup is open (after editing and when closing and reopening it).
- Edit window: entries without a web address no longer leave a spinning button next to "Save" that pushed the
  buttons out of the popup (happened with "Save new entries in the last used group" turned on).
- Field icons only appear at fields that are really visible: no stray icon for hidden fields any more (e.g. Sony's
  password field for the next step, fields only for screen readers, collapsed or transparent areas). The same check
  as for filling is used.
- Popup notice "The KeePassFerry plugin is older than this extension" no longer shows a close button (it could not
  really be closed); it stays until the plugin is updated. Other notices disappear immediately when closed.
- Password generator: on websites with known password rules (e.g. 5–8 characters, only certain special characters)
  the profile "Suitable for <site>" is preselected and generates a password the website accepts; the rules are shown
  as small chips. Rules from Apple's Password Manager Resources (MIT licence, bundled, no network access).
- "Change password on the website": a key button at an expanded entry opens the website's change-password page
  (from Apple's list, otherwise the standard address /.well-known/change-password if the website supports it).
- Check passwords for data breaches (Security, optional, off by default): when turned on, KeePass checks all
  passwords at "Have I Been Pwned" in the background, new and changed ones right away, the others again every 30 days
  and everything once more after turning the check back on; only the first 5 characters of a checksum (SHA-1) are
  sent, never the password. The result is written to the same field and format as the KeePass plugin "HIBP Offline
  Check" (both understand each other). Affected entries show a red warning with a "Change password" button; the
  settings show progress, the time of the last check and connection problems. No Windows notifications; instead
  the popup shows a card when passwords were newly found in breaches ("Show" lists them with "Change password",
  "Got it" hides the card until the next new finding). With the check turned off, KeePassFerry shows no warnings.
  Requires the plugin of this version.
- News and tips in the popup (✨ in the footer): what's new in this version, earlier versions to expand and tips for
  what is still missing (e.g. Windows Hello, breach check). After an update a notice appears once.
- Faster popup on sites with many related domains (e.g. Amazon's country sites): the plugin no longer re-reads each
  entry's settings for every searched address (search over 18 Amazon domains: about 1.2 s → 80 ms).
- Two-factor setup: a QR code in a collapsed part of the page (e.g. Amazon before choosing "Authenticator app") is
  no longer detected; it is detected as soon as it becomes visible. The "Two-factor key found" notice appears once
  per page and key, and a key found on a page is discarded when the page is reloaded or left (many sites create a
  new key each time, so the popup no longer offers an outdated key). A key found on the current page survives a
  restart of the extension's background.
- Settings: the sections are in the same order as in the navigation.
- Saving an entry: the confirmation now appears right away on the page ("Saved in KeePass")
  instead of only the next time the popup is opened.
- Password generator: shows where the backup of a generated password is stored; passwords generated by the
  website's rules are backed up too. The backup can be turned off under "Saving entries" (moved from the KeePass
  options dialog).
- New tips under ✨: pin KeePassFerry to the toolbar, fill in with the keyboard shortcut, passkeys, turn off the
  diagnostic log.
- Settings cleaned up: removed "A specific website" (per-site settings; existing rules keep working), "Use this
  database when opening KeePass", "Remember the last used KeePass database", "Log level" and "Ignore case" (now always
  ignored). Options that depend on another one are indented below it. Settings changed elsewhere (e.g. in the popup)
  are shown correctly when you return, and options stored in KeePass no longer appear as "off" while KeePass is
  still connecting.
- Fixed: after editing an entry from the popup search, the expanded entry still showed the old username.
- Removed the option "Unlock a locked database immediately" (issue #11): it asked for Windows Hello as soon as a
  page contained a login form, also on sites where you are already signed in (hidden login forms). A locked database
  is unlocked by clicking the lock icon in the field or the toolbar icon, as before.
- Backups of generated passwords (issue #12) now go to KeePassFerry's own group "Generated passwords" at the top
  level; Kee's groups ("Kee", "Kee Generated Password Backups") are no longer used or renamed, so switching back to Kee
  finds them unchanged. Titles name the website and time ("example.com – 02/11/2026 15:40"), and the address is also
  stored when the password was generated in the popup (before: "unknown URL"). Existing backups stay where they are.
  Requires the plugin of this version.
- Entries with an expiry date in KeePass ("Expires", issue #10): new setting "Expired entries" (Finding entries).
  "Remind me to change the password" (default) keeps filling them in and shows a notice on the page right after
  filling in and in the popup, before the date (advance warning adjustable, default 7 days) and after it, with a link
  to the site's change-password page; "Later" hides it for that entry until the next day. "Hide" no
  longer suggests, fills in or finds expired entries; the advance warning then says that the entry will be hidden.
  When saving or updating an entry, "Expires" offers a new period (1 week to 1 year, or never), like the presets in
  KeePass. Entries without an expiry date are not affected. Requires the plugin of this version.
- Two-factor keys: when KeePassFerry saves a new key into an entry that still has KeePass's own `TimeOtp-*` fields,
  these are removed (the old state stays in the entry history). Before, the entry ended up with two different keys,
  and KeePass's {TIMEOTP} / Ctrl+T used the old one. Requires the plugin of this version.

## 1.0.14 – 2026-11-01

- "Edit entry" window: new "Delete entry" button. After a confirmation the entry is moved to the KeePass recycle bin
  (never deleted permanently; it can be restored in KeePass). If the recycle bin is turned off in the database,
  nothing is deleted and the extension asks you to delete the entry in KeePass. Requires the plugin of this version.
- Passkeys: registering a passkey on GitHub failed ("Passkey registration failed"). The passkey object returned to the
  page now has writable properties like a native one, so pages that adjust it (e.g. GitHub's webauthn-json) work.
- Right-click menu of an entry: the items are now simply "Username", "Password" and "One-time code" (without "Insert").
- Security hardening (thanks to the review in issue #9):
  - Once the extension is paired with a KeePass, it no longer connects to a different, unknown KeePass; to switch,
    reset the pairing in the settings. A new KeePass is only remembered after the pairing with verification code.
  - Logins saved for https are no longer filled or submitted automatically on an unencrypted http page of the same
    site (choosing the entry manually still works).
  - One-click update: the downloaded setup is locked against changes and its checksum is verified again on disk
    right before it is started.
  - Pipe: messages before the encrypted channel is established are limited to 64 KB, an unfinished handshake is
    closed after 5 minutes, and at most 16 connections are accepted at the same time.
  - The developer extension ID is no longer allowed by default (only with `KeePassFerry.AllowDevExtension` set to
    true in KeePass.config.xml, for loading the extension unpacked).
  - Pairing: the verification code now also depends on a secret random value that the extension commits to (by
    hash) before KeePass answers and reveals only afterwards. Someone in between can no longer search for values that
    make both sides show the same code. Existing pairings are not affected; a new pairing requires the plugin of this
    version (an older plugin is asked to update first).
  - Two-factor setup from a QR image: images from other origins than the page are loaded without cookies.
  - Release build: third-party GitHub Actions pinned to commit SHAs, Inno Setup to a fixed version.
  - Filling the browser's own sign-in dialogs (HTTP basic authentication, proxy) is now off by default, because such
    dialogs can also be triggered by embedded third-party content. Turn it on in the settings under "Network
    authentication" if you need it (e.g. for a router or NAS).
  - Removed an unused Kee leftover script.

## 1.0.13 – 2026-11-01

- Right-click on selected text → "Add "…" to entry": opens the familiar "Edit entry" window with "Add" expanded and
  the selection (complete, including line breaks) as content; choose recovery code, two-factor key, note or custom
  field there. The entry last used in the tab is opened directly; otherwise choose an entry from the matches of the
  page, search all entries, or create a new entry for the page (it is only created in KeePass on "Save"; "Cancel"
  leaves nothing behind). The selected text is kept when switching the kind. If the database is locked, this
  deliberate click asks for the unlock first.
  A new entry can be placed in any group (preselected: the group used last, otherwise the database root).
- "Add" in the edit window: kinds sorted alphabetically, "Custom field" preselected.
- Group tree ("Where?" and the group of a new entry) redesigned: one line per group, collapsible, the chosen group
  marked; only the top level and the path to the chosen group start expanded.
- Changed password: if the login details just entered belong to an existing entry (same username) but the password
  differs, the notice "New password detected" offers to update that entry instead of saving a second one; "Update …"
  opens it with the new password prefilled (the old one is kept in the entry history). Only offered once no login form
  is visible any more (a failed login, e.g. a typo, is not offered) and while the database is unlocked; a different
  username with the same password still counts as another account. A later successful login with the saved password
  withdraws an earlier offer for a mistyped one.
- Two-factor notice on the page: the button now reads "Save …" like the login notice, so both buttons fit in one line.
- "Save …" and "Update …" in the page notice open the dialog directly even if an entry was saved in the popup less than
  two minutes earlier (until now only the main view with "You recently saved an entry" appeared).
- Sites that replace the password in the field with asterisks right after sending it (e.g. some banks) no longer
  trigger "New password detected". On such sites a really changed password cannot be detected either; update the
  entry yourself.
- Multi-step login: the entry carried over from the username page is now remembered together with its database, so a
  changed password on the password page is offered as "New password detected" instead of "Save login".
- Saving login details: a further login attempt on the same page is recognised again (e.g. after "wrong password"
  without the page reloading); before, only the first, mistyped attempt was offered for saving.
- The "Save login" notice only appears on pages of the website where the details were entered, no longer on other
  websites opened later in the same tab.
- Editing an entry with the pencil right after logging in keeps the entry's title (it was replaced by the page title),
  and editing no longer changes the group preselected for new entries.
- Removed: the extra Windows notification for the first save offers and the 90-second pause of save notices after
  editing an entry.
- Security: the extension's scripts inside web pages (including third-party frames) no longer receive the full
  internal state. Passwords in the save and edit window, generated passwords, search results, notifications and the
  database tree with all entries stay in the background, the popup and the extension's own panels; pages only get the
  connection state and the names of the open databases.
- "Two-factor key found" notice no longer appears when the key on the page is already stored in a matching entry:
  the extension compares the entry's current code with a code it computes locally from the found key (the key is
  never sent to KeePass); the code is then filled in as usual. Only checked while the database is unlocked; a key
  found while it is locked or before KeePass is connected (e.g. right after the browser starts) is checked as soon as
  the database is available, and the notice then disappears.

## 1.0.12 – 2026-10-28

- Right-click menu no longer asks KeePass to unlock a locked database: while locked it does not query KeePass at all
  (since 1.0.11 every page load or tab switch triggered the unlock prompt). Once the database has been unlocked, e.g.
  by clicking the toolbar icon, the menu is rebuilt with the matching entries.

## 1.0.11 – 2026-10-28

- Right-click menu also lists the matching entries on pages without any login form (e.g. a page with only a search
  field); it is rebuilt on every page load in the active tab.
- Extension: shows "New version for KeePass available" with "Update now" when the plugin is older than the version
  recommended for this extension (not just when it is no longer compatible). No network request is needed for this.
- Update from KeePass: after the restart a Windows notification reports the result (version old → new, click opens
  the changes), without blocking the unlock prompt; a failed update is reported as well.
- Browser registration (native messaging host) is checked again when a database is opened and every 15 minutes and
  repaired if something removed it, e.g. a cleanup tool.

## 1.0.10 – 2026-10-28

- Context menu: right-clicking into any input field lists the matching entries; for each entry the username,
  password, one-time code or any custom field can be inserted into exactly that field (values are fetched from
  KeePass only on click). Works on pages without a detected login form too, e.g. security questions after login.
- Context menu is updated as soon as a page reports its matches (also after saving the database), no reload needed.
- Password generator opened by right-clicking into a field: new "Insert" button fills the password into that field.
- Custom fields: protection ("Protected") can be switched on or off when editing a field in the popup (requires the
  plugin of this version). New custom fields are unprotected by default; recovery codes stay protected.
- Uninstaller: closes a running KeePass (after the confirmation, KeePass asks about unsaved changes) and the
  connection helper started by the browser, so the plugin files are removed without a restart.

## 1.0.9 – 2026-10-27

- Setup: the uninstall entry in Windows now points to the plugin folder instead of the KeePass folder. Third-party
  uninstallers (e.g. HiBit, Revo) offered the whole KeePass folder as leftovers after uninstalling KeePassFerry.
- Results list: entries with a passkey or a one-time code (OTP) are marked with a small icon.
- Passkey dialog: entry title and username are shown in full, notes such as "has a passkey" below them.
- Popup: up to 30 entries for the current site.

## 1.0.8 – 2026-10-24

- Related domains: an entry for one domain of a provider is also offered on its other domains, e.g. outlook.com on
  login.live.com (Microsoft, Google, Apple, Amazon, eBay, PayPal, Ubiquiti, Proton, Atlassian, X and others). Such
  matches come after direct ones and are marked "Related domain: …". Multi-page sign-ins keep the entry chosen on
  the first page across these domains (e.g. login.microsoftonline.com → login.live.com), also for one-time codes.
- Network sign-in window redesigned: site in the header, entries as cards, "Enter manually" button.
- Plugin update from the browser no longer blocks the connection: the plugin answers at once and runs download,
  signature check and setup in KeePass, which comes to the front so the Windows prompt is visible; update steps are
  written to the diagnostic log. For plugins before 1.0.8 the button opens the release page instead.
- Windows notifications show the actual notice and open the popup when clicked.
- Edit window: username and password can no longer be removed, removing other detected fields is only marked until
  "Save"; fixed the edit window changing the entry shown in the results list.
- Settings: missing texts for the website search field.

## 1.0.7 – 2026-10-24

- Notes, custom fields (e.g. recovery codes) and attachments of an entry are shown in the expanded entry and in the
  edit window; the list marks entries with notes or attachments. A click on the text opens a preview (images, notes,
  protected values only on request); images, PDF, text and notes can be opened with the default Windows app (via the
  plugin: encrypted, read-only temporary copy that is deleted after two minutes, on lock and on exit).
- Edit window: notes and custom fields can be edited and removed, pasted images can be named and renamed; all changes
  are applied with "Save". Removing additionally detected fields is only marked until "Save" (undo possible);
  username and password can no longer be removed. Saving only additions no longer leaves the popup in edit mode.
- Paste from the clipboard by button instead of a global Ctrl+V; the optional clipboard permission is granted in the
  settings. Editing an entry keeps its URLs and fields and no longer shows the "different website" warning.
- Saving: the same username rule as for filling (no more "full name" as username), the site name as entry title.
- Matched logins list: width from the longest entry, full text as tooltip.
- One-time codes: no filling into hidden fields (e.g. inside a collapsed section), the same code is never filled in
  automatically twice on the same page (pages that submit by themselves and reload no longer loop), code fields
  that appear later (expanded section, dialog) are found, and the field icon is also shown for code inputs placed
  over drawn digit boxes. A found but unsaved two-factor key is offered again when the popup is opened.
- Tooltips on all icon buttons, missing texts in the settings added.
- The extension needs plugin 1.0.7 (new functions for attachments and notes); older plugins get the update notice.

## 1.0.6 – 2026-10-22

- Google Chrome: the plugin accepts the KeePassFerry extension from the Chrome Web Store; the setup offers to open
  its store page for Chrome as well.
- Extension manifest uses paths without a leading `./` (required by the Chrome Web Store).

## 1.0.5 – 2026-10-22

- KeePass shows KeePassFerry everywhere instead of Kee: new options window (save behaviour, paired browsers with
  "Remove pairing", version and update check), entry/group/database tabs and dialogs in German and English with
  KeePassFerry icons. The group tab shares a group with the browser; sharing the top group means the whole database.
  Generated password backups are stored in "KeePassFerry – generated passwords".
- Removed the unreachable Kee sign-in (SRP), Kee welcome and new-database dialogs and locations; connections are
  only accepted over the paired, encrypted channel. Plugin settings use their own `KeePassFerry.*` keys.
- KeePass's own update check verifies the signature of `version.txt` (release key).
- Setup: starts KeePass again after installing (also for one-click updates); uninstaller in the plugin folder with
  the KeePassFerry icon.
- Extension: unused Kee files, styles and texts removed, one permission less (`unlimitedStorage`), smaller package
  (no source maps); unit tests run again.

## 1.0.4 – 2026-10-22

- Windows setup (`KeePassFerry-Setup.exe`): finds KeePass, installs the plugin into `Plugins\KeePassFerry`, closes
  and restarts KeePass if needed, and offers to open the browser extension's store page for each installed browser.
- KeePass menu "KeePassFerry" with "Options …" and "Check for updates …"; KeePass's own update check now knows
  KeePassFerry.
- The plugin reports its version to the extension. If the plugin is older than the extension (the store only
  updates the extension), the popup shows a notice with "Update now": the plugin downloads the setup from the
  GitHub release and installs it only if the checksum list is signed with the KeePassFerry release key (RSA 3072,
  kept offline), names a newer version than the installed one and matches the downloaded file. Downloads follow
  redirects only via HTTPS to github.com and githubusercontent.com. Releases are published only after signing.
- Welcome page with a download button for the setup and updated installation steps.
- Settings: new icons and colours, consistent with the popup.

## 1.0.3 – 2026-10-22

- New settings section "KeePassFerry": fill one-time codes automatically, detect two-factor setup, passkeys with
  KeePassFerry, show icons in input fields, unlock a locked database immediately (off by default), turn off Edge's
  password saving (previously always on).
- One-time codes are no longer filled into fields for codes sent by SMS, e-mail or WhatsApp (detected from the page
  text); the icon still allows filling the app code on demand.
- Network authentication dialog redesigned; install page uses the new theme.
- No more "What's new" page after updates (the old Kee page advertised Kee Vault).
- Removed the leftover Kee Vault integration, SRP pairing and old Kee pages; the toolbar no longer blinks when
  offering to save (the page notice replaces it).

## 1.0.2 – 2026-10-21

- New popup design: one flat surface, entry rows instead of cards, consistent Tabler icons, compact notices,
  actions in the footer; edit and group selection as separate pages with a fixed save bar; redesigned password
  generator and two-factor setup dialog. Light and dark theme.
- Edit an entry: add a recovery code, two-factor key, note, custom field or image (paste with Ctrl+V); list and
  remove additional fields and attachments; everything is applied with a single "Save".
- Popup: "Fill into page" next to copy for username, password and one-time code.
- Login field detection like Chromium: `autocomplete`, the last text field before the password field, or a single
  login-like field in the first step of multi-step logins. No more field icons on name, IBAN or settings fields;
  no save prompt for forms without a password.
- Locked database: no automatic Windows Hello prompt any more. Login and code fields show a lock icon; clicking it
  or the toolbar icon unlocks and then fills. The toolbar icon shows the same lock.
- One-time codes: split code boxes (one digit per field) are filled, with the validity ring next to them; the code
  of the right account when several accounts share a site; QR codes inside iframes are recognised; live tooltip.
- Field icons stay clear of site buttons (e.g. password reveal) and hide when covered by a dialog or panel.
- Fixed: popup showed old data after editing an entry.
- Store listing in German and English; outdated Kee translations removed.
- Plugin: new methods to add text fields, list and remove fields and attachments (with entry history).

## 1.0.1 – 2026-10-21

- Plugin: the extension from Microsoft Edge Add-ons may connect (ID `ghkhbdnhojpeibdjdlgojfdjhedapmhg`), in
  addition to the unpacked developer build. Install this plugin version before installing the extension from the store.

## 1.0.0 – 2026-10-21

First release of KeePassFerry (fork of Kee 4.1 and KeePassRPC 2.0.2).

- Native messaging and a per-user named pipe instead of a WebSocket port; only the bundled host may connect.
- New secure channel: ECDH P-256, HKDF-SHA-256, AES-256-GCM, replay protection, pairing with a six-digit code
  confirmed in KeePass. Reset pairing in the settings.
- One-time codes (TOTP, RFC 6238; `otpauth://` and KeePass `TimeOtp-*` fields): automatic fill, floating icon with
  validity ring, copy in the popup, setup from QR code or secret into the right existing entry.
- Passkeys (WebAuthn, ES256) stored in KeePassXC-compatible fields, preferably in the existing login entry;
  WebAuthn Signal API (removed passkeys, renamed accounts).
- Background unlock: a login page, an icon click or a field icon triggers only the Windows Hello prompt, brought
  to the foreground with focus.
- Selecting an entry among several matches fills username and password.
- Screenshots pasted with Ctrl+V are compressed and stored as entry attachments.
- No save prompt when the submitted data already exists in KeePass (including multi-step logins).
- Redesigned popup, settings, matching-logins list and dialogs; light and dark theme; German and English texts.
- Optional diagnostic log (no secrets).

---

# Deutsch

## 1.0.65 – 2027-01-02

- KeePass: Das Entsperren mit Windows Hello ist besser geschützt. Nutzt du es mit KeePassFerry, aktualisiere bitte das Plugin.
- KeePassFerry gibt es jetzt auf Italienisch: Erweiterung, KeePass-Plugin, Setup und Installer. Danke an @Ruskie-it fürs Gegenlesen. (#92)
- KeePass: Die Update-Überprüfung zeigt jetzt, ob das Plugin zu deiner Browser-Erweiterung passt, statt „Unbekannt“. KeePass öffnet das Fenster weiterhin nicht wegen KeePassFerry; Updates bekommst du mit einem Klick in der Erweiterung.
- KeePass: Kann KeePassFerry nicht starten, weil ein zweites KeePass läuft oder das Plugin doppelt im KeePass-Ordner liegt, sagt die Meldung jetzt, was von beidem es ist und was zu tun ist. (#93)
- Installer: neues Aussehen, passend zu den Fenstern des Plugins.

## 1.0.64 – 2027-01-01

- KeePass: Entsperrst du eine Datenbank längere Zeit nur mit Windows Hello, fragt KeePassFerry, ob du das Hauptpasswort wieder einmal eingeben möchtest, damit du es nicht vergisst. Voreingestellt sind 14 Tage, gefragt wird höchstens einmal am Tag; mit „Nein“ entsperrst du wie gewohnt mit Windows Hello. Im Reiter „Datenbanken“ der Optionen wählst du 7, 14 oder 30 Tage oder „Nie“. Danke an @azukhatri für den Vorschlag. (#90)
- KeePass: Die Spalte „KeePassFerry OTP“ zeigt in den letzten 5 Sekunden hinter dem Code, wie lange er noch gilt.
- Texte: Die Optionen sagen jetzt klarer, dass die angehakten Datenbanken jedes Mal gemeinsam entsperrt werden, wenn du KeePass entsperrst. Die Erweiterung schreibt überall „Hauptpasswort“, wie KeePass.

## 1.0.63 – 2027-01-01

- KeePass: KeePassFerry kann Datenbanken jetzt selbst mit Windows Hello (Gesicht, Fingerabdruck oder PIN) entsperren, ohne weiteres Plugin. Einschalten lässt es sich je Datenbank im neuen Reiter „Datenbanken“ der KeePassFerry-Optionen. Die Schlüssel liegen verschlüsselt auf diesem Gerät, nur Windows Hello gibt sie frei. Änderst du den Hauptschlüssel, wird der gespeicherte Schlüssel automatisch erneuert. Nutze je Datenbank nur ein Plugin für Windows Hello, also zum Beispiel KeePassFerry oder KeePassWinHello.
- KeePass: Mehrere Datenbanken lassen sich beim Start von KeePass und nach dem Sperren gemeinsam entsperren. Für alle mit Windows Hello genügt eine Bestätigung, bei den übrigen fragt KeePass nacheinander nach dem Hauptschlüssel. Abbrechen führt zur nächsten Datenbank. Alle anderen Datenbanken bleiben als gesperrter Tab erreichbar.
- Beides ist ausgeschaltet, bis du es einschaltest.

## 1.0.62 – 2026-12-30

- KeePass: Einträge haben ein neues Menü „KeePassFerry“ für Passkeys und Einmalcodes. Damit lassen sie sich kopieren, verschieben und entfernen, auch zwischen zwei geöffneten Datenbanken und ohne Zwischenablage. Außerdem zeigt es die Details eines Passkeys, kopiert den aktuellen Code und zeigt den Schlüssel als QR-Code für ein zweites Gerät.
- KeePass: Eine neue Spalte „KeePassFerry OTP“ zeigt den aktuellen Einmalcode in der Eintragsliste. Einschalten lässt sie sich unter „Ansicht → Spalten konfigurieren...“.
- Einmalcodes: Haben mehrere Einträge einer Website einen Code, wählst du den Eintrag jetzt am Codefeld aus.
- Einmalcodes: Das Symbol am Codefeld erscheint jetzt auch an Feldern, die erst später dazukommen, und richtet sich nach dem Sperren und Entsperren von KeePass. Der Zeitkreis verschwindet, sobald du den Code änderst oder löschst.
- Passwortgenerator: Ein Umschalter über der Liste wechselt zwischen den Profilen von KeePassFerry und deinen eigenen Profilen in KeePass. Ein Knopf öffnet den Passwortgenerator von KeePass, um sie zu bearbeiten. Dafür ist das Plugin dieser Version nötig. Danke an @azukhatri für die Meldung. (#88)
- Speichern: „Nicht jetzt“ verwirft das Angebot jetzt ganz, auch am Symbol und im Popup. Ohne Klick bleibt es wie bisher eine Weile im Popup. Danke an @azukhatri für den Vorschlag. (#90)
- Setup: Benötigt wird KeePass 2.61.1 oder neuer. Das Setup prüft das jetzt, bevor es etwas ändert, und die Erweiterung bietet nur ein Update an, das das installierte KeePass laden kann.

## 1.0.61 – 2026-12-26

- Passwortgenerator: neues Profil „Wörter“ mit zufälligen Wörtern, die sich leicht abtippen lassen, zum Beispiel am Fernseher oder Handy. Anzahl der Wörter, Trennzeichen, große Anfangsbuchstaben und eine Ziffer sind einstellbar. Mit Deutsch als Sprache kommen deutsche Wörter, sonst englische. „Empfohlen“ bleibt die Voreinstellung.
- Einstellungen: oben rechts ein Knopf, um KeePassFerry freiwillig über PayPal zu unterstützen. Er ist nur ein Link; es gibt keine Erinnerungen, und keine Funktion hängt davon ab.
- Liste am Feld und Passwortgenerator: Sie blieben auf Websites leer, die sich von anderen Inhalten abschotten, z. B. Filen. Danke an @azukhatri für die Meldung. (#87)
- Bilder von Websites (QR-Codes und Website-Symbole) werden jetzt an einer Stelle geladen, mit überall gleichen Regeln.
- Plugin: Ein zweites, von KeePassRPC übernommenes Austauschformat, das die Erweiterung nie benutzt hat, ist entfernt.

## 1.0.60 – 2026-12-23

- Suche im Popup: Einträge ohne Website-Adresse, z. B. WLAN-Passwörter oder Lizenzen, werden jetzt über Titel und Benutzername gefunden. Dafür ist das Plugin dieser Version nötig. Danke an @jrafaelg für die Meldung. (#86)
- Tipps: Ausgeblendete Tipps stehen unter den anderen Tipps und lassen sich zum Nachlesen aufklappen.
- Tipps: Gibt es KeePassFerry noch nicht in der Sprache des Browsers, bietet ein Tipp an, beim Gegenlesen einer Übersetzung zu helfen.
- Popup: Zu besonderen Anlässen ist das Symbol geschmückt und zeigt einen kurzen Gruß. Welche das sind, richtet sich nach Datum und Zeitzone des Computers; gesendet wird nichts.
- Popup: Das Symbol sieht jetzt auch gleich aus, wenn KeePass nicht läuft.

## 1.0.59 – 2026-12-23

- Kopplung: Der Hinweis, wenn ein anderes KeePass antwortet, ist jetzt verständlicher und sagt, was zu tun ist.
- KeePassFerry gibt es jetzt auf vereinfachtem Chinesisch: Erweiterung, KeePass-Plugin, Setup und Installer. Die Erweiterung folgt der Sprache des Browsers, das Plugin der Sprache von KeePass, Setup und Installer der Sprache von Windows. Danke an @brokenpoems für die erste Übersetzung und fürs Gegenlesen. (#84)
- Fenster in KeePass: Höhen, Spalten und Knöpfe richten sich jetzt nach dem Text, damit in keiner Sprache etwas abgeschnitten wird.
- Eingebettete Seiten: Das Eintragen aus dem Popup wurde verbessert. Liegt das passende Feld nur in einer eingebetteten Seite einer anderen Website oder in einem abgeschirmten Bereich (Sandbox), fragt KeePassFerry jetzt nach.
- Anmeldefelder: Der Tooltip am KeePassFerry-Symbol verschwindet beim Öffnen der Liste und steckt nicht mehr halb dahinter.

## 1.0.58 – 2026-12-23

- Setup: Bei „Installation nur für Sie“ prüft das Setup jetzt sofort, ob es in den KeePass-Ordner schreiben darf. Liegt KeePass unter „Programme“, bittet es, das Setup neu zu starten und „Installation für alle Benutzer“ zu wählen, statt später mit einem Zugriffsfehler abzubrechen.
- Passkeys: Die Anmeldung klappt jetzt auch bei Websites, die die Antwort streng prüfen, z. B. Pocket ID. KeePassFerry schickt die Angabe `credProps`, die nur zum Erstellen gehört, beim Anmelden nicht mehr mit und beim Erstellen nur, wenn die Website danach fragt. Vorhandene Passkeys funktionieren weiter. (#82)
- Anmeldeformulare, deren Kontofeld als „neues Passwort“ gekennzeichnet ist (`autocomplete="new-password"`): Der Benutzername kommt jetzt ins Kontofeld und das Passwort ins Passwortfeld, beim Ausfüllen und beim Speichern. (#85)
- Passkeys: Enthält KeePass für das Konto schon einen Passkey, zeigt ihn jetzt ein Fenster an und bietet „Anderes Gerät verwenden“ an, etwa um einen zweiten Passkey auf dem Handy anzulegen. Bisher lehnte KeePassFerry die Anfrage ohne Rückfrage ab. (#83)
- KeePass-Menü: Die Optionen öffnen sich jetzt direkt über „Extras → KeePassFerry-Optionen...“, ohne Untermenü. (#81)
- Einmalcodes: KeePassFerry liest jetzt auch Zwei-Faktor-Schlüssel, die mit den KeePass-Plugins KeeOtp, KeeOtp2 und KeeTrayTOTP angelegt wurden, auch für Steam. Der Eintrag bleibt dabei unverändert, die Plugins funktionieren also weiter. Im Bearbeiten-Fenster wandelt ihn ein Symbol neben dem Schlüssel in das KeePass-Format um. Danke an @brokenpoems für die Idee. (#84)

## 1.0.57 – 2026-12-21

- Download: Der neue Installer `KeePassFerry-Installer.exe` bleibt über alle Versionen gleich; er lädt das Setup des neuesten Releases, prüft dessen Signatur und startet es. Weil sich die Datei nicht ändert, warnt Windows SmartScreen mit der Zeit seltener. Die Willkommensseite der Erweiterung bietet ihn an; `KeePassFerry-Setup.exe` gibt es weiterhin.
- Passkeys: Neue Passkeys werden mit der eigenen AAGUID von KeePassFerry angelegt, die bei der FIDO Alliance eingetragen ist. Websites können sie so KeePassFerry zuordnen. Bisher zeigten manche Websites wie Google sie als „iCloud-Schlüsselbund“ an. (#69)
- Anmeldefelder ohne Formular werden jetzt auch erkannt, wenn die Seite zusätzlich ein Suchfeld ohne Formular hat (z. B. dns-shop.ru). (#76)
- Symbol in der Symbolleiste: Startet KeePass gesperrt neu, zeigt das Symbol jetzt gleich das Schloss statt des normalen Symbols.
- Hinweis auf ein Plugin-Update: Ist in Windows Smart App Control eingeschaltet, weist der Hinweis darauf hin, dass Windows das Update blockieren kann.
- KeePass-Optionen: Das Häkchen „Testversion der Erweiterung zulassen“ ist entfernt.

## 1.0.56 – 2026-12-20

- Website-Adressen werden beim Zuordnen einheitlich gelesen: Beim Suchen, Ausfüllen und bei Einmalcodes zählt immer der tatsächliche Server einer Adresse. Ein Benutzername oder Passwort vor dem Server wird weggelassen.
- Einträge, deren gespeicherte Adresse Anmeldedaten enthält (z. B. `http://name:passwort@192.168.1.1/`), werden jetzt auch gefunden, wenn die Seite ohne sie geöffnet wird, auch beim Abgleich „Exact“.
- Neue Einträge übernehmen keinen Benutzernamen und kein Passwort mehr aus der Adresse der Seite.

## 1.0.55 – 2026-12-19

- Sicherheit: Werte aus dem Browser werden nicht mehr gespeichert, wenn sie einen KeePass-Platzhalter wie `{REF:…}` enthalten. Das gilt für das Speichern und Aktualisieren von Anmeldungen, das Bearbeiten-Fenster, hinzugefügte Felder, Zwei-Faktor-Schlüssel, Passkeys und neue Gruppen. Platzhalter, die schon in einem Eintrag stehen, bleiben erhalten und funktionieren weiter, auch wenn der Eintrag aus dem Browser aktualisiert wird. Im Bearbeiten-Fenster zeigt das Feld einen Hinweis, und „Weiter“ bzw. „Speichern“ bleibt gesperrt, bis der Platzhalter entfernt ist. Platzhalter lassen sich weiterhin direkt in KeePass eintragen.
- Sicherheit: Die Suche nach passenden Einträgen, Feldhinweise, Einmalcodes und das Angebot zum Speichern verwenden nur noch die Seitenadresse, die der Browser für den Frame meldet.
- Sicherheit: Ist ein Eintrag nur für https gespeichert und die Seite über http geöffnet, wird auch der Einmalcode nicht mehr von selbst eingetragen, wie bisher schon das Passwort. Im Feld erscheint das Symbol, ein Klick darauf trägt den Code ein.
- Passkeys: Beim Anlegen ist ein Eintrag, der schon einen Passkey hat, nicht mehr vorausgewählt. Den vorhandenen Passkey ersetzt nur noch ein Klick auf „Ersetzen“, nicht mehr Enter oder ein Doppelklick.
- Passkeys: In eingebetteten Seiten einer anderen Website antwortet KeePassFerry nur, wenn die äußere Seite Passkeys dort freigibt, wie es der Browser verlangt. Sonst geht die Anfrage an den Browser.
- Anmeldefenster des Browsers: Ist die Anmeldung ohne Rückfrage eingeschaltet, gilt sie auf http-Seiten nur noch, wenn der Eintrag eine Adresse genau dieses Servers enthält, die nicht für https gespeichert ist. Sonst erscheint die Auswahl.
- Schreibgeschützte Datenbanken (z. B. nur lesend geteilt): Änderungen aus dem Browser werden jetzt mit einem Hinweis abgelehnt, bevor sich am Eintrag etwas ändert. Für neue Passkeys, Zwei-Faktor-Schlüssel und Texte aus dem Kontextmenü stehen Einträge solcher Datenbanken nicht mehr zur Auswahl. Sind nur schreibgeschützte Datenbanken offen, übernimmt beim Anlegen eines Passkeys der Browser bzw. Windows. Ausfüllen und Anmelden mit vorhandenen Passkeys gehen weiter.
- Einträge im Papierkorb von KeePass sind für den Browser nicht mehr erreichbar, auch wenn sie dort kurz vorher benutzt wurden.
- Chrome und Edge: Websites können KeePassFerry nicht mehr an der festen Adresse der Liste am Feld erkennen; sie wechselt jetzt bei jedem Browserstart, wie bei Bitwarden. Firefox verwendet schon eine zufällige Adresse.
- Adressmuster (reguläre Ausdrücke, KeePassFerry-Reiter eines Eintrags): Rechnet ein Muster bei einer Adresse zu lange, wird es nach einer Viertelsekunde abgebrochen und hält die Suche nicht mehr auf. Beim Zuordnen gilt es dann als nicht passend, beim Sperren wird der Eintrag nicht angeboten.
- Sicherheit: Der Hintergrund nimmt das Popup und die Liste am Feld nur noch von den eigenen Seiten der Erweiterung an.
- Für den Browser ausgeblendete Einträge (Zugriff pro Gruppe und pro Eintrag) bleiben jetzt auch bei Passkeys, bei Einträgen, die über ihre ID abgerufen werden, und in der Liste der Datenlecks außen vor.
- Gesperrte Adressen (KeePassFerry-Reiter eines Eintrags) gelten für die Adresse und alles darunter auf demselben Server; http und https zählen gleich. Bisher wurden die Adressen nur als Text verglichen.
- Anmeldefenster des Browsers über einen Proxy: Mit der Option, ohne Rückfrage anzumelden, tut KeePassFerry das nur mit einem Eintrag für genau diesen Proxy.
- Neue Einstellung unter „Sicherheit“: Kopierte Passwörter nach 30 Sekunden, 1, 2 oder 5 Minuten aus der Zwischenablage löschen (Standard: nie). Das gilt für Passwörter, geschützte Felder und erzeugte Passwörter, nicht für Einmalcodes. Wie bei Bitwarden wird nur gelöscht, wenn noch derselbe Wert in der Zwischenablage steht. Dafür braucht KeePassFerry die Erlaubnis, die Zwischenablage zu lesen; ist sie noch nicht erteilt, fragt der Browser einmalig danach. Der Tooltip des Kopieren-Knopfs nennt, wann der Wert gelöscht wird. Den Windows-Zwischenablageverlauf (Win+V) kann KeePassFerry nicht leeren.
- Passkeys: Das Kennzeichen „Nutzer geprüft“ wird nicht mehr gesetzt, wenn die Website ausdrücklich keine Prüfung möchte (`userVerification: "discouraged"`). Sonst bleibt es wie bisher gesetzt, weil die entsperrte Datenbank als Prüfung gilt, wie bei KeePassXC.
- Popup: Wird die Datenleck-Prüfung für einen Eintrag ein- oder ausgeschaltet, aktualisieren sich der Hinweis, der Zähler unten und die Warnung am Eintrag sofort. Bisher musste man das Popup dafür neu öffnen.
- Die Option „Neue Einträge ohne Nachfrage in der zuletzt verwendeten Gruppe speichern“ und das Ankreuzfeld „Neue Einträge immer hier speichern“ sind entfallen. Neue Einträge zeigen immer die Gruppenauswahl, die zuletzt verwendete Gruppe ist vorausgewählt; das gilt auch für Passkeys.
- Das Plugin bietet die ungenutzten Aufrufe `RemoveEntry` und `RemoveGroup` nicht mehr an.
- Datenschutzerklärung: nennt die Abfrage von `/.well-known/webauthn` bei Passkey-Anmeldungen.

## 1.0.54 – 2026-12-19

- Sicherheit: Bettet eine Website die Anmeldung einer anderen Website ein, füllt KeePassFerry sie nicht mehr automatisch aus, auch keine Einmalcodes. Du wählst den Eintrag in der Liste selbst aus; ein Hinweis darüber nennt beide Websites. Zusammengehörige Domains wie iCloud und Apple sind nicht betroffen.
- Die Liste am Feld lässt sich wieder mit der Tastatur bedienen (Pfeiltasten, Enter). Chrome und Edge ließen sie ab Version 158 den Fokus nicht mehr übernehmen.
- Setup: Die letzte Seite bietet nur noch bei einer Erstinstallation an, die Erweiterung in deinen Browsern hinzuzufügen. Bei einem Update entfällt das, weil die Erweiterung schon da ist (die normale oder die Prerelease).
- Bei Anmeldungen, die in eine andere Seite eingebettet sind, öffnet sich die Liste jetzt direkt am Feld und nur so hoch wie nötig, statt mitten auf der Seite.
- Nach dem Abbrechen einer Passkey-Anmeldung werden die Symbole in den Anmeldefeldern aktualisiert. Bei PayPal fehlte das im Benutzerfeld, bis man den Tab gewechselt hat.
- Anmeldeformulare mit einem weiteren Textfeld vor dem Benutzernamen (z. B. einer Auswahlliste auf eltern.kitaplus.de): Der Benutzername kommt jetzt in das erkannte Benutzerfeld. Bisher wurde nur das Passwort ausgefüllt.
- Anmeldung bei der Lernplattform ANTON (anton.app): Das Anmeldefeld ist dort ein bearbeitbarer Textbereich statt eines Eingabefelds. KeePassFerry zeigt dort jetzt sein Symbol und trägt den gewählten Eintrag ein: den Benutzernamen oder, bei Einträgen ohne Benutzernamen, das Passwort (Anmelde-Code).
- Mehrere Windows-Konten auf einem Computer: Wurde KeePassFerry in einem anderen Konto aktualisiert, während KeePass hier lief, arbeitet KeePass bis zum Neustart mit der alten Version weiter. Die Erweiterung erkennt das jetzt, zeigt einen Hinweis mit dem orangen Punkt und bietet „KeePass neu starten“ an. KeePass fragt vorher nach ungespeicherten Änderungen. Das gilt für Updates, die nach dieser Version installiert werden.
- Nach einem solchen Update verbindet sich der Browser wieder, sobald KeePass neu gestartet wurde. Bisher meldete die Erweiterung „KeePass läuft nicht“, bis man den Browser neu startete.

## 1.0.53 – 18.12.2026

- Plugin-Updates kommen jetzt aus der Erweiterung (#72): Sie weiß, welche Plugin-Version sie braucht, meldet das im Popup und lässt das Plugin bei „Jetzt aktualisieren“ genau diese Version laden. Das Plugin prüft wie bisher Signatur, Prüfsumme und Version und installiert nie eine ältere. KeePass selbst meldet keine Plugin-Updates mehr, und das Plugin sucht nicht mehr im Hintergrund danach; „Jetzt suchen“ in den KeePass-Optionen bleibt. Ältere Plugins aktualisieren sich wie bisher; findet ihr eigenes Update noch nichts, lädt der Browser das passende Setup.
- Neue Nutzer: Die Willkommensseite lädt das Plugin, das zur Erweiterung passt, auch bei „KeePassFerry Prerelease“. Fehlt das Plugin in KeePass, zeigt das Popup den Knopf „Plugin installieren“, der die Willkommensseite öffnet. Auch Firefox meldet jetzt ein fehlendes Plugin statt „KeePass läuft nicht“.
- KeePass-Optionen, Reiter „Updates“: Die Option für Tester heißt jetzt „Erweiterung „KeePassFerry Prerelease“ verwenden“ und legt nur noch fest, welche Erweiterung sich verbindet. Eine vorhandene Einstellung bleibt erhalten.
- Passwortgenerator: Es gibt jetzt zwei Profile, „Empfohlen“ (20 Zeichen mit Groß- und Kleinbuchstaben, Ziffern und gängigen Sonderzeichen, kürzer, wenn das Passwortfeld weniger annimmt) und „Manuell“ mit Länge, Zeichenarten, Ausschluss ähnlich aussehender und Ausschluss bestimmter Zeichen. Deine Einstellungen bleiben im Browser. „Passend für …“ für Websites mit bekannten Passwortregeln bleibt.
- Passwortgenerator: KeePassFerry liest und ändert die Generator-Profile von KeePass nicht mehr. Seit KeePass 2.62 führte eine Änderung des Profils für neue Einträge aus dem Browser (1.0.52) dazu, dass KeePass beim nächsten Start die Passwortgenerator-Profile als deaktiviert meldete. Eigene KeePass-Profile, zum Beispiel mit einem Muster, stehen im Generator von KeePass zur Verfügung.
- Der Generator im Popup lässt sich auch verwenden, wenn KeePass gesperrt ist oder nicht läuft.

## 1.0.52 – 18.12.2026

- Prerelease-Erweiterung: Sie hat jetzt dasselbe Symbol wie die normale. Auf dem orangen Symbol waren der orange Punkt für Hinweise und das orange Symbol für „etwas zu speichern“ kaum zu erkennen. Unterscheiden kannst du beide am Text beim Überfahren des Symbols und am Schild „Prerelease“ im Popup; die pausierte zeigt „OFF“.
- Weniger Update-Hinweise (#72): Das Plugin behält seine Version, wenn sich nur die Erweiterung geändert hat; KeePass meldet dann kein Update. Ein neues Plugin meldet KeePass erst, wenn die passende Erweiterung in den Stores verfügbar ist.
- Passkeys, wenn die normale und die Prerelease-Erweiterung installiert sind: Neben dem Fenster von KeePassFerry öffnet sich nicht mehr gleichzeitig das von Windows. Die pausierte Erweiterung gibt die Anfrage jetzt an die andere weiter; der Browser erhält sie nur, wenn du „Anderes Gerät verwenden“ wählst oder keine der beiden mit KeePass verbunden ist.
- Zwei-Faktor-Schlüssel speichern oder eine Markierung bzw. ein Feld zu einem Eintrag hinzufügen, während die Datenbank gesperrt ist: Das Fenster zeigt jetzt „KeePass ist gesperrt“ mit dem Knopf „Entsperren“ wie das normale Popup. Nach dem Entsperren öffnet es sich wieder, falls es zuging, und zeigt die passenden Einträge. Vorher stand dort „Kein passender Eintrag gefunden“, und ein neuer Eintrag war vorausgewählt. Ist ein Zwei-Faktor-Schlüssel schon gespeichert, sagt das Fenster das jetzt.
- Popup: Hinweise, zum Beispiel auf ein Plugin-Update, verdrängen nicht mehr die Ansicht darunter. „Entsperren“, „KeePass starten“, der Prüfcode beim Koppeln und „Erneut verbinden“ bleiben sichtbar. „Entsperren“ bleibt auch, wenn das Popup ungespeicherte Änderungen meldet. Läuft KeePass nicht, sagt der Update-Hinweis, dass du aktualisieren kannst, sobald KeePass verbunden ist.
- Symbol in der Leiste: Ein Hinweis wie ein Plugin-Update erscheint jetzt als oranger Punkt oben rechts, bis er erledigt ist. Das Symbol hat immer nur einen Zusatz: Ist KeePass gesperrt oder läuft es nicht, siehst du nur das Schloss oder „OFF“; der Punkt kommt nach dem Entsperren wieder. Bisher wurde das ganze Symbol orange, beim Öffnen des Popups normal und beim Schließen wieder orange. Ein ganz oranges Symbol heißt jetzt immer: In diesem Tab gibt es etwas zu speichern.
- Passwortgenerator: Regeln, die eine Website direkt am Passwortfeld angibt (`passwordrules`), werden zusätzlich zu den bekannten Regeln für Websites beachtet; das passende Profil „Passend für …“ ist dann vorausgewählt.
- Passwortgenerator: Das KeePass-Profil „Automatisch generierte Passwörter für neue Einträge“ steht in der Liste, mit denselben Optionen wie in KeePass: Länge, Groß- und Kleinbuchstaben, Ziffern, Minus, Unterstrich, Leerzeichen, Sonderzeichen, Klammern, Lateinisch-1 und zusätzliche Zeichen, dazu unter „Erweitert“ jedes Zeichen höchstens einmal, ähnlich aussehende und angegebene Zeichen ausschließen. Es ist dasselbe Profil wie in KeePass: Änderungen gelten auch dort, für das Passwort neuer Einträge. Es ist vorausgewählt, solange du kein anderes wählst; bisher war es das erste Profil aus KeePass, oft „Hex-Schlüssel - 40 Bit“, das viele Websites ablehnen. Ist das Passwort länger, als das Passwortfeld der Website erlaubt, steht ein Hinweis dabei.
- Zwei-Faktor-Schlüssel einrichten: Der Code eines anderen Kontos wird nicht mehr in das Bestätigungsfeld eingetragen, wenn der QR-Code direkt nach einer Passwortabfrage erscheint. Wird der QR-Code erst später erkannt, verschwindet ein automatisch eingetragener Code wieder.
- Einmalcodes: Das Codefeld in Kundenportalen auf Basis von WHMCS (bei vielen Hostern im Einsatz, zum Beispiel United Hoster) wird erkannt. Das Feld selbst hat dort keine Beschriftung, nur das Formular nennt die Zwei-Faktor-Abfrage.
- Mehrere Konten auf einer Website: Nach dem Speichern eines neuen Kontos nehmen Passwortabfragen und Einmalcodes in diesem Tab den neuen Eintrag statt des dort vorher ausgefüllten.
- Anmeldefenster des Browsers (HTTP-Anmeldung, z. B. Router): Mit der Option, bei genau einem Treffer ohne Rückfrage anzumelden, macht KeePassFerry das nur noch für die Seite, die du aufgerufen hast (und deinen Proxy). Verlangt ein eingebetteter Inhalt eines fremden Servers eine Anmeldung, erscheint das Fenster mit dem Eintrag, und du entscheidest.
- Passkeys: Das Plugin gibt den privaten Schlüssel eines Passkeys nie als Feldwert an den Browser, auch nicht, wenn ein Formularfeld, ein Platzhalter oder eine Referenz in einem Eintrag darauf verweist. Das Anmelden mit Passkeys funktioniert wie bisher.
- Passwort ändern: KeePassFerry füllt Felder, die die Website als „neues Passwort“ kennzeichnet (`autocomplete="new-password"`), nicht mehr von selbst aus, wie Bitwarden. Bisher konnte dort das alte Passwort landen. Ein Klick auf den Eintrag füllt sie weiterhin, und das neue Passwort wird wie bisher zum Aktualisieren angeboten.
- Plugin-Update („Jetzt aktualisieren“ in der Erweiterung, „Jetzt suchen“ in KeePass): Das Setup öffnet sich jetzt sichtbar und führt dich durch die Installation, statt von allein durchzulaufen. Bevor es KeePass schließt, fragt es nach, und bis zum Installieren kannst du jederzeit abbrechen. Es verhält sich immer gleich, egal wie du es startest. Das gilt für Updates, die ab Version 1.0.52 gestartet werden.
- KeePass-Optionen: neuer Reiter „Updates“. Die Erweiterung „KeePassFerry Prerelease“ für Tester ist dort für Edge und Chrome verlinkt; „Auch Vorabversionen anbieten“ öffnet keine Store-Seiten mehr von selbst.

## 1.0.51 – 15.12.2026

- „Dieses Feld zum Eintrag hinzufügen“ mit vorhandenen Feldern (#70): Das Bearbeiten-Fenster bietet unter „Wert aus“ die vorhandenen Stringfelder des Eintrags an, zum Beispiel „Postleitzahl“ für ein PLZ-Feld. Das Feld der Seite wird dann damit verknüpft, statt ein zweites Feld anzulegen. Ist das Feld schon einem Feld der Seite zugeordnet (etwa unter einer alten ID), wird die Zuordnung auf das neue umgehängt. Das Formular des Felds öffnet sich gleich; ein gleichnamiges Stringfeld ist unter „Wert aus“ schon vorgeschlagen, sein Inhalt aus KeePass bleibt, bis du ihn änderst. Der Eintrag ändert sich erst mit „Übernehmen“; X nimmt das Hinzufügen zurück. Wie „Wert aus“ im Reiter KeePassFerry in KeePass.
- Stringfelder lassen sich im Bearbeiten-Fenster umbenennen: Stift → „Name in KeePass“. Felder der Seite, die ihren Wert daraus holen, funktionieren unter dem neuen Namen weiter. Stringfelder, die einem Feld der Seite zugeordnet sind, tragen das Abzeichen „Verknüpft“; über den Stift lässt sich die Verknüpfung wieder lösen (der Wert bleibt). Wird ein Stringfeld gelöscht, verschwinden auch die Felder der Seite, die ihren Wert daraus geholt haben.
- Zugriff pro Gruppe und pro Eintrag (#71): Gruppe oder Eintrag bearbeiten → Reiter KeePassFerry → „Zugriff durch KeePassFerry zulassen“. Wird der Zugriff für eine Gruppe verweigert, gilt das für alle untergeordneten Gruppen und Einträge; deren eigene Einstellungen bleiben erhalten und werden wieder wirksam, sobald der Zugriff für die Gruppe zugelassen ist. Das ersetzt die Freigabe genau einer Gruppe; Datenbanken mit freigegebener Gruppe werden einmalig so umgestellt, dass der Browser dieselben Einträge sieht wie vorher (wie KeePassXC: „Hide entries from browser extension“).
- Weniger Last in jedem Tab: Der Teil von KeePassFerry, der in jeder Seite und jedem Frame läuft, ist jetzt etwa 150 KB statt 770 KB groß. Die Liste der Domain-Endungen (Public Suffix List) und die Listen je Website (Passwortregeln, Adressen zum Passwortändern) bleiben im Hintergrund der Erweiterung, der jeder Seite beim Verbinden ihre Domain mitteilt. Das Seitenskript wird außerdem verkleinert ausgeliefert. Auf langsameren PCs waren Seiten mit KeePassFerry bisher spürbar später fertig geladen (#70).
- Setup: startet in der Windows-Sprache, wenn sie Deutsch ist, sonst auf Englisch (#74). Seit 1.0.48 startete es bei anderen Sprachen auf Deutsch, weil es sich ohne Eintrag unter „Installierte Apps“ die Sprache der letzten Installation nicht mehr merkt.
- Vorabversionen für Tester (#72): KeePass-Optionen → „Auch Vorabversionen anbieten“. Dann bietet KeePass neue Versionen schon ein paar Tage vor dem Release an, und KeePassFerry öffnet die Store-Seite der Erweiterung „KeePassFerry Prerelease“ (Edge, Chrome). Die normale Erweiterung pausiert solange; Häkchen entfernen schaltet zurück. Normale Nutzer bekommen nur Releases, und die kommen ab jetzt seltener (wie KeePassXC: „Include beta releases when checking for updates“).
- Diagnoseprotokoll: je Seite und Frame eine Zeile „seiten-last“, wie oft und wie lange KeePassFerry Felder gesucht, Zwei-Faktor-Einrichtungen geprüft und Seitenänderungen bearbeitet hat.

## 1.0.50 – 13.12.2026

- Weniger Last im Browser: Die Erkennung von Zwei-Faktor-QR-Codes kopiert keine Bilder mehr im Tab und liest nicht mehr bei jeder Änderung den ganzen Quelltext der Seite. Quadratische Bilder gehen je einmal als Adresse an den Hintergrund; der dekodiert nur solche, die schwarz-weiß wie ein QR-Code sind – Fotos, Vorschau- und Produktbilder fallen vorher heraus. Bildschirmfotos des Tabs und die Suche im ganzen Quelltext gibt es nur noch auf Seiten mit Codefeld, denn eine Zwei-Faktor-Einrichtung fragt fast immer nach einem Bestätigungscode. Geprüft wird höchstens alle zwei Sekunden. Das alles kommt ohne Seitentext aus und funktioniert so in jeder Sprache. Ein `otpauth`-Link wird weiter auf jeder Seite erkannt.
- Neuer Eintrag im Kontextmenü „QR-Code als Zwei-Faktor-Schlüssel übernehmen“: Rechtsklick auf den QR-Code (oder irgendwo auf die Seite) liest ihn auf Wunsch, auch auf Seiten, die die Automatik nicht erkennt. KeePassFerry liest das angeklickte Bild, sonst den sichtbaren Tab, und bietet den Schlüssel dann wie gewohnt an. Findet sich kein QR-Code oder ist der Schlüssel schon gespeichert, sagt eine Benachrichtigung das.
- Neuer Tipp unter „Neuigkeiten und Tipps“: Das KeePass-Plugin KeeLiveSync gleicht eine gemeinsam genutzte Datenbank (z. B. in OneDrive) live ab. Erscheint nur, wenn KeeLiveSync fehlt.

## 1.0.49 – 12.12.2026

- Speichern: Ein über das Auge sichtbar gemachtes Passwort zählt weiter als Passwort, nicht als Benutzername; ebenso ein Textfeld mit `autocomplete="new-password"` oder `"current-password"`. Bisher landete z. B. im zweiten Schritt der Telekom-Registrierung das Passwort in beiden Feldern, und die E-Mail-Adresse aus dem ersten Schritt fehlte.
- Speichern: Von mehreren verschiedenen Passwörtern (z. B. Passwort und Sicherheitsantwort oder altes und neues Passwort) wird nur eines übernommen, wie bei KeePassXC: das, das KeePassFerry nicht selbst eingetragen hat, sonst das erste. Ein Feld mit dem Passwort als Wert wird nie als Benutzername genommen.
- Speichern: Ein Knopf ohne Beschriftung mit „password“ in ID oder Klasse (Auge) gilt nicht mehr als Absende-Knopf; ein Klick darauf bietet nicht mehr das Speichern an.
- Bearbeiten-Fenster: Alle Adressen eines Eintrags lassen sich bearbeiten – die Hauptadresse und weitere Adressen (gespeichert als `KP2A_URL_n`, wie sie KeePassXC und Keepass2Android lesen), jede einzeln entfernbar. „Seite hinzufügen“ legt ein Feld an, vorbelegt mit der Adresse des Tabs (nur Schema, Host und Port; leer, wenn die Seite schon im Eintrag steht), und zeigt den Phishing-Hinweis, wenn sie zu einer anderen Website gehört – nicht gewünscht, einfach löschen. Ohne Hauptadresse wird die Seite die Hauptadresse.
- Popup: Die Zeile „Adresse passt nicht zum Eintrag“ mit „Adresse hinzufügen und ausfüllen“ unter Suchtreffern entfällt; die Seite fügst du jetzt im Bearbeiten-Fenster hinzu, auch auf Seiten ohne Anmeldeformular. Das Plugin bietet `AddEntryUrl` nicht mehr an.
- Setup: funktioniert auch, wenn KeePass in einem anderen Windows-Konto geöffnet ist (z. B. ein zweiter Benutzer am selben PC). Das Setup schließt nur das KeePass des gewählten Ordners im eigenen Konto, mit einer gezielten Beenden-Nachricht statt `-exit-all`; ein portables KeePass aus einem anderen Ordner bleibt offen. Bisher schloss der Restart Manager gar nichts, sobald ein KeePass in einem anderen Konto lief, und die Plugin-Dateien blieben gesperrt. Dort noch benutzte Dateien werden in `*.old` umbenannt und ersetzt; jenes KeePass arbeitet bis zum nächsten Start mit der alten Version weiter, das nächste Setup löscht die `*.old`-Dateien. Die Seite „KeePass ist geöffnet“ bietet jetzt auch an, KeePass offen zu lassen (die neue Version gilt dann ab dem nächsten Start).
- Verbindungsstatus: Ist die Erweiterung entpackt geladen (z. B. die ZIP von GitHub) und in KeePass nicht zugelassen, sagen Popup, Willkommensseite und Einstellungen das jetzt und nennen die Lösung. Bisher stand dort „KeePass läuft nicht“ oder „KeePassFerry-Plugin nicht gefunden“. Popup und Willkommensseite melden jetzt auch ein fehlendes Plugin.
- Speichern: Bei gesperrtem KeePass abgeschickte Zugangsdaten werden nach dem Entsperren mit deinen Einträgen verglichen und erst dann zum Speichern oder Aktualisieren angeboten. Bisher kam „Zugangsdaten in KeePass speichern?“ auch für schon gespeicherte Passwörter. Nach einer Anmeldung mit Passkey wird das Passwort im selben Formular nicht mehr angeboten.
- Mehrere Datenbanken mit KeeLiveSync (ab 0.6.2): Passkeys, Anmeldefenster des Browsers und der Speichern-Hinweis warten, bis KeeLiveSync alle Datenbanken geöffnet hat. Sind die Zugangsdaten beim Klick auf „Speichern“ doch schon in KeePass, sagt KeePassFerry das, statt einen zweiten Eintrag anzulegen.
- Entsperren aus dem Browser: KeePassFerry entsperrt den aktiven Tab in KeePass, wenn er gesperrt ist, sonst den ersten gesperrten. Bisher nahm es immer den ersten.
- Popup: Die Liste der Datenbanken unten links zeigt, welche entsperrt und welche gesperrt sind, statt welcher Tab in KeePass aktiv ist. Ein Klick auf „gesperrt“ entsperrt diese Datenbank, „Arbeitsbereich sperren“ sperrt alle.
- Eine offene Datenbank ist im Browser auch nutzbar, wenn in KeePass ein gesperrter Tab vorne ist. Bisher fragte KeePass dann nach dem Schlüssel der gesperrten.

## 1.0.48 – 05.12.2026

- Setup: kein Eintrag mehr unter „Installierte Apps“ und kein Deinstallationsprogramm, wie bei KeeLiveSync; den Eintrag früherer Versionen entfernt das Update. Entfernen: bei geschlossenem KeePass den Ordner `Plugins\KeePassFerry` löschen. Die Ordnerseite zeigt den genauen Zielordner und schlägt zuerst den Ordner eines laufenden KeePass vor; keine Lizenzseite mehr.
- Setup: gleiches Aussehen wie das Setup von KeeLiveSync – Startseite mit Logo statt „Bereit zur Installation“, die Ordnerwahl installiert, Texte im Du und auf KeePass bezogen, normale Fenstergröße; die Abschlussseite behält den Hinweis zum sechsstelligen Code.
- Passkey-Fenster: höchstens etwa 560 px hoch; die Eintragsliste zeigt vier bis fünf Einträge und scrollt.
- KeePass-Optionen: die Option „Datenbank automatisch speichern, wenn KeePassFerry etwas ändert“ entfällt; KeePassFerry speichert immer (sie war standardmäßig an, und Sync-Plugins wie KeeLiveSync übernehmen nur gespeicherte Änderungen). Der Abschnitt heißt jetzt „Neue Einträge“.
- Setup: ein laufendes KeePass wird jetzt auch bei der ersten Installation erkannt und geschlossen (bisher nur beim Update, weil der Restart Manager nur Dateien prüft, die ersetzt werden); die Seite sagt „KeePass ist geöffnet“.
- Release: nur noch ein Setup, `KeePassFerry-Setup.exe`; die zweite Kopie mit Versionsnummer im Namen entfällt. Die signierte `SHA256SUMS.txt` nennt die Version weiterhin, daher funktioniert das Update auch in älteren Plugin-Versionen.
- Plugin: automatische Update-Prüfung, in den Optionen abschaltbar (Allgemein → Updates), wie bei KeeLiveSync. KeePassFerry sucht beim Start und einmal täglich; eine neue Version meldet es einmal als Windows-Benachrichtigung und danach im Menü als „KeePassFerry → Auf Version … aktualisieren“. „Jetzt suchen“ ist vom unteren Rand der Optionen in diesen Abschnitt gewandert; der Menüpunkt „KeePassFerry → Nach Updates suchen“ entfällt, das Menü zeigt „Auf Version … aktualisieren“ nur, solange eine neue Version bereitsteht.
- Anmeldeformulare ohne Passwortfeld, deren einziges Feld wie eine Anmeldung aussieht (z. B. das E-Mail-Feld der
  Microsoft-Anmeldung, das Microsoft manchmal ohne `autocomplete` ausliefert), bekommen jetzt das Feldsymbol und die
  Liste – nach derselben Regel wie „In die Seite eintragen“ beim Benutzernamen im Popup. Solche Formulare werden nur per Klick gefüllt,
  nicht automatisch, damit z. B. ein Newsletter-Feld nie von selbst gefüllt wird; ein Anmeldeformular auf derselben
  Seite hat Vorrang.

## 1.0.47 – 04.12.2026

- Die Datenleck-Prüfung (Have I Been Pwned) ändert die Datenbank nicht mehr allein durch das Prüfen. Bisher schrieb
  jede Prüfung einen Zeitstempel in jeden geprüften Eintrag und speicherte die Datenbank, bei einer geteilten
  Datenbank jedes Windows-Konto für sich, sodass beim Synchronisieren Änderungen erschienen, die niemand gemacht hatte.
  Jetzt wird wie beim Plugin HIBP Offline Check nur der Status in den Eintrag geschrieben (dasselbe Feld) und nur,
  wenn er sich ändert; das Änderungsdatum bleibt. Welche Stände der Einträge geprüft sind, steht in der
  KeePass-Konfiguration dieses Windows-Kontos; so werden auch Änderungen vom Handy oder einem anderen PC geprüft, deren
  Datum älter als die letzte Prüfung ist. Geprüft wird nur noch aus Anlass: Datenbank geöffnet oder gespeichert (auch nach dem
  Zusammenführen von außen), Eintrag in KeePass gespeichert oder Prüfung eingeschaltet, dabei alle 30 Tage komplett.
  Kein Zeitgeber im Hintergrund mehr. Die alten Zeitstempel (KeePassFerry.HibpChecked/HibpLeakedAt) werden beim
  Öffnen und Speichern aus den Einträgen und ihrer Chronik entfernt, ohne neues Änderungsdatum und ohne
  Chronik-Kopie, auch wenn eine Fassung von einem Gerät mit älterer Version sie zurückbringt.
- Datenleck-Prüfung pro Eintrag: ein Schalter in der Datenleck-Zeile des aufgeklappten Eintrags im Popup und ein
  Häkchen im Reiter KeePassFerry des Eintrags nehmen einen Eintrag aus (z. B. ein Testkonto), gespeichert als
  „Excluded“ wie bei HIBP Offline Check, dessen Ausnahmen KeePassFerry jetzt ebenfalls beachtet. Schalter wieder an
  hebt die Ausnahme auf. Benötigt das Plugin dieser Version.
- KeePass-Optionen: Die Datenbankliste der Datenleck-Prüfung steht eingerückt unter ihrem Häkchen und ist ausgegraut,
  solange die Prüfung aus ist; sie gilt für dieses Windows-Konto.
- Eintrag bearbeiten: Ein gespeicherter Zwei-Faktor-Schlüssel (TOTP) oder Passkey lässt sich unter „Im Eintrag“
  löschen, der Zwei-Faktor-Schlüssel mit dem Stift bearbeiten (zeigt seinen otpauth-Link; neuen einfügen oder
  QR-Code). Nur, wenn die Datenbank eine Chronik führt (KeePass: Datenbankeinstellungen, Wartung), damit der bisherige
  Stand wiederherstellbar bleibt. Ein Eintrag hat höchstens einen Zwei-Faktor-Schlüssel; solange er einen hat, bietet
  „Hinzufügen“ die Art nicht mehr an. Benötigt das Plugin dieser Version.
- Eintrag bearbeiten: neues Feld „Website“ für die Adresse des Eintrags; weitere Adressen bleiben unverändert.
- Eintrag bearbeiten: Die Ansicht springt nach zwei Minuten Bearbeiten nicht mehr zur Liste zurück; die zwei Minuten
  gelten nur noch fürs Wiederöffnen des Popups.
- Zum Eintrag hinzufügen: Wiederherstellungscodes brauchen nur noch den Inhalt (Name und Schutz stehen fest). „Aus
  Zwischenablage einfügen“ gibt es nur noch bei Bild und Zwei-Faktor-Schlüssel und ist nur aktiv, wenn dort ein
  passendes Bild, ein QR-Code oder ein Schlüssel liegt (geprüft, sobald sich die Zwischenablage ändert).
  Zwei-Faktor-Schlüssel und Bild funktionieren gleich: einfügen, Datei auswählen oder Bild hineinziehen, dann
  „Hinzufügen“. Text kommt mit Strg+V oder über das Kontextmenü. Vorhandene Kommentare ändert der Stift; „Hinzufügen“
  bietet „Kommentare“ nur an, solange der Eintrag keine hat (wie in KeePass heißt das Feld jetzt überall
  „Kommentare“).
- Aufgeklappter Eintrag im Popup: nutzt die volle Breite, Abschnitte durch kurze Linien getrennt; Datenleck-Warnung
  als eine Zeile mit Schalter, Ablauf („Passwort abgelaufen“ / „läuft bald ab“) ebenfalls als eine Zeile, beide
  zusammen mit der Adresszeile in einem Block zwischen zwei Linien; „Adresse passt nicht zum Eintrag“ nur auf Seiten mit
  Anmeldeformular, als eine Zeile, deren Knopf vor dem Hinzufügen nachfragt; die Unterzeile zeigt Benutzer und Gruppe
  getrennt (die Wurzelgruppe entfällt).
- Popup: überall dieselbe Schrift und Größen (Felder, Beschriftungen, Kästchen, Tooltips, Hinweise, Auswahllisten).

## 1.0.46 – 03.12.2026

- #64: Eigene Felder eines Eintrags (z. B. Kundennummer, Postleitzahl) bekommen im Popup jetzt ebenfalls den Knopf
  „In die Seite eintragen“, sobald die Seite das zugehörige Feld zeigt – wie bisher Benutzername, Passwort und Code.
  Geschützte Werte und Platzhalter werden aufgelöst eingetragen.
- signin.ea.com (#63): Der Benutzername landete manchmal in einem unsichtbaren Köderfeld außerhalb des Bildschirms vor
  dem echten E-Mail-Feld, deshalb füllte die Auswahl des Eintrags in der Liste nichts Sichtbares aus. Felder außerhalb
  des Bildschirms oder ganz durchsichtig gelten bei der Wahl des Zielfelds nicht mehr als sichtbar (wie bei Bitwarden);
  sie bekommen nur noch einen Wert, wenn der Eintrag sie als Ziel gespeichert hat. Das Diagnoseprotokoll nennt jetzt,
  welche Felder ausgefüllt wurden (ohne Inhalt).
- Die Liste am Feldsymbol war manchmal leer: Seit 1.0.45 startete auf Seiten mit verstecktem Passwortfeld jeder Klick
  eine neue Suche, die die Liste kurz leerte. Neu gesucht wird jetzt nur, wenn ein Feld eines Anmeldeformulars
  tatsächlich ein- oder ausgeblendet wird (meldet der Browser), auch bei Formularen hinter einem „Anmelden“-Menü.
- Platzhalter werden wieder aufgelöst (#66), immer und ohne Einstellung, mit demselben Satz wie bei KeePassXC: Felder
  des Eintrags, Referenzen, `{TIMEOTP}`, Datum/Uhrzeit und Textumwandlungen (`{T-CONV}`, `{T-REPLACE-RX}`), z. B.
  `{TIMEOTP}` in einem Zusatzfeld für ein Codefeld oder einzelne Ziffern des Codes für getrennte Eingabefelder. Nicht
  aufgelöst wird, was einen Dialog öffnet (`{PICKCHARS}`), den Eintrag ändert (`{NEWPASSWORD}`, `{HMACOTP}`), ein
  Programm startet (`{CMD}`) oder lokale Pfade bzw. Umgebungsvariablen an Webseiten gäbe. Berichtigung: In 1.0.43 hieß
  es, KeePassXC löse nur Feldinhalte und Referenzen auf; es löst diesen Satz auf, und 1.0.43 hatte ihn gestrichen.
- Ausfüllen und Kopieren nehmen immer den berechneten Wert (auch Kontextmenü, Liste am Feldsymbol und Kopieren unter
  „Im Eintrag“), Bearbeiten und Speichern immer den gespeicherten Wert mit Platzhalter. Für ein aus Platzhaltern
  berechnetes Passwort (z. B. `geheim{TIMEOTP}`) bietet die Erweiterung kein „Aktualisieren“ an, weil sich der Code
  von selbst ändert. Im Popup tragen solche Felder „berechnet“; der Tooltip nennt den Platzhalter (nicht bei Passwörtern).
- Bearbeiten-Fenster eines vorhandenen Eintrags: oben nur noch Benutzername und Passwort, alle anderen Felder nur unten
  unter „Im Eintrag“ mit ihrem gespeicherten Wert. Mit „Dieses Feld zum Eintrag hinzufügen“ übernommene Felder stehen
  dort bis zum Speichern als neu bzw. geändert. Wird dort ein gespeichertes Feld entfernt, entfällt auch seine
  Zuordnung zum Feld der Seite. Braucht das Plugin dieser Version.

## 1.0.45 – 02.12.2026

- Anmeldeseiten, deren Passwortfeld schon im Formular steht, aber erst nach „Weiter“ erscheint (z. B. signin.ea.com):
  Das Benutzerfeld wird im ersten Schritt erkannt und ausgefüllt, das Passwort, sobald das Feld zu sehen ist (#63).
  Ein verstecktes Passwortfeld bekommt kein Passwort mehr von selbst, wie bei Bitwarden.
- Sicherheit (aus einem Review): Das Plugin prüft selbst, welche Erweiterung und welcher Browser den Native-Messaging-
  Host gestartet haben (aus Befehlszeile und Elternprozess des Hosts), unabhängig vom Host-Manifest unter
  %LOCALAPPDATA%. Verbinden darf nur KeePassFerry aus den Stores (und die Testversion, wenn zugelassen). Das
  Kopplungsfenster zeigt den Browser und warnt, wenn kein bekannter Browser den Host gestartet hat.
- Neue Kopplungen nur noch mit Festlegung auf den Prüfcode (Commit, sendet jede Erweiterung seit 1.0.14); bestehende
  Kopplungen sind nicht betroffen.
- Die Panels in Webseiten (Passwortgenerator, Liste am Feldsymbol) verbinden sich nur mit einem einmaligen Schlüssel,
  den das eigene Seitenskript von KeePassFerry für diesen Tab geholt hat, wie bei Bitwarden. Eine Website, die die
  Panel-Seite selbst einbettet, bekommt keine Daten. Für die ersten beiden Punkte ist das Plugin dieser Version nötig.
- Nach dem Entsperren blieb manchmal „KeePass ist gesperrt“ stehen: Direkt nach dem Öffnen konnte das Plugin die
  Datenbank noch nicht lesen, weil KeePass noch Einträge änderte. Das Plugin versucht es jetzt erneut, und die
  Erweiterung fragt kurz nach dem Öffnen oder wenn KeePass „nicht gesperrt“ meldet noch einmal nach.
- „KeePass starten“ im Popup stößt jetzt auch gleich das Entsperren an, sobald KeePass verbunden ist.

## 1.0.44 – 02.12.2026

- Suche im Popup: Ein Eintrag, der nicht zur aktuellen Seite passt, zeigt beide Adressen nebeneinander und bietet
  „Adresse hinzufügen und ausfüllen“ an (#61). Die Adresse der Seite (Schema, Host, Port) kommt als weitere URL in den
  Eintrag, der alte Stand bleibt in der Chronik, und die Anmeldung wird ausgefüllt. Das Passwort bekommt die Seite wie
  bisher erst, wenn der Eintrag zu ihrer Adresse passt. Braucht das Plugin dieser Version.
- Feldreferenzen (#62): Stammt das Passwort aus einem anderen Eintrag, sagt der Aktualisieren-Hinweis auf der Seite
  und im Popup, dass dieses Original geändert wird. Im Popup stehen Benutzername und Passwort dann mit „aus …“ und dem
  Titel des Originals. Braucht das Plugin dieser Version.
- Popup: Ein Eintrag für diese Website, der auch zum Suchbegriff passt, zeigte aufgeklappt keine Details. Behoben.

## 1.0.43 – 02.12.2026

- Seiten mit genau einem passenden Eintrag werden wieder automatisch ausgefüllt (#60). Seit 1.0.42 kommen die Treffer
  ohne Passwort, und die Prüfung, ob genug Felder des Formulars zum Eintrag passen, zählte das Passwortfeld nicht mehr
  mit. Der Eintrag wurde deshalb erst nach einem Klick auf das Feldsymbol ausgefüllt.
- Feldreferenzen wie `{REF:P@I:…}` (etwa aus „Eintrag duplizieren“ mit „Benutzernamen und Passwörter durch Referenzen
  ersetzen“) werden jetzt immer aufgelöst: Seiten bekommen Benutzername und Passwort des referenzierten Eintrags statt
  des Referenz-Texts (#62). Wie bei KeePassXC löst das Plugin nur Feldinhalte und Referenzen auf, nichts, was einen
  Dialog öffnet oder einen Eintrag ändert. Die Einstellung „Platzhalter“ (Datenbank-Einstellungen, Reiter KeePassFerry)
  entfällt.
- Wird ein neues Passwort in einen Eintrag gespeichert, dessen Passwort eine solche Referenz ist, ändert sich der
  referenzierte Eintrag, und die Referenz bleibt. Ein Benutzername, der eine Referenz ist, bleibt unverändert.
- Werte von einer Seite oder aus der Erweiterung dürfen keine Feldreferenz enthalten: Sonst könnte eine Seite z. B. den
  Benutzernamen `{REF:P@T:Bank}` speichern lassen und beim nächsten Mal das Passwort eines anderen Eintrags bekommen.
  Braucht das Plugin dieser Version.
- KeePassFerry-Optionen: Banner wie in den KeePass-Dialogen, Abschnitte mit Überschriften statt Rahmen, Höhe passend
  zum Inhalt, Hinweise in der Hinweisfarbe von Windows. Der Reiter KeePassFerry im Eintrags- und Gruppendialog hat
  denselben Hintergrund wie die übrigen KeePass-Reiter.

## 1.0.42 – 27.11.2026

- Testversionen: Jede Änderung auf `main`, die die Tests besteht, erscheint als Vorab-Release „Test build (main)“, mit
  Anleitung in `TESTING.md`. KeePass-Optionen, „Adressen und Browser“: „Testversion der Erweiterung zulassen“ lässt eine
  in Edge oder Chrome entpackt geladene Erweiterung verbinden (sie muss sich trotzdem koppeln). Braucht das neue Plugin.

- Neuer Eintrag aus der Zwei-Faktor-Auswahl oder aus „… zu Eintrag hinzufügen“: Schließt sich das Popup vor dem
  Speichern (z. B. beim Wechsel in ein anderes Fenster), führt ein Klick auf das Symbol in diesem Tab zurück in
  dasselbe Bearbeiten-Fenster mit allen Eingaben, und „Speichern“ legt den Eintrag an. Bisher stand dort „Eintrag
  bearbeiten“, und „Speichern“ tat nichts (#54).
- Schließt sich das Popup während der Auswahl eines Eintrags für einen Zwei-Faktor-Schlüssel oder eine Markierung,
  führt ein Klick auf das Symbol in diesem Tab dorthin zurück. Erhalten bleiben auch die gewählte Gruppe und alles
  unter „Hinzufügen“ (offen, Eingaben, Vorgemerktes, Entferntes), auch beim Bearbeiten eines vorhandenen Eintrags.
  „Abbrechen“ oder Speichern beendet das. Der Knopf im Popup heißt jetzt „Speichern …“, wie auf der Seite.
- Das Symbol in der Leiste bleibt hervorgehoben, solange noch etwas zu speichern ist: im aktuellen Tab mit „Jetzt
  nicht“ weggeklickte Zugangsdaten, ein gefundener Zwei-Faktor-Schlüssel oder ein noch nicht gespeicherter neuer
  Eintrag; in jedem Tab, wie die Suche, ein angefangenes Bearbeiten, das weder gespeichert noch abgebrochen wurde.
  Beim Wechsel des Tabs wird das Symbol jetzt neu bestimmt.
- Zwei-Faktor-Schlüssel funktionieren in KeePass selbst (#55): Beim Einrichten schreibt KeePassFerry den Schlüssel
  jetzt als `otp` (das lesen und schreiben KeePassXC, KeePassDX, Keepass2Android, KeePassium) und in KeePass' eigene
  Felder `TimeOtp-*`, damit funktionieren Strg+T, Strg+Umschalt+T und `{TIMEOTP}`. Beim Öffnen und vor dem Speichern
  einer Datenbank hält das Plugin beide gleich: Ein fehlendes Format wird ergänzt, und wurde der Schlüssel an einer
  Stelle geändert (z. B. am Handy), wird die andere nachgezogen. Welche geändert wurde, zeigt ein Merker am Eintrag,
  sonst die Chronik. Es wird nichts gelöscht, und jede Änderung behält den vorherigen Stand in der Chronik.
  Steam-Codes und Codes mit mehr als 8 Stellen bleiben nur in `otp`, weil KeePass sie nicht berechnen kann.
  Benötigt das Plugin dieser Version.
- Passwörter gehen nicht mehr vorab an Seiten (#56). Öffnet sich eine Seite, liefert KeePass die passenden Einträge
  jetzt ohne Passwörter und geschützte Werte; die Erweiterung holt sie erst beim Ausfüllen, Kopieren oder Anzeigen des
  gewählten Eintrags. Bisher lagen die Passwörter aller passenden Einträge im Speicher der Seite, solange sie offen
  war, auch wenn keiner davon benutzt wurde. Abrufen lassen sich so nur Einträge, die für diese Seite gefunden wurden.
  Die volle Wirkung braucht das Plugin dieser Version; mit einem älteren Plugin entfernt die Erweiterung die Werte
  gleich nach dem Empfang.
- Wird KeePass gesperrt, werden alle Datenbanken geschlossen oder wird KeePass beendet, verwirft die Erweiterung jetzt
  die für offene Seiten geholten Einträge samt Passwörtern, im Hintergrund und in allen Tabs. Bisher blieben sie im
  Arbeitsspeicher, bis die Seite verlassen wurde. Nach dem Entsperren suchen die Seiten neu (#56).
- Plugin: Ist KeePass auf das eingebaute Englisch eingestellt, ist das Plugin jetzt auch auf einem deutschen Windows
  englisch. Bisher galt dann die Windows-Sprache (#57).
- Zwei-Faktor-Einrichtung: Gibt es für die Website noch keinen Eintrag, legt „Neuer Eintrag für diese Seite“ einen an
  (Titel, Benutzername, Passwort, Gruppe) und speichert den Schlüssel in einem Schritt darin (#54). Passt kein
  Eintrag, ist das vorausgewählt.
- Ein Klick auf den KeePassFerry-Hinweis, ein Feldsymbol oder die Eintragsliste auf einer Seite schließt deren eigene
  Fenster (z. B. einen Dialog zur Zwei-Faktor-Einrichtung) nicht mehr als „Klick außerhalb“ (#53). Bisher landete der
  Einmalcode vom Feldsymbol in einem Dialog, der gerade zugegangen war.
- Ein in den Papierkorb verschobener Eintrag erscheint im Popup nicht mehr als zuletzt auf der Website benutzter
  Eintrag. Für in KeePass selbst gelöschte Einträge ist das Plugin dieser Version nötig.

- Popup: Mit „Jetzt nicht“ auf der Seite weggeklickte Zugangsdaten stehen jetzt oben im Popup als „Anmeldung … noch
  nicht gespeichert“ (bzw. „Neues Passwort für … noch nicht übernommen“) mit „Speichern“ bzw. „Aktualisieren“ und
  „Verwerfen“. Bisher wiesen nur das hervorgehobene Symbol in der Leiste und ein kurzes Pulsieren des „+“-Knopfs darauf
  hin. „Aktualisieren“ übernimmt das neue Passwort direkt, wie auf der Seite.
  Das Symbol in der Leiste bleibt hervorgehoben, bis die Zugangsdaten gespeichert, aktualisiert oder verworfen sind;
  das Öffnen des Popups allein setzt es nicht mehr zurück.

## 1.0.41 – 2026-11-20

- Der Speichern-Hinweis geht nicht mehr verloren, wenn eine Anmeldeseite auf eine andere Website weiterleitet, etwa
  bei einem eigenen Anmeldedienst (z. B. mvg.de → login.muenchen.de → mvg.de). Bis zwei Minuten nach dem Absenden
  erscheint er auch auf der Website, zu der der Tab zurückkehrt, und nennt die Website, auf der die Zugangsdaten
  eingegeben wurden.
- Formulare ohne Passwort- und Benutzerfeld, etwa für Zählerstände mit einer Kontakt-E-Mail, bekommen den Benutzernamen
  nicht mehr ins erste Textfeld eingetragen (#51).

## 1.0.40 – 2026-11-17

- Ein Browser wird nur noch mit KeePass gekoppelt, solange eine Datenbank entsperrt ist (Hinweis von CennoxX). Sind
  alle Datenbanken gesperrt, bietet KeePass zuerst das Entsperren an und zeigt danach den Prüfcode; bereits gekoppelte
  Browser verbinden sich wie bisher. Dafür ist das neue Plugin nötig.
- Nach einer abgelehnten Kopplung oder einem abgebrochenen Entsperren fragt die Erweiterung nicht mehr von selbst jede
  Minute erneut. Das Popup sagt, was passiert ist, und bietet „Erneut verbinden“ an; nach einer Ablehnung zeigt es,
  wie lange KeePass noch keine neue Kopplung dieses Browsers annimmt.
- Werte geschützter KeePass-Felder (z. B. eine PIN als geschütztes Stringfeld) sind im Popup wie das Passwort
  verdeckt und lassen sich mit dem Augen-Knopf anzeigen (#50). Dafür ist das neue Plugin nötig.
- Aus dem Browser geöffnete Eintrags- und Gruppendialoge bleiben nicht mehr über allem: Der Dialog „Bearbeiten“ im
  Reiter „Erweitert“ verschwindet nicht mehr dahinter, wodurch KeePass nicht mehr bedienbar war. Dafür ist das neue
  Plugin nötig.
- Setup und README verweisen auf KeePassFerry bei Firefox Add-ons (#34).
- Mehr Codefelder werden an ihrem Namen erkannt, z. B. `wpOATHToken` (Wikipedia), `app_otp` oder `pin1` (#49, danke an
  CennoxX). Allgemeine Namen wie `code` oder `pin` zählen weiter nur, wenn die Seite von Zwei-Faktor-Anmeldung spricht.

## 1.0.39 – 2026-11-15

- Einmalcodes in Einzelziffern-Kästchen werden wieder eingetragen, wenn die Seite jedes Kästchen einzeln einhüllt, wie
  es UI-Frameworks wie MUI tun (#48, Autodesk). Kästchen, die auf der Seite direkt aufeinander folgen, gelten jetzt
  als ein Codefeld, egal wie tief sie verschachtelt sind.

## 1.0.38 – 2026-11-15

- KeePass, Eintragsdialog, Reiter „KeePassFerry“ → „Formularfelder“ (#46): Ein Formularfeld bekommt seinen Wert jetzt
  aus dem Eintrag. „Wert aus“ wählt Benutzername, Passwort, ein vorhandenes oder ein neues Stringfeld (angelegt im
  Reiter „Erweitert“). Felder aus „Dieses Feld zum Eintrag hinzufügen …“ zeigen keinen leeren Wert mehr. Die Art des
  Felds ergibt sich aus dem DOM-Typ; Typ, Seite, DOM-Selektor und die Platzhalter-Option je Feld werden nicht mehr
  angezeigt (gespeicherte Werte bleiben, Platzhalter stellt man je Datenbank ein). Formularfelder, deren Stringfeld
  gelöscht wurde, sind markiert, und beim Speichern des Eintrags wird gefragt, ob sie entfernt werden sollen. Jede
  Zeile hat einen Tooltip. Dafür ist das neue Plugin nötig.
- Popup: Ein Stringfeld, das ein Formularfeld nutzt, steht nur noch einmal da, mit seinem Namen bei den Feldern zum
  Ausfüllen.
- Ein einem Eintrag zugeordnetes Feld wird jetzt auch in Formularen ohne Passwortfeld ausgefüllt (#47), nur in Feldern
  mit derselben ID oder demselben Namen. Die Positivliste unter „Formulare finden“ ist dafür nicht mehr nötig und
  entfällt; die Ausschlussliste bleibt.
- Einträge und Gruppen behalten die in KeePass gespeicherte Reihenfolge (#44): gleich gut passende Treffer einer
  Seite, die Suche im Popup (nach der Relevanz) und die Gruppenlisten. Die Änderung in 1.0.37 hatte noch nicht
  gewirkt. Dafür ist das neue Plugin nötig.
- Die deutschen Texte sagen „Stringfeld“ wie KeePass (bisher „Zeichenfolge“).

## 1.0.37 – 2026-11-14

- Sicherheit: Der Passkey-Dialog auf der Seite nimmt nur noch echte Eingaben an. Bisher konnte ein Skript der Seite
  den vorausgewählten Passkey mit einem künstlichen Enter bestätigen (privat gemeldet, GHSA-3v3v-566f-2q4x). Klicks,
  Doppelklick und Escape werden genauso geprüft.
- Passkeys: Ein neuer Eintrag für einen Passkey fragt jetzt wie eine neue Anmeldung nach der Gruppe, in einem
  aufklappbaren Gruppenbaum mit der zuletzt benutzten Gruppe vorausgewählt (keine Frage bei „Gruppe merken“). Passkeys
  werden nur noch in der für den Browser freigegebenen Gruppe gesucht und angelegt. Dafür ist das neue Plugin nötig.
- Gleich gut passende Einträge behalten ihre Reihenfolge aus KeePass, statt nach Titel sortiert zu werden (#44). Dafür
  ist das neue Plugin nötig.
- Diagnoseprotokoll: Passkey-Anfragen und ihr Ergebnis.

## 1.0.36 – 2026-11-13

- Beim Aktualisieren eines Eintrags bleibt sein Symbol erhalten (#43). Ein selbst gewähltes Symbol oder das beim
  Anlegen gesetzte bleibt. Das Website-Symbol bekommen nur Einträge mit dem Standard-Schlüssel, und nur von ihrer
  eigenen Website; bisher konnte ein Eintrag das Symbol der gerade offenen Seite bekommen. Das gilt für das
  Bearbeiten-Fenster, „Dieses Feld zum Eintrag hinzufügen …“ und „Aktualisieren“ im Hinweis „Neues Passwort erkannt“.
  Dafür ist das neue Plugin nötig. In Chrome und Edge kann „Aktualisieren“ im Hinweis reine SVG-Website-Symbole nicht
  verwenden, das Bearbeiten-Fenster schon.
- Automatisches Ausfüllen scheitert nicht mehr an Formularen mit versteckten Feldern (#45): Nicht sichtbare Felder
  zählen nicht mehr mit, wenn geprüft wird, ob ein Formular gut genug zu einem Eintrag passt.

## 1.0.35 – 2026-11-13

- Zusätzliche Adressen eines Eintrags stehen jetzt in Zeichenfolgenfeldern des Eintrags, wie bei anderen
  KeePass-Programmen (#41): `KP2A_URL_1`, `KP2A_URL_2` … (Keepass2Android, KeePassXC). Sie sind im Reiter „Erweitert“
  des Eintrags und für diese Programme sichtbar. Gelesen werden auch `KP2A_URL` und Felder, deren Name mit `URL`
  beginnt (KeePassNatMsg, z. B. `URL2`); Datenbanken, die mit diesen Programmen genutzt werden, funktionieren ohne
  erneutes Eintragen. Vorhandene zusätzliche Adressen gelten weiter und ziehen in die Felder um, sobald der Eintrag das
  nächste Mal über KeePassFerry gespeichert wird. Gesperrte Adressen und Muster (RegEx) bleiben in den
  KeePassFerry-Einstellungen des Eintrags. Braucht das neue Plugin.
- Automatische Tests für das KeePass-Plugin, den Host und den verschlüsselten Kanal, bei jedem Push, Pull Request und
  Release (#36): Kryptografie gegen veröffentlichte Testvektoren, Handshake und Kopplung über eine echte Pipe, Abweisen
  manipulierter, wiederholter und fehlerhafter Nachrichten, Passkey-Daten und -Signaturen sowie der Kanal-Client der
  Erweiterung gegen das Plugin. Einzelheiten und was nicht abgedeckt ist: `tests/README.md`. Für Nutzer ändert sich nichts.
- „Neues Passwort erkannt“: „Aktualisieren“ speichert jetzt sofort, ohne das Bearbeiten-Fenster zu öffnen. Geändert wird
  nur das Passwort des Eintrags; Titel, Benutzername, Adressen und übrige Felder bleiben, das alte Passwort steht weiter
  in der Chronik des Eintrags. Die Hauptadresse eines Eintrags wird nicht mehr durch die Seite ersetzt, auf der das
  Passwort geändert wurde.
- Die Hinweise zum Speichern und Aktualisieren erscheinen auch auf Hosts ohne Domain-Endung (z. B. `localhost`).
- Liste am Feld: Benutzername, Passwort oder ein Feld werden jetzt im Hintergrund kopiert wie der Einmalcode. Vorher kam
  der Wert manchmal nicht in der Zwischenablage an, weil sich die Liste vorher schloss.

## 1.0.34 – 2026-11-12

- KeePass, Eintragsdialog, Reiter „KeePassFerry“ → „URLs“: Die Wahl Domain / Hostname / Exakt für diesen Eintrag ist
  wieder da (#39). Eine Ausnahme für die Domain in den KeePassFerry-Optionen geht weiter vor. Braucht das neue Plugin.

## 1.0.33 – 2026-11-11

- Popup: Der Tooltip am Knopf „Website“ zeigt die Adresse des Eintrags in einer eigenen Zeile: die Domain ganz, den Pfad
  (bei Überlänge gekürzt), Parameter nur angedeutet als „?…“ (#33).
- „Internationale Domains lesbar anzeigen“: Bei eingeschalteter Option steht die xn--Schreibweise nicht mehr neben der
  lesbaren, weder in Tooltips noch in den Listen; auch der Pfad wird lesbar gezeigt (#33).
- Einstellungen: Die Version steht neben dem Namen (#38).

## 1.0.32 – 2026-11-10

- Firefox: eigener Build mit der festen Add-on-ID keepassferry@keepassferry (ab Firefox 128). Bisher scheiterte die
  Kopplung, weil Firefox Benachrichtigungen mit der Option requireInteraction ablehnt; der Kopplungscode erschien nicht
  und die Verbindung wurde pausiert (Issue #34). Das KeePassFerry-Plugin registriert den Host schon für diese ID, ein
  Plugin-Update ist nicht nötig.
- Bau- und Testwerkzeuge aktualisiert, unbenutzte Paket- und Testpakete entfernt (etwa 1.100 → 400 Pakete);
  `npm audit` meldet nichts mehr (#35, #37). Die bisherigen Meldungen betrafen nur Bau-/Testwerkzeuge, nicht die
  ausgelieferte Erweiterung.
- Seiten melden keine Fehler mehr, nachdem die Erweiterung neu geladen, deaktiviert oder aktualisiert wurde; eine
  geschlossene Verbindung wird nur noch als Info protokolliert.
- Bearbeiten-Fenster: Einträge ohne Passwort zeigen wieder leere Felder für Benutzername und Passwort.
- Option „Internationale Domains lesbar anzeigen“ (standardmäßig aus, #33): zeigt z. B. `xn--e1afmkfd.xn--p1ai` als
  `пример.рф` in der Feldliste und im Popup; die echte Schreibweise steht immer im Tooltip, ausgefüllt wird weiter nur
  auf der gespeicherten Adresse.

## 1.0.31 – 2026-11-09

- Das Diagnoseprotokoll liegt jetzt nicht mehr im oft mit der Cloud synchronisierten Dokumente-Ordner, sondern unter %LOCALAPPDATA%\KeePassFerry (Issue #31).
  Ein vorhandenes Protokoll am alten Ort bleibt dort liegen und kann gelöscht werden.
- Einstellungen: „Protokollordner öffnen“ zeigt den Ordner im Explorer.
- Public Suffix List und Liste zusammengehöriger Websites aktualisiert.

## 1.0.30 – 2026-11-08

- Das Symbol in der Leiste und die Feldsymbole unterscheiden „gesperrt“ (Schloss), „keine Datenbank geladen“ (Strich) und
  „KeePass läuft nicht“ (OFF, kein Feldsymbol).
- Das Symbol in der Leiste öffnet immer das Popup. Es bietet „Entsperren“, „KeePass öffnen“ oder, wenn KeePass nicht läuft, „KeePass starten“.
- Die Erweiterung merkt sich die zuletzt benutzte Datenbank nicht mehr selbst; der gespeicherte Pfad wird beim Update entfernt (Issue #30).
  Ob eine Datei gemerkt wird, entscheidet KeePass.
- Aus dem Bild geschobene Formulare (z. B. left: -9999px) zählen bei der Wahl des Anmeldeformulars nicht mehr (Zalando).
- KeePass bleibt vorne, wenn es ohne Datenbank geöffnet wird, und sein Schließen-Knopf wirkt auch nach dem Holen aus dem Infobereich.

## 1.0.29 – 2026-11-08

- Neue Standardwerte für neue Installationen (gespeicherte Einstellungen bleiben): KeePassFerry fragt nach der Gruppe
  eines neuen Eintrags, zeigt nach dem Speichern keine Bestätigung und füllt Anmeldefenster des Browsers aus
  (automatisch anmelden bleibt aus).
- Die Einstellungen nennen den verwendeten Browser (Edge, Chrome, Brave, Opera, Vivaldi) statt immer „Edge“; der
  Kopplungsname in KeePass ebenso.
- Tipps: „Einfügen aus der Zwischenablage per Knopf“ erscheint, solange die Erlaubnis fehlt, und öffnet die Einstellung.
- KeePass-Optionen: Die Liste der gekoppelten Browser aktualisiert sich, sobald sich ein Browser koppelt oder verbindet.

## 1.0.28 – 2026-11-08

- Anmeldefenster des Browsers (HTTP-Anmeldung, z. B. Router, NAS) mit der Option „Anmeldefenster des Browsers ausfüllen“:
  - Eine gesperrte Datenbank wird zuerst entsperrt (für die Seite selbst, nicht für eingebettete Inhalte fremder Server).
  - Hat KeePass noch keinen Eintrag, fragt KeePassFerry Benutzername und Passwort ab. Mit „In KeePass speichern“ öffnet
    sich das Speichern-Popup, sobald der Server die Anmeldung angenommen hat. Der Bereich wird im Eintrag gespeichert.
  - Das Fenster sieht aus wie der Passkey-Dialog und erscheint mittig über dem Browserfenster. „Selbst eingeben“ heißt
    jetzt „Abbrechen“; danach zeigt der Browser sein eigenes Fenster.
  - Nur Basic und Digest; Windows-Anmeldung (NTLM, Kerberos) und Proxys bleiben beim Browser.
  - Eine abgelehnte automatische Anmeldung zeigt das Fenster, statt es immer wieder zu versuchen.
- Bricht man die Entsperrabfrage in KeePass ab, wartet der Browser nicht mehr bis zu 45 Sekunden (auch bei Passkeys).

## 1.0.27 – 2026-11-07

- Datenbank-Einstellungen, Reiter „KeePass-Platzhalter“: Der Text erklärt jetzt, was die Einstellung bewirkt (Issue #26).

## 1.0.26 – 2026-11-07

- Eintragssymbole sind schärfer (Issue #23). KeePassFerry bekam jedes eigene Symbol von KeePass als 16 x 16 und vergrößerte es. Das Plugin
  liefert Symbole jetzt in ihrer gespeicherten Größe, höchstens 32 x 32, und die Erweiterung zeigt sie mit 16 Pixeln an, wie KeePass und
  Browser-Tabs.

## 1.0.25 – 2026-11-07

- Felder aus „Dieses Feld zum Eintrag hinzufügen“ liegen jetzt unter Erweitert → Zeichenfolgen des KeePass-Eintrags und bleiben
  so auch ohne KeePassFerry nutzbar (Issue #25). Passwortfelder sind geschützt; das lässt sich in KeePass jederzeit ändern.
  Früher hinzugefügte Felder wandern beim nächsten Speichern aus dem Browser dorthin. Ein Feld, das nur Sternchen oder Punkte
  zeigt, wird nicht übernommen, weil der echte Wert nicht darin steht.
- Popup: Ein Klick auf einen Suchtreffer klappt ihn jetzt auf und verlässt die aktuelle Seite nicht mehr. Ein aufgeklappter Eintrag
  hat „Website“ (neuer Tab), „Passwort ändern“ und „Bearbeiten“ in einer eigenen Zeile, Titel und Symbole haben so mehr Platz
  (Issue #24). Strg+Klick und die mittlere Maustaste öffnen weiterhin einen neuen Tab.
- Popup: Die Zeile unter dem Titel ist zu- und aufgeklappt gleich: Benutzername, Gruppe und, bei mehreren offenen Datenbanken, die
  Datenbank. Ein leerer Benutzername wird nicht mehr angezeigt.
- Dunkles Design: Dunkle Eintragssymbole mit transparentem Hintergrund bekommen eine helle Kachel und bleiben sichtbar (Issue #23).
- Datenlecks: Einträge einer Datenbank mit ausgeschalteter Prüfung zeigen keine Warnung mehr.
- Datenleck-Liste: Ein Klick zeigt den Eintrag direkt dort, mit Pfeil zurück zur Liste. „Passwort ändern“ erscheint nur, wenn eine
  Änderungsseite bekannt ist, in der Aktionszeile des Eintrags.
- Einstellungen: Die Überschriften der beiden Formularlisten werden nicht mehr vom Rahmen abgeschnitten.

## 1.0.24 – 2026-11-07

- Datenlecks: Treffer aus Datenbanken, für die die Prüfung ausgeschaltet ist, erscheinen nicht mehr in der Liste.
- Datenlecks: Bei Einträgen ohne Website-Adresse, etwa einem AutoOpen-Eintrag von KeeAutoExec, zeigt die Liste keinen Dateipfad
  und keinen Knopf „Passwort ändern“ mehr. Die Warnung selbst bleibt.
- Eintragsansicht: „Passwort ändern“ erscheint nur noch bei Einträgen mit Website-Adresse; ein Dateipfad führte vorher auf eine Fehlerseite.

## 1.0.23 – 2026-11-07

- Die KeePassFerry-Optionen und das Kopplungsfenster wachsen jetzt mit der Windows-Anzeigeskalierung des Hauptbildschirms.
  Über 100 % wurden Texte und Knöpfe abgeschnitten (Issue #21).
- Optionen: auf beiden Reitern derselbe Abstand unter der letzten Gruppe.
- Name einer Kopplung: Du kannst ihn im Kopplungsfenster eingeben und später unter Extras → KeePassFerry-Optionen →
  „Adressen und Browser“ → „Umbenennen“ ändern (Issue #22).

## 1.0.22 – 2026-11-07

- Die Genauigkeit beim Adressabgleich (Standard für neue Einträge und Ausnahmen je Domain) liegt nicht mehr in den
  Datenbank-Einstellungen, sondern unter Extras → KeePassFerry-Optionen, Reiter „Adressen und Browser“ (Issue #20). Sie gilt
  für alle Datenbanken auf diesem PC, und keine Datenbank muss dafür gespeichert werden. Vorhandene Werte werden je Datenbank
  einmal übernommen; weichen sie ab, gewinnt der strengere. Die Einstellung reist nicht mehr mit der Datenbank mit und muss
  auf einem anderen PC neu gesetzt werden.
- Beim Speichern eines neuen Eintrags übernimmt KeePassFerry aus dem Formular nur noch Benutzername und Passwort. Adresse,
  Häkchen und ähnliche Felder einer Registrierung landen nicht mehr im Eintrag. Ein E-Mail-Feld hat als Benutzername
  Vorrang vor anderen Textfeldern.
- Neu im Kontextmenü von Eingabefeldern: „Dieses Feld zum Eintrag hinzufügen“ für Felder, die KeePassFerry nicht erkennt,
  zum Beispiel eine PIN. Das Feld erscheint im Bearbeiten-Fenster des Eintrags und wird ab dann mit ausgefüllt, samt
  KeePassFerry-Symbol.
- Zusatzfelder eines Eintrags werden nur noch in ihr eigenes Eingabefeld eingetragen (gleiche „id“ oder gleicher „name“),
  nicht mehr in ein beliebiges anderes Feld desselben Typs.
- Erkennung der Zwei-Faktor-Einrichtung: Ein als Text angezeigter Schlüssel löst keinen Hinweis mehr aus (Issue #19). Das
  tun nur noch ein QR-Code oder ein otpauth-Link, deren Inhalt ein gültiger Schlüssel ist. Ein QR-Code wird zuerst direkt
  von der Seite gelesen; ein Bild des sichtbaren Tabs entsteht nur, wenn das keinen Schlüssel ergibt.
- Hinzufügen → Zwei-Faktor-Schlüssel: „Aus Zwischenablage einfügen“ und Strg+V nehmen einen Screenshot des QR-Codes an.
  Er wird auf einen gültigen Schlüssel geprüft; das Bild selbst wird nicht gespeichert. Schlüssel oder Link lassen sich
  weiter als Text einfügen.
- Hinzufügen → Bild: Ein QR-Code gilt nur noch als Zwei-Faktor-Schlüssel, wenn sein Inhalt gültig ist; sonst wird er als
  Bild gespeichert.
- Popup: „KeePass öffnen“ ist aus der Fußleiste ins Datenbank-Menü unten links gewandert, das sich jetzt auch ohne offene
  Datenbank öffnen lässt.
- Zusammengehörige Domains: Apples Beziehungen in nur einer Richtung werden übernommen, z. B. werden Einträge von
  trello.com auf id.atlassian.com angeboten, aber nicht umgekehrt.

## 1.0.21 – 2026-11-05

- Liste am Feld, ⋯-Ansicht: zeigt auch deine eigenen Felder aus KeePass (Erweitert → Zeichenfolgen, z. B. PIN,
  Kundennummer); geschützte werden erst beim Klick geholt. Eintragen und Kopieren gehen auch dafür.
- ⋯-Ansicht: „In KeePass öffnen“ statt „Eintrag bearbeiten“ – öffnet den Eintrag im Bearbeiten-Fenster von KeePass.
- ⋯-Ansicht: Der Eintrag bleibt beim Öffnen an seiner Stelle (kein Springen), die Ansicht beginnt oben.
- Das aus dem Browser geöffnete Bearbeiten-Fenster von KeePass nutzt die Datenbank des Eintrags (bei mehreren
  offenen Datenbanken kamen Symbole und Vorschläge der aktiven).

## 1.0.20 – 2026-11-05

- Datenleck-Prüfung pro Datenbank (Plugin): Eine neu geöffnete Datenbank wird nie von selbst geprüft. Ein Tipp im
  Popup verweist auf die KeePass-Optionen, dort lässt sich jede geöffnete Datenbank einschalten (Einstellung pro PC,
  nicht in der Datenbank). Beim ersten Start bleiben Datenbanken mit vorhandenen Prüfergebnissen eingeschaltet.
- Codefelder, die als Passwortfeld gebaut sind (z. B. `name="totp"`), werden erkannt: Sie bekommen den Einmalcode
  statt des Passworts, und beim Absenden kommt kein Angebot mehr, das Passwort durch den Code zu ersetzen.
- Liste am Anmeldefeld: ein Aktionsknopf (⋯) je Eintrag statt einer Knopfreihe. Er öffnet „In dieses Feld eintragen“
  mit Benutzername, Passwort, Einmalcode und den weiteren Feldern des Eintrags – der Wert kommt in das Feld, an dem die
  Liste hängt (z. B. der Code in ein Codefeld, das für ein Passwortfeld gehalten wurde); ein kleines ⧉ kopiert
  stattdessen; darunter „Bearbeiten“. Ohne Feld (Liste per Tastenkürzel) kopiert ein Klick.
- Kein falscher Hinweis „Zwei-Faktor-Schlüssel gefunden“ mehr auf normalen Seiten (z. B. ein Projektname, der
  zufällig gültiges Base32 ist, neben „2FA“ in einer Bewertung): kleingeschriebene Schlüssel müssen in Gruppen stehen
  und nahe am Einrichtungstext.
- „Seite für Diagnose erfassen“ schreibt zusätzlich Version von Erweiterung und Plugin, Browser, die angefragten Frames
  und pro Feld Beschriftung/Platzhalter der Seite, Höchstlänge, Eingabemodus, ob es als Codefeld gilt, seine Rolle in
  der Erkennung und ob KeePassFerry es gefüllt hat (weiterhin nie Feldinhalte).

## 1.0.19 – 2026-11-04

- Mehrstufige Anmeldungen (z. B. Google): Der Benutzername aus dem ersten Schritt wird für den Tab gemerkt. Im
  Passwort-Schritt wählt KeePassFerry den Eintrag mit diesem Benutzernamen; gibt es keinen (neues Konto), wird nichts
  von selbst ausgefüllt, und nach dem Anmelden kommt das Angebot, das neue Konto zu speichern – auch wenn es dasselbe
  Passwort wie ein vorhandenes hat (wie Bitwarden).
- Seiten ohne Formular (z. B. Google): Eingabetaste und deutsche Knopfbeschriftungen („Weiter“, „Anmelden“) zählen
  als Absenden; ein verstecktes Feld, das schon den Benutzernamen der Seite enthält, wird nicht mehr überschrieben.
- Kopplung und Sicherheitswarnung zeigen nur noch eine Windows-Benachrichtigung statt zwei.
- KeePass-Optionen, gekoppelte Browser: neue Spalte „Zuletzt verbunden“; eine entpackt geladene Entwicklerversion heißt
  „KeePassFerry (Edge, dev)“; „Kopplung zurücksetzen“ in der Erweiterung entfernt zuerst die alte Kopplung in KeePass
  (Plugin 1.0.19).
- Schreibgeschützte Datenbanken (z. B. nur lesend geteilt, Plugin 1.0.19): kein Speicherziel, kein „aktualisieren?“
  für ihre Einträge, Stift ausgegraut mit Begründung, die Datenleck-Prüfung lässt sie aus.
- Popup-Fußzeile: Name der aktiven Datenbank bzw. „2 Datenbanken“ mit Liste (aktiv, nur lesen); bei mehreren offenen
  Datenbanken zeigt jeder Eintrag, in welcher er liegt.
- Seiten mit mehreren übereinanderliegenden Formularen (z. B. 4pda.to): ein per `visibility: hidden` verstecktes
  Formular gewinnt nicht mehr; die Symbolposition richtet sich nicht mehr nach einem unsichtbaren Layout-Container
  (SourceForge).
- Diagnoseprotokoll an: Popup-Knopf „Seite für Diagnose erfassen“ schreibt den Aufbau der Felder (keine Inhalte).

## 1.0.18 – 2026-11-03

- Liste der Anmeldungen am Feld: Ein Klick auf die Seite neben der Liste schließt sie (wie bei KeePassXC-Browser, nur
  echte Klicks); vorher ging das nur über ×.
- Liste der Anmeldungen am Feld: Einträge mit Einmalcode haben einen Knopf „Einmalcode kopieren“; der Code wird erst
  beim Klick aus KeePass geholt (Issue #14).
- Liste der Anmeldungen am Feld: am sichtbaren Rahmen des Felds ausgerichtet; auf Seiten, deren Eingabefeld schmaler
  als sein Rahmen ist (z. B. Microsoft-Anmeldung), begann sie mitten im Feld.
- Feldsymbol neben einem Knopf der Seite, der nur bei der Maus im Feld erscheint (z. B. das Auge bei der
  Microsoft-Anmeldung): Das Symbol springt nicht mehr hin und her; einmal ausgewichen, bleibt es dort.
- Aufräumen: Die Erweiterung besteht wieder die ESLint-Prüfung (Vue-3-Regeln, keine Funktionsänderung).
- Zugehörige Domains kommen nur noch aus Apples „Password Manager Resources“; die eigene Liste entfällt. Apple deckt
  alle Anbieter ab, deren Anmeldeseiten auf verschiedenen Domains liegen (z. B. Microsoft, Amazon, eBay, Apple, Stack Exchange).

## 1.0.17 – 2026-11-03

- Liste der Anmeldungen am Feld (Issue #14): Der Knopf ⋯ tat sichtbar nichts (sein Menü öffnete sich außerhalb des
  sichtbaren Bereichs). Stattdessen öffnet ein Stift den Eintrag im Bearbeiten-Fenster des Popups.
- Einstellungen, die in KeePass wirken, stellst du jetzt in KeePass ein (Extras → KeePassFerry-Optionen): die
  Datenlecks-Prüfung (mit Fortschritt), abgelaufene Einträge und die Vorwarnung. Sie gelten für alle Browser, die mit
  diesem KeePass verbunden sind. In den Einstellungen der Erweiterung öffnet an diesen Stellen ein Knopf „In KeePass
  einstellen“ den Dialog direkt (Issue #10). Die Vorwarnung beginnt mit 7 Tagen; ein vorher im Browser gewählter Wert
  wird nicht übernommen.
- Generierte Passwörter werden nicht mehr in KeePass gesichert (Issue #15): Jedes erzeugte Passwort, auch ein nicht
  benutztes, legte einen Sicherungseintrag an. Passwort kopieren oder einsetzen und den Eintrag wie gewohnt speichern.
  Vorhandene Sicherungen bleiben in der Datenbank; die Gruppe „Generierte Passwörter“ kannst du löschen, wenn du sie
  nicht brauchst. Die Einstellung entfällt.
- Der Tipp „Passwörter auf Datenlecks prüfen“ öffnet die KeePassFerry-Optionen in KeePass.
- Für den Optionsdialog ist das Plugin dieser Version nötig; die Erweiterung bittet um das Plugin-Update.
- Willkommensseite: Bei einem veralteten Plugin stand dort „KeePass ist gesperrt“; jetzt steht dort, dass das Plugin
  ein Update braucht, und Schritt 1 hat einen Knopf „Jetzt aktualisieren“ (ohne Plugin bleibt der Download-Knopf). Die
  Einstellungsseite zeigt denselben Knopf neben „Neue Version für KeePass verfügbar“.
- „Jetzt aktualisieren“ zeigt einen Spinner, solange KeePass nach dem Update sucht, und meldet, wenn noch kein neueres
  Plugin veröffentlicht ist; danach kann man erneut klicken.
- „KeePass öffnen“ aus dem Browser, während KeePass im Infobereich lag: Danach tat das X nichts, wenn es in den
  Infobereich minimieren soll (Issue #16).
- Liste der Anmeldungen am Feld: Einträge mit der Zeile „Zugehörige Domain“ lassen die Liste bei wenigen Einträgen
  nicht mehr scrollen.

## 1.0.16 – 2026-11-03

- Behoben: Mit einem KeePassFerry-Plugin vor 1.0.15 zeigte die Erweiterung 1.0.15 nur „KeePass läuft nicht“ und keinen
  Update-Hinweis (die neuen Protokollnamen wurden nicht erkannt). Jetzt erscheint der Hinweis „Das KeePassFerry-Plugin
  in KeePass ist älter als diese Erweiterung“ mit „Jetzt aktualisieren“; alles andere bleibt aus, bis das Plugin
  aktualisiert ist.
- Behoben: „Jetzt aktualisieren“ im Hinweis des Popups tat nichts; der Klick kam nie im Hintergrund der Erweiterung an.
- „Jetzt aktualisieren“: Der Hinweis bleibt, wenn man das Setup abbricht (es lässt sich erneut starten), und
  verschwindet von selbst, sobald das aktualisierte Plugin verbunden ist.
- Behoben: Antworten „nein“ des Plugins (z. B. „Abgelaufene Einträge ausblenden“ ist aus) gingen verloren, die Anfrage
  wartete ewig. Die Einstellungsseite zeigte Optionen aus KeePass (Datenlecks-Prüfung, abgelaufene Einträge) deshalb
  eine Weile als „aus“, und der Verbindungsstatus blieb grau. Solche Optionen sind jetzt ausgegraut, bis KeePass
  geantwortet hat.
- KeePass-Plugin: Die Datenlecks-Prüfung wird angelegt, bevor sich der Browser verbinden kann; eine frühe Anfrage
  meldet sie nicht mehr als „aus“.
- Signier-Skripte nutzen den umbenannten Plugin-Ordner.
- Zugehörige Domains: Apples Liste der Websites mit gemeinsamer Anmeldung (Password Manager Resources, MIT, rund 200
  Gruppen, z. B. alle Envato-Seiten) ist jetzt neben der eigenen Liste von KeePassFerry enthalten; übernommen werden
  nur registrierbare Domains. Aus der eigenen Liste entfernt: disneymoviesanywhere.com (heute Movies Anywhere, eigenes
  Konto) und aliyun.com (Alibaba Cloud, getrennt vom Konto bei alibaba.com).
- Passwortregeln und Adressen zum Passwort ändern auf Apples aktuellen Stand gebracht.

## 1.0.15 – 2026-11-02

- **Erweiterung und KeePass-Plugin zusammen aktualisieren:** Die Verbindung zwischen beiden nutzt jetzt eigene
  Protokollnamen von KeePassFerry; Version 1.0.15 der Erweiterung funktioniert daher nur mit Version 1.0.15 des
  Plugins und umgekehrt. Die Erweiterung bittet um das Plugin-Update; bis dahin kann sie sich nicht verbinden.
- KeePass-Plugin: KeePassFerry speichert seine Einstellungen je Eintrag und je Datenbank jetzt in eigenen Feldern
  (`KeePassFerry.Entry`, `KeePassFerry.Config`). Beim ersten Öffnen einer Datenbank mit dieser Version werden
  vorhandene Einstellungen von Kee/KeePassRPC (`KPRPC JSON`, `KeePassRPC.Config`) einmalig übernommen, es geht also
  nichts verloren. Danach liest KeePassFerry die Felder von Kee nicht mehr und verändert sie nie. Das Ergebnis
  (Datenbank-Einstellungen, Zahl der übernommenen Einträge) steht einmalig im Diagnoseprotokoll
  (Dokumente\KeePassFerry\diagnose.log).
- KeePass-Plugin, Reiter „KeePassFerry“ im Eintragsdialog: nur noch das Nötige. „Allgemein“ behält Ausblenden / nie
  ausfüllen / nie absenden, „URLs“ bleibt, „Formularfelder“ erscheint nur, wenn der Eintrag mehr als Benutzername und
  Passwort hat; die Genauigkeit der Adresse je Eintrag (es gilt der Standard der Datenbank) und der Realm (nur noch
  angezeigt, wenn gesetzt) entfallen.
- KeePass-Plugin: Die Public Suffix List (sie unterscheidet z. B. `login.amazon.co.uk` und `amazon.co.uk` von
  `co.uk`) ist jetzt fest im Plugin enthalten, aus derselben aktuellen Datei wie in der Erweiterung (Stand 31.10.2026).
  Bisher lud die mitgelieferte `DomainPublicSuffix.dll` sie beim Start von KeePass von publicsuffix.org; dieser Download
  und die DLL entfallen. IP-Adressen bekommen keine „Domain“ mehr (bisher galt 192.168.0.1 als Domain „0.1“, ein
  Router-Eintrag konnte so auf anderen IP-Adressen angeboten werden).
- Passkey-Dialog: öffnet sich jetzt als modaler Dialog in der obersten Ebene des Browsers und liegt damit auch über
  Websites, die ihre eigene Passkey-Abfrage als modalen Dialog zeigen (z. B. Sony), und ist bedienbar; vorher lag er
  dahinter.
- Behoben: Passkeys ließen sich auf Websites nicht anlegen, die über „Related Origin Requests“ die RP-ID einer
  anderen Domain nutzen (z. B. GMX: RP-ID auth.gmx.net auf passkey-admin.gmx.net). KeePassFerry lehnte die Anfrage
  mit einem SecurityError ab, bevor der Dialog erschien. Jetzt wird https://<RP-ID>/.well-known/webauthn so geprüft,
  wie es der WebAuthn-Standard vorgibt (ohne Cookies und Referrer, Umleitungen nur auf HTTPS, Status 200 mit
  application/json, höchstens 5 Domain-Namen), und die dort genannten Herkünfte werden akzeptiert.
- Geleakte Passwörter: Ein rotes Warnsymbol mit der Anzahl betroffener Einträge in der unteren Leiste des Popups öffnet
  jederzeit die Liste aller geleakten Passwörter (die Karte „neu gefunden“ erscheint weiterhin nur einmal). Die Liste
  zeigt je Eintrag eine kompakte Zeile mit der Zahl der Funde als kleiner Plakette; ein Klick auf die Zeile öffnet das
  Bearbeiten-Fenster zum Eintragen des neuen Passworts, ein kleiner Knopf die Änderungsseite der Website.
- Bestätigung nach dem Speichern eines Eintrags: nur noch „Schließen“, ohne Knopf „In KeePass öffnen“.
- „Neuigkeiten und Tipps“: Die Tipps stehen jetzt oben (sie führen zu dem, was noch fehlt), darunter die Neuerungen je
  Version. Der Knopf in der unteren Leiste pulsiert sanft und zeigt einen Punkt, solange es Tipps gibt, die du noch
  nicht ausgeblendet hast, sonst bleibt er ruhig (ohne Animation, wenn das System reduzierte Bewegung verlangt). Der
  Tipp zum Tastenkürzel nennt jetzt das Kürzel (der Text hatte eine leere Stelle: „Mit  trägst du …“).
- Public Suffix List auf den aktuellen Stand von publicsuffix.org gebracht (31.10.2026, rund 1.900 neue Einträge); sie
  entscheidet, welche Adressen zur selben Website gehören. Sie liegt jetzt als eigene Datendatei mit
  Aktualisierungsskript vor.
- Aufräumen im Code: alle von Kee/KeePassRPC übernommenen Namen ersetzt (Plugin-Ordner, Dateien, Klassen,
  Protokollnamen, Speicherschlüssel der Erweiterungs-Einstellungen, die einmalig umgezogen werden), die ungenutzte
  WebSocket-Verbindung samt Einstellungen, alte Sicherheitsstufen-Einstellungen und ungenutzte Migrationen aus
  Kee/KeeFox entfernt. Bestehende Einstellungen bleiben erhalten.
- „Neuigkeiten und Tipps“ hängt das Popup nicht mehr auf, nachdem ein Tipp ausgeblendet wurde: Die Liste der
  ausgeblendeten Tipps wurde in einer Form gespeichert, die sich nicht wieder lesen ließ (deshalb pulsierte auch der
  Knopf nicht). Schon gespeicherte Werte werden richtig gelesen.
- Keine Fehlereinträge mehr nach dem Neuladen oder Aktualisieren der Erweiterung: Tabs, auf die Erweiterungen nicht
  zugreifen dürfen (z. B. edge://-Seiten, Add-on-Stores), werden still übersprungen, und die Passkey-Brücke bleibt aus
  Frames ohne echten Ursprung heraus (Sandbox-iframes, about:blank), wo sie „Invalid target origin 'null'“ auslöste.
- Bearbeiten-Fenster aus der Liste der geleakten Passwörter: Pfeil zurück und „Abbrechen“ führen wieder zur Liste. Die
  Liste behält ihre Scroll-Position, solange das Popup offen ist (nach dem Bearbeiten und beim Schließen und
  erneuten Öffnen).
- Bearbeiten-Fenster: Bei Einträgen ohne Webadresse bleibt neben „Speichern“ kein drehender Knopf mehr stehen, der die
  Knöpfe aus dem Popup schob (trat mit „Neue Einträge in der zuletzt verwendeten Gruppe speichern“ auf).
- Feldsymbole erscheinen nur noch an wirklich sichtbaren Feldern: kein verirrtes Symbol mehr bei versteckten Feldern
  (z. B. Sonys Passwortfeld für den nächsten Schritt, Felder nur für Screenreader, zugeklappte oder durchsichtige
  Bereiche). Es gilt dieselbe Prüfung wie beim Ausfüllen.
- Hinweis im Popup „Das KeePassFerry-Plugin in KeePass ist älter als diese Erweiterung“ ohne Schließen-Knopf (er
  ließ sich ohnehin nicht wirklich schließen); er bleibt, bis das Plugin aktualisiert ist. Andere Hinweise verschwinden
  beim Schließen sofort.
- Passwort-Generator: Auf Websites mit bekannten Passwortregeln (z. B. 5–8 Zeichen, nur bestimmte Sonderzeichen) ist
  das Profil „Passend für <Website>“ vorausgewählt und erzeugt ein Passwort, das die Website annimmt; die Regeln stehen
  als kleine Chips darunter. Regeln aus Apples „Password Manager Resources“ (MIT-Lizenz, mitgeliefert, kein Netzzugriff).
- „Passwort auf der Website ändern“: Ein Schlüssel-Knopf am aufgeklappten Eintrag öffnet die Seite zum Ändern des
  Passworts (aus Apples Liste, sonst die Standardadresse /.well-known/change-password, wenn die Website sie unterstützt).
- Passwörter auf Datenlecks prüfen (Sicherheit, optional, standardmäßig aus): Eingeschaltet prüft KeePass im
  Hintergrund alle Passwörter bei „Have I Been Pwned“, neue und geänderte sofort, die übrigen alle 30 Tage erneut und
  nach dem Wiedereinschalten alles noch einmal; gesendet werden nur die ersten 5 Zeichen einer Prüfsumme (SHA-1), nie
  das Passwort. Ergebnis im selben Feld und Format wie beim KeePass-Plugin „HIBP Offline Check“ (beide verstehen sich).
  Betroffene Einträge zeigen eine rote Warnung mit dem Knopf „Passwort ändern“; die Einstellungen zeigen Fortschritt,
  Zeitpunkt der letzten Prüfung und Verbindungsprobleme. Keine Meldungen in Windows; stattdessen zeigt das Popup eine
  Karte, wenn Passwörter neu in Datenlecks gefunden wurden („Anzeigen“ listet sie mit „Passwort ändern“, „Verstanden“
  blendet die Karte bis zum nächsten neuen Fund aus). Bei ausgeschalteter Prüfung zeigt KeePassFerry keine Warnungen.
  Erfordert das Plugin dieser Version.
- Neuigkeiten und Tipps im Popup (✨ in der Fußleiste): Neuerungen der Version, frühere Versionen zum Aufklappen und
  Tipps für das, was noch fehlt (z. B. Windows Hello, Prüfung auf Datenlecks). Nach einem Update einmal ein Hinweis.
- Schnelleres Popup auf Websites mit vielen zugehörigen Domains (z. B. Amazons Länderseiten): Das Plugin liest die
  Einstellungen eines Eintrags nicht mehr für jede gesuchte Adresse neu ein (Suche über 18 Amazon-Domains: etwa 1,2 s →
  80 ms).
- Zwei-Faktor-Einrichtung: Ein QR-Code in einem zugeklappten Teil der Seite (z. B. bei Amazon, bevor
  „Authentifizierungs-App“ gewählt ist) wird nicht mehr erkannt, sondern erst, sobald er sichtbar ist. Der Hinweis
  „Zwei-Faktor-Schlüssel gefunden“ erscheint einmal je Seite und Schlüssel; ein gefundener Schlüssel wird beim Neuladen
  oder Verlassen der Seite verworfen (viele Websites erzeugen dann einen neuen, das Popup bietet so keinen veralteten
  mehr an). Ein Fund auf der aktuellen Seite übersteht einen Neustart des Hintergrunds der Erweiterung.
- Einstellungen: Die Abschnitte stehen in derselben Reihenfolge wie in der Navigation.
- Eintrag speichern: Die Bestätigung erscheint jetzt sofort auf der Seite („In KeePass gespeichert“)
  statt erst beim nächsten Öffnen des Popups.
- Passwort-Generator: zeigt, wo die Sicherung des erzeugten Passworts liegt; auch nach den Regeln der Website erzeugte
  Passwörter werden gesichert. Die Sicherung lässt sich unter „Eintrag speichern“ abschalten (bisher im
  KeePass-Optionsfenster).
- Neue Tipps unter ✨: KeePassFerry an die Symbolleiste anheften, Ausfüllen per Tastenkürzel, Passkeys,
  Diagnoseprotokoll ausschalten.
- Einstellungen aufgeräumt: entfernt „Eine bestimmte Website“ (Einstellungen je Website; vorhandene Regeln gelten
  weiter), „Diese Datenbank beim Öffnen von KeePass verwenden“, „Zuletzt verwendete KeePass-Datenbank merken“,
  „Ausführlichkeit des Protokolls“ und „Groß-/Kleinschreibung ignorieren“ (jetzt immer). Optionen, die von einer
  anderen abhängen, stehen eingerückt darunter. Woanders (z. B. im Popup) geänderte Einstellungen werden beim
  Zurückkehren richtig angezeigt, und in KeePass gespeicherte Optionen erscheinen nicht mehr als „aus“, solange die
  Verbindung noch aufgebaut wird.
- Behoben: Nach dem Bearbeiten eines Eintrags aus der Popup-Suche zeigte der aufgeklappte Eintrag noch den alten
  Benutzernamen.
- Option „Bei gesperrter Datenbank sofort entsperren“ entfernt (Issue #11): Sie fragte nach Windows Hello, sobald eine
  Seite ein Anmeldeformular enthielt, auch auf Websites, bei denen man längst angemeldet ist (versteckte Formulare).
  Entsperrt wird wie bisher per Klick auf das Schloss-Symbol im Feld oder auf das Erweiterungssymbol.
- Sicherungen generierter Passwörter (Issue #12) landen in einer eigenen Gruppe von KeePassFerry, „Generierte
  Passwörter“ auf oberster Ebene; die Gruppen von Kee („Kee“, „Kee Generated Password Backups“) werden nicht mehr
  benutzt oder umbenannt, ein Wechsel zurück zu Kee findet sie unverändert vor. Titel nennen Website und Zeitpunkt
  („example.com – 02.11.2026 15:40“), und die Adresse wird auch gespeichert, wenn das Passwort im Popup erzeugt wurde
  (bisher „unknown URL“). Bestehende Sicherungen bleiben, wo sie sind. Erfordert das Plugin dieser Version.
- Einträge mit Ablaufdatum in KeePass („Gültig bis“, Issue #10): neue Einstellung „Abgelaufene Einträge“ (Einträge
  finden). „An Passwortwechsel erinnern“ (Standard) füllt weiter aus und zeigt direkt nach dem Ausfüllen auf der Seite
  und im Popup einen Hinweis, vor dem Datum (Vorwarnung einstellbar, Standard 7 Tage) und danach, mit Link zur
  Änderungsseite der Website; „Später“ blendet ihn für diesen Eintrag bis zum nächsten Tag aus. „Ausblenden“
  schlägt abgelaufene Einträge nicht mehr vor, füllt sie nicht aus und findet sie nicht; die Vorwarnung
  sagt dann, dass der Eintrag danach ausgeblendet wird. Beim Speichern oder Aktualisieren bietet „Gültig bis“ einen
  neuen Zeitraum (1 Woche bis 1 Jahr oder kein Ablauf), wie die Vorgaben in KeePass. Einträge ohne Ablaufdatum sind
  nicht betroffen. Erfordert das Plugin dieser Version.
- Zwei-Faktor-Schlüssel: Speichert KeePassFerry einen neuen Schlüssel in einen Eintrag, der noch KeePass-eigene
  `TimeOtp-*`-Felder hat, werden diese entfernt (der alte Stand bleibt in der Chronik). Bisher standen danach zwei
  verschiedene Schlüssel im Eintrag, und KeePass' {TIMEOTP} bzw. Strg+T nahm den alten. Erfordert das Plugin dieser
  Version.

## 1.0.14 – 2026-11-01

- Fenster „Eintrag bearbeiten“: neuer Knopf „Eintrag löschen“. Nach einer Rückfrage wandert der Eintrag in den
  Papierkorb von KeePass (nie endgültig gelöscht, in KeePass wiederherstellbar). Ist der Papierkorb in der Datenbank
  ausgeschaltet, wird nichts gelöscht und die Erweiterung bittet, den Eintrag in KeePass zu löschen. Erfordert das
  Plugin dieser Version.
- Passkeys: Das Registrieren eines Passkeys bei GitHub schlug fehl („Passkey registration failed“). Das an die Seite
  zurückgegebene Passkey-Objekt hat jetzt wie ein echtes änderbare Eigenschaften; Seiten, die es anpassen (z. B.
  GitHubs webauthn-json), funktionieren.
- Rechtsklick-Menü eines Eintrags: Die Punkte heißen jetzt einfach „Benutzername“, „Passwort“ und „Einmalcode“ (ohne
  „einfügen“).
- Mehr Sicherheit (Dank an die Prüfung in Issue #9):
  - Ist die Erweiterung mit einem KeePass gekoppelt, verbindet sie sich mit keinem anderen, unbekannten KeePass mehr;
    zum Wechseln die Kopplung in den Einstellungen zurücksetzen. Ein neues KeePass wird erst nach der Kopplung mit
    Prüfcode gemerkt.
  - Für https gespeicherte Anmeldungen werden auf einer unverschlüsselten http-Seite derselben Website nicht mehr
    automatisch ausgefüllt oder abgeschickt (manuell auswählen geht weiterhin).
  - Update mit einem Klick: Das heruntergeladene Setup wird gegen Änderungen gesperrt und direkt vor dem Start auf der
    Platte erneut geprüft.
  - Pipe: Nachrichten vor dem Aufbau des verschlüsselten Kanals sind auf 64 KB begrenzt, ein unfertiger Handshake wird
    nach 5 Minuten getrennt, höchstens 16 Verbindungen gleichzeitig.
  - Die Entwicklungs-ID der Erweiterung ist nicht mehr standardmäßig zugelassen (nur mit
    `KeePassFerry.AllowDevExtension` = true in KeePass.config.xml, für die entpackt geladene Erweiterung).
  - Kopplung: Der Prüfcode hängt jetzt auch von einer geheimen Zufallszahl ab, auf die sich die Erweiterung (per Hash)
    festlegt, bevor KeePass antwortet, und die sie erst danach verrät. Wer sich dazwischenschaltet, kann so nicht mehr
    nach Werten suchen, die auf beiden Seiten denselben Code ergeben. Bestehende Kopplungen sind nicht betroffen; eine
    neue Kopplung braucht das Plugin dieser Version (ein älteres wird um ein Update gebeten).
  - Zwei-Faktor-Einrichtung aus einem QR-Bild: Bilder von anderen Adressen als der Seite werden ohne Cookies geladen.
  - Release-Build: fremde GitHub Actions auf Commit-SHAs festgelegt, Inno Setup auf eine feste Version.
  - Ausfüllen der Anmeldefenster des Browsers (HTTP-Basic-Auth, Proxy) ist jetzt standardmäßig aus, weil solche
    Fenster auch von eingebetteten fremden Inhalten ausgelöst werden können. Bei Bedarf (z. B. Router, NAS) in den
    Einstellungen unter „Netzwerkanmeldung“ einschalten.
  - Ungenutztes Kee-Skript entfernt.

## 1.0.13 – 2026-11-01

- Rechtsklick auf markierten Text → „„…“ zu Eintrag hinzufügen“: öffnet das bekannte Fenster „Eintrag bearbeiten“ mit
  aufgeklapptem „Hinzufügen“ und der Markierung (vollständig, mit Zeilenumbrüchen) als Inhalt; dort Wiederherstellungscode,
  Zwei-Faktor-Schlüssel, Notiz oder eigenes Feld wählen. Der zuletzt im Tab benutzte Eintrag öffnet sich direkt; sonst
  einen Eintrag aus den Treffern der Seite wählen, alle Einträge durchsuchen oder einen neuen Eintrag für die Seite
  anlegen (er entsteht in KeePass erst beim „Speichern“; „Abbrechen“ hinterlässt nichts). Der markierte Text bleibt beim
  Wechsel der Art erhalten. Bei gesperrter Datenbank fragt dieser bewusste Klick zuerst nach dem Entsperren.
  Ein neuer Eintrag kann in jede Gruppe (vorausgewählt: die zuletzt benutzte, sonst die oberste der Datenbank).
- „Hinzufügen“ im Bearbeiten-Fenster: Arten alphabetisch sortiert, „Eigenes Feld“ vorausgewählt.
- Gruppenbaum („Wohin?“ und Gruppe eines neuen Eintrags) neu gestaltet: eine Zeile je Gruppe, aufklappbar, die gewählte
  Gruppe markiert; anfangs nur die oberste Ebene und der Weg zur gewählten Gruppe aufgeklappt.
- Geändertes Passwort: Gehören die gerade eingegebenen Anmeldedaten zu einem vorhandenen Eintrag (gleicher
  Benutzername), aber das Passwort ist anders, bietet der Hinweis „Neues Passwort erkannt“ an, diesen Eintrag zu
  aktualisieren statt einen zweiten zu speichern; „Aktualisieren …“ öffnet ihn mit dem neuen Passwort (das alte bleibt in
  der Chronik des Eintrags). Nur, wenn kein Anmeldeformular mehr sichtbar ist (eine fehlgeschlagene Anmeldung, z. B.
  Tippfehler, wird nicht angeboten) und die Datenbank entsperrt ist; ein anderer Benutzername mit gleichem Passwort gilt
  weiter als anderes Konto. Eine spätere erfolgreiche Anmeldung mit dem gespeicherten Passwort zieht ein früheres Angebot
  für ein vertipptes zurück.
- Zwei-Faktor-Hinweis auf der Seite: Der Knopf heißt jetzt wie beim Anmelde-Hinweis „Speichern …“, beide Knöpfe passen
  in eine Zeile.
- „Speichern …“ und „Aktualisieren …“ im Seitenhinweis öffnen den Dialog direkt, auch wenn weniger als zwei Minuten zuvor
  im Popup ein Eintrag gespeichert wurde (bisher erschien nur die Hauptansicht mit „Du hast kürzlich einen Eintrag
  gespeichert“).
- Websites, die das Passwort im Feld gleich nach dem Absenden durch Sternchen ersetzen (z. B. manche Banken), lösen
  kein „Neues Passwort erkannt“ mehr aus. Auf solchen Seiten lässt sich auch ein wirklich geändertes Passwort nicht
  erkennen; dann den Eintrag selbst aktualisieren.
- Mehrstufige Anmeldung: Der von der Benutzernamen-Seite übernommene Eintrag wird samt Datenbank gemerkt, ein
  geändertes Passwort auf der Passwort-Seite erscheint so als „Neues Passwort erkannt“ statt „Anmeldung speichern“.
- Anmeldedaten speichern: Ein weiterer Anmeldeversuch auf derselben Seite wird wieder erkannt (z. B. nach „falsches
  Passwort“ ohne Neuladen); bisher wurde nur der erste, vertippte Versuch zum Speichern angeboten.
- Der Hinweis „Anmeldung speichern“ erscheint nur auf Seiten der Website, auf der die Daten eingegeben wurden, nicht
  mehr auf später im selben Tab geöffneten anderen Websites.
- Bearbeiten eines Eintrags mit dem Stift direkt nach der Anmeldung behält den Titel des Eintrags (er wurde durch den
  Seitentitel ersetzt), und Bearbeiten ändert nicht mehr die für neue Einträge vorausgewählte Gruppe.
- Entfernt: die zusätzliche Windows-Benachrichtigung bei den ersten Speicherangeboten und die 90-Sekunden-Pause der
  Speicherhinweise nach dem Bearbeiten eines Eintrags.
- Sicherheit: Die Skripte der Erweiterung in Webseiten (auch in fremden Frames) erhalten nicht mehr den vollständigen
  internen Zustand. Passwörter im Speichern- und Bearbeiten-Fenster, erzeugte Passwörter, Suchergebnisse,
  Benachrichtigungen und der Datenbankbaum mit allen Einträgen bleiben im Hintergrund, im Popup und in den eigenen
  Fenstern der Erweiterung; Seiten erhalten nur den Verbindungsstatus und die Namen der geöffneten Datenbanken.
- Der Hinweis „Zwei-Faktor-Schlüssel gefunden“ erscheint nicht mehr, wenn der Schlüssel der Seite schon in einem
  passenden Eintrag steht: Die Erweiterung vergleicht den aktuellen Code des Eintrags mit einem Code, den sie lokal aus
  dem gefundenen Schlüssel berechnet (der Schlüssel geht nie an KeePass); der Code wird dann wie gewohnt ausgefüllt.
  Geprüft nur bei entsperrter Datenbank; ein Schlüssel, der bei gesperrter Datenbank oder vor dem Verbinden mit KeePass
  gefunden wird (z. B. direkt nach dem Browserstart), wird geprüft, sobald die Datenbank verfügbar ist, und der Hinweis
  verschwindet dann.

## 1.0.12 – 2026-10-28

- Das Rechtsklick-Menü bittet KeePass nicht mehr, eine gesperrte Datenbank zu entsperren: Solange sie gesperrt ist,
  fragt es KeePass gar nicht (seit 1.0.11 löste jedes Laden einer Seite oder jeder Tabwechsel die Entsperrabfrage aus).
  Nach dem Entsperren, z. B. per Klick auf das Symbol, wird das Menü mit den passenden Einträgen neu aufgebaut.

## 1.0.11 – 2026-10-28

- Das Rechtsklick-Menü zeigt die passenden Einträge auch auf Seiten ohne Anmeldeformular (z. B. eine Seite mit nur
  einem Suchfeld); es wird bei jedem Laden einer Seite im aktiven Tab neu aufgebaut.
- Erweiterung: zeigt „Neue Version für KeePass verfügbar“ mit „Jetzt aktualisieren“, wenn das Plugin älter ist als die
  für diese Erweiterung empfohlene Version (nicht erst, wenn es nicht mehr passt). Dafür ist keine Netzabfrage nötig.
- Update aus KeePass: Nach dem Neustart meldet eine Windows-Benachrichtigung das Ergebnis (Version alt → neu, Klick
  öffnet die Änderungen), ohne die Entsperrabfrage zu blockieren; auch ein fehlgeschlagenes Update wird gemeldet.
- Die Registrierung im Browser (Native-Messaging-Host) wird beim Öffnen einer Datenbank und alle 15 Minuten geprüft und
  repariert, falls sie z. B. ein Aufräumprogramm entfernt hat.

## 1.0.10 – 2026-10-28

- Kontextmenü: Ein Rechtsklick in ein beliebiges Eingabefeld zeigt die passenden Einträge; je Eintrag lassen sich
  Benutzername, Passwort, Einmalcode oder jedes eigene Feld genau in dieses Feld einsetzen (die Werte kommen erst beim
  Klick aus KeePass). Funktioniert auch auf Seiten ohne erkanntes Anmeldeformular, z. B. bei Sicherheitsfragen nach der
  Anmeldung.
- Das Kontextmenü wird aktualisiert, sobald eine Seite ihre Treffer meldet (auch nach dem Speichern der Datenbank),
  ohne Neuladen.
- Per Rechtsklick in ein Feld geöffneter Passwort-Generator: neuer Knopf „Einsetzen“ trägt das Passwort in dieses Feld
  ein.
- Eigene Felder: Der Schutz („Geschützt“) lässt sich beim Bearbeiten eines Felds im Popup ein- und ausschalten
  (erfordert das Plugin dieser Version). Neue eigene Felder sind standardmäßig ungeschützt; Wiederherstellungscodes
  bleiben geschützt.
- Deinstallation: beendet ein laufendes KeePass (nach der Rückfrage fragt KeePass nach ungespeicherten Änderungen) und
  den vom Browser gestarteten Verbindungshelfer, so werden die Plugin-Dateien ohne Neustart entfernt.

## 1.0.9 – 2026-10-27

- Setup: Der Deinstallationseintrag in Windows zeigt jetzt auf den Plugin-Ordner statt auf den KeePass-Ordner. Fremde
  Deinstallationsprogramme (z. B. HiBit, Revo) boten nach dem Entfernen von KeePassFerry den ganzen KeePass-Ordner als
  Reste an.
- Trefferliste: Einträge mit Passkey oder Einmalcode (OTP) tragen ein kleines Symbol.
- Passkey-Dialog: Titel und Benutzername des Eintrags erscheinen vollständig, Hinweise wie „hat einen Passkey“ darunter.
- Popup: bis zu 30 Einträge für die aktuelle Website.

## 1.0.8 – 2026-10-24

- Zugehörige Domains: Ein Eintrag für eine Domain eines Anbieters wird auch auf dessen anderen Domains angeboten, z. B.
  outlook.com auf login.live.com (Microsoft, Google, Apple, Amazon, eBay, PayPal, Ubiquiti, Proton, Atlassian, X und
  andere). Solche Treffer stehen nach den direkten und tragen „Zugehörige Domain: …“. Mehrseitige Anmeldungen behalten
  den auf der ersten Seite gewählten Eintrag über diese Domains hinweg (z. B. login.microsoftonline.com →
  login.live.com), auch für Einmalcodes.
- Fenster für die Netzwerkanmeldung neu gestaltet: Website in der Kopfzeile, Einträge als Karten, Knopf „Selbst
  eingeben“.
- Plugin-Update aus dem Browser blockiert die Verbindung nicht mehr: Das Plugin antwortet sofort und erledigt Download,
  Signaturprüfung und Setup in KeePass, das dafür nach vorne kommt, damit die Windows-Abfrage sichtbar ist; die Schritte
  stehen im Diagnoseprotokoll. Bei Plugins vor 1.0.8 öffnet der Knopf stattdessen die Release-Seite.
- Windows-Benachrichtigungen zeigen den eigentlichen Hinweis und öffnen beim Klick das Popup.
- Bearbeiten-Fenster: Benutzername und Passwort lassen sich nicht mehr entfernen, das Entfernen anderer erkannter Felder
  wird bis zum „Speichern“ nur vorgemerkt; behoben, dass das Bearbeiten-Fenster den in der Trefferliste gezeigten
  Eintrag änderte.
- Einstellungen: fehlende Texte für das Suchfeld der Websites.

## 1.0.7 – 2026-10-24

- Notizen, eigene Felder (z. B. Wiederherstellungscodes) und Anhänge eines Eintrags erscheinen im aufgeklappten Eintrag
  und im Bearbeiten-Fenster; die Liste markiert Einträge mit Notizen oder Anhängen. Ein Klick auf den Text öffnet eine
  Vorschau (Bilder, Notizen, geschützte Werte nur auf Wunsch); Bilder, PDF, Text und Notizen lassen sich mit dem
  Standardprogramm von Windows öffnen (über das Plugin: verschlüsselte, schreibgeschützte temporäre Kopie, die nach zwei
  Minuten, beim Sperren und beim Beenden gelöscht wird).
- Bearbeiten-Fenster: Notizen und eigene Felder lassen sich bearbeiten und entfernen, eingefügte Bilder benennen und
  umbenennen; alle Änderungen gelten mit „Speichern“. Das Entfernen zusätzlich erkannter Felder wird bis zum
  „Speichern“ nur vorgemerkt (rückgängig möglich); Benutzername und Passwort lassen sich nicht mehr entfernen. Speichern
  nur von Ergänzungen lässt das Popup nicht mehr im Bearbeiten-Modus.
- Einfügen aus der Zwischenablage per Knopf statt globalem Strg+V; die optionale Berechtigung für die Zwischenablage
  wird in den Einstellungen erteilt. Bearbeiten eines Eintrags behält dessen Adressen und Felder und zeigt nicht mehr
  die Warnung „andere Website“.
- Speichern: dieselbe Regel für den Benutzernamen wie beim Ausfüllen (kein „vollständiger Name“ mehr als Benutzername),
  der Name der Website als Titel des Eintrags.
- Liste der passenden Anmeldungen: Breite nach dem längsten Eintrag, vollständiger Text als Tooltip.
- Einmalcodes: kein Ausfüllen in versteckte Felder (z. B. in einem zugeklappten Bereich), derselbe Code wird auf einer
  Seite nie zweimal automatisch ausgefüllt (Seiten, die selbst absenden und neu laden, laufen nicht mehr im Kreis),
  später erscheinende Codefelder (aufgeklappter Bereich, Dialog) werden gefunden, und das Feldsymbol erscheint auch bei
  Codefeldern über gezeichneten Ziffernkästchen. Ein gefundener, aber nicht gespeicherter Zwei-Faktor-Schlüssel wird
  beim Öffnen des Popups erneut angeboten.
- Tooltips an allen Symbolknöpfen, fehlende Texte in den Einstellungen ergänzt.
- Die Erweiterung braucht Plugin 1.0.7 (neue Funktionen für Anhänge und Notizen); ältere Plugins bekommen den
  Update-Hinweis.

## 1.0.6 – 2026-10-22

- Google Chrome: Das Plugin akzeptiert die KeePassFerry-Erweiterung aus dem Chrome Web Store; das Setup bietet an, auch
  ihre Store-Seite für Chrome zu öffnen.
- Das Manifest der Erweiterung nutzt Pfade ohne führendes `./` (vom Chrome Web Store verlangt).

## 1.0.5 – 2026-10-22

- KeePass zeigt überall KeePassFerry statt Kee: neues Optionen-Fenster (Speicherverhalten, gekoppelte Browser mit
  „Kopplung entfernen“, Version und Update-Prüfung), Reiter für Eintrag, Gruppe und Datenbank sowie Dialoge auf Deutsch
  und Englisch mit KeePassFerry-Symbolen. Der Gruppen-Reiter gibt eine Gruppe für den Browser frei; die oberste Gruppe
  freizugeben bedeutet die ganze Datenbank. Sicherungen erzeugter Passwörter landen in „KeePassFerry – erzeugte
  Passwörter“.
- Die nicht erreichbare Kee-Anmeldung (SRP), Kee-Willkommens- und Neue-Datenbank-Dialoge und -Orte entfernt;
  Verbindungen werden nur über den gekoppelten, verschlüsselten Kanal angenommen. Plugin-Einstellungen nutzen eigene
  Schlüssel `KeePassFerry.*`.
- Die eigene Update-Prüfung von KeePass prüft die Signatur von `version.txt` (Release-Schlüssel).
- Setup: startet KeePass nach der Installation wieder (auch bei Updates mit einem Klick); Deinstallationsprogramm im
  Plugin-Ordner mit KeePassFerry-Symbol.
- Erweiterung: ungenutzte Kee-Dateien, Stile und Texte entfernt, eine Berechtigung weniger (`unlimitedStorage`),
  kleineres Paket (ohne Source-Maps); die Unit-Tests laufen wieder.

## 1.0.4 – 2026-10-22

- Windows-Setup (`KeePassFerry-Setup.exe`): findet KeePass, installiert das Plugin nach `Plugins\KeePassFerry`, beendet
  und startet KeePass bei Bedarf neu und bietet an, für jeden installierten Browser die Store-Seite der Erweiterung zu
  öffnen.
- KeePass-Menü „KeePassFerry“ mit „Optionen …“ und „Nach Updates suchen …“; die eigene Update-Prüfung von KeePass kennt
  jetzt KeePassFerry.
- Das Plugin meldet der Erweiterung seine Version. Ist das Plugin älter als die Erweiterung (der Store aktualisiert nur
  die Erweiterung), zeigt das Popup einen Hinweis mit „Jetzt aktualisieren“: Das Plugin lädt das Setup aus dem
  GitHub-Release und installiert es nur, wenn die Prüfsummenliste mit dem KeePassFerry-Release-Schlüssel signiert ist
  (RSA 3072, offline aufbewahrt), eine neuere als die installierte Version nennt und zur geladenen Datei passt. Downloads
  folgen Weiterleitungen nur über HTTPS zu github.com und githubusercontent.com. Releases werden erst nach dem Signieren
  veröffentlicht.
- Willkommensseite mit Download-Knopf für das Setup und aktualisierten Installationsschritten.
- Einstellungen: neue Symbole und Farben, passend zum Popup.

## 1.0.3 – 2026-10-22

- Neuer Einstellungsabschnitt „KeePassFerry“: Einmalcodes automatisch ausfüllen, Zwei-Faktor-Einrichtung erkennen,
  Passkeys mit KeePassFerry, Symbole in Eingabefeldern, gesperrte Datenbank sofort entsperren (standardmäßig aus),
  Passwortspeicherung von Edge ausschalten (bisher immer an).
- Einmalcodes werden nicht mehr in Felder für Codes per SMS, E-Mail oder WhatsApp ausgefüllt (erkannt am Seitentext);
  über das Symbol lässt sich der App-Code weiterhin auf Wunsch eintragen.
- Dialog für die Netzwerkanmeldung neu gestaltet; die Installationsseite nutzt das neue Design.
- Keine „Was ist neu“-Seite mehr nach Updates (die alte Kee-Seite warb für Kee Vault).
- Übrig gebliebene Kee-Vault-Anbindung, SRP-Kopplung und alte Kee-Seiten entfernt; die Symbolleiste blinkt beim
  Speicherangebot nicht mehr (der Seitenhinweis ersetzt das).

## 1.0.2 – 2026-10-21

- Neues Popup-Design: eine flache Fläche, Eintragszeilen statt Karten, einheitliche Tabler-Symbole, kompakte Hinweise,
  Aktionen in der Fußleiste; Bearbeiten und Gruppenwahl als eigene Seiten mit fester Speichern-Leiste; neu gestalteter
  Passwort-Generator und Dialog für die Zwei-Faktor-Einrichtung. Helles und dunkles Design.
- Eintrag bearbeiten: Wiederherstellungscode, Zwei-Faktor-Schlüssel, Notiz, eigenes Feld oder Bild (Einfügen mit
  Strg+V) hinzufügen; zusätzliche Felder und Anhänge auflisten und entfernen; alles gilt mit einem einzigen „Speichern“.
- Popup: „In Seite eintragen“ neben Kopieren für Benutzername, Passwort und Einmalcode.
- Erkennung der Anmeldefelder wie in Chromium: `autocomplete`, das letzte Textfeld vor dem Passwortfeld oder ein
  einzelnes anmeldeartiges Feld im ersten Schritt mehrstufiger Anmeldungen. Keine Feldsymbole mehr in Namens-, IBAN-
  oder Einstellungsfeldern; kein Speicherangebot für Formulare ohne Passwort.
- Gesperrte Datenbank: keine automatische Windows-Hello-Abfrage mehr. Anmelde- und Codefelder zeigen ein
  Schloss-Symbol; ein Klick darauf oder auf das Symbol in der Symbolleiste entsperrt und füllt dann aus. Das Symbol in
  der Symbolleiste zeigt dasselbe Schloss.
- Einmalcodes: geteilte Codekästchen (eine Ziffer je Feld) werden ausgefüllt, mit dem Gültigkeitsring daneben; der Code
  des richtigen Kontos, wenn sich mehrere Konten eine Website teilen; QR-Codes in iframes werden erkannt; Tooltip mit
  laufender Zeit.
- Feldsymbole halten Abstand zu Knöpfen der Website (z. B. Passwort anzeigen) und verschwinden, wenn ein Dialog oder
  eine Leiste sie verdeckt.
- Behoben: Das Popup zeigte nach dem Bearbeiten eines Eintrags alte Daten.
- Store-Eintrag auf Deutsch und Englisch; veraltete Kee-Übersetzungen entfernt.
- Plugin: neue Funktionen zum Hinzufügen von Textfeldern, Auflisten und Entfernen von Feldern und Anhängen (mit
  Chronik des Eintrags).

## 1.0.1 – 2026-10-21

- Plugin: Die Erweiterung aus Microsoft Edge Add-ons darf sich verbinden (ID `ghkhbdnhojpeibdjdlgojfdjhedapmhg`),
  zusätzlich zur entpackten Entwicklungsfassung. Diese Plugin-Version vor der Erweiterung aus dem Store installieren.

## 1.0.0 – 2026-10-21

Erste Version von KeePassFerry (Fork von Kee 4.1 und KeePassRPC 2.0.2).

- Native Messaging und eine Named Pipe je Benutzer statt eines WebSocket-Ports; nur der mitgelieferte Host darf sich
  verbinden.
- Neuer sicherer Kanal: ECDH P-256, HKDF-SHA-256, AES-256-GCM, Schutz gegen Wiedereinspielen, Kopplung mit einem
  sechsstelligen Code, der in KeePass bestätigt wird. Kopplung in den Einstellungen zurücksetzen.
- Einmalcodes (TOTP, RFC 6238; `otpauth://` und KeePass-Felder `TimeOtp-*`): automatisches Ausfüllen, schwebendes
  Symbol mit Gültigkeitsring, Kopieren im Popup, Einrichtung aus QR-Code oder Schlüssel in den richtigen vorhandenen
  Eintrag.
- Passkeys (WebAuthn, ES256) in KeePassXC-kompatiblen Feldern gespeichert, bevorzugt im vorhandenen Anmeldeeintrag;
  WebAuthn Signal API (entfernte Passkeys, umbenannte Konten).
- Entsperren im Hintergrund: Eine Anmeldeseite, ein Klick auf das Symbol oder ein Feldsymbol löst nur die
  Windows-Hello-Abfrage aus, im Vordergrund und mit Fokus.
- Die Auswahl eines Eintrags unter mehreren Treffern füllt Benutzername und Passwort aus.
- Mit Strg+V eingefügte Bildschirmfotos werden komprimiert und als Anhang des Eintrags gespeichert.
- Kein Speicherangebot, wenn die abgeschickten Daten schon in KeePass stehen (auch bei mehrstufigen Anmeldungen).
- Popup, Einstellungen, Liste der passenden Anmeldungen und Dialoge neu gestaltet; helles und dunkles Design; Texte auf
  Deutsch und Englisch.
- Optionales Diagnoseprotokoll (ohne Geheimnisse).
