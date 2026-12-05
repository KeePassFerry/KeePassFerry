; KeePassFerry – Installationsprogramm für das KeePass-Plugin (Inno Setup 6)
; Baut die Release-Action: iscc /DAppVersion=1.2.3 /DSourceDir=..\release\KeePassFerry installer\KeePassFerry.iss
; Kopiert das Plugin nach <KeePass>\Plugins\KeePassFerry. KeePass wird über den Restart Manager beendet und
; danach vom Setup wieder gestartet (als normaler Benutzer), sofern es vorher lief.
; Kein Deinstallationsprogramm, kein Eintrag unter "Apps"/"Programme und Features" (wie bei KeeLiveSync): entfernt wird
; das Plugin wie jedes KeePass-Plugin durch Löschen des Ordners Plugins\KeePassFerry. Den Eintrag früherer Versionen
; entfernt das Setup (CurStepChanged).

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\KeePassFerry"
#endif
; Store-Seiten der Erweiterung; leer = (noch) nicht im Store, Häkchen erscheint dann nicht
#define EdgeStoreUrl "https://microsoftedge.microsoft.com/addons/detail/ghkhbdnhojpeibdjdlgojfdjhedapmhg"
#define ChromeStoreUrl "https://chromewebstore.google.com/detail/fhciciajogahdkbmeliechblahlhpmga"
#define FirefoxStoreUrl "https://addons.mozilla.org/firefox/addon/keepassferry/"

[Setup]
AppId={{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}
AppName=KeePassFerry
AppVersion={#AppVersion}
AppVerName=KeePassFerry {#AppVersion}
AppPublisher=KeePassFerry
AppPublisherURL=https://github.com/KeePassFerry/KeePassFerry
AppSupportURL=https://github.com/KeePassFerry/KeePassFerry/issues
AppUpdatesURL=https://github.com/KeePassFerry/KeePassFerry/releases
; {app} ist der KeePass-Ordner (installiert oder portabel); das Plugin landet in {app}\Plugins\KeePassFerry
DefaultDirName={code:DefaultKeePassDir}
AppendDefaultDirName=no
DirExistsWarning=no
DisableProgramGroupPage=yes
; Ordnerwahl immer zeigen (auch bei einem Update): dort sitzt „Installieren“
DisableDirPage=no
Uninstallable=no
CreateUninstallRegKey=no
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.dll
; KeePass meldet sich nicht beim Restart Manager an; den Neustart übernimmt [Run] (StartKeePass)
RestartApplications=no
OutputDir=..\release
OutputBaseFilename=KeePassFerry-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Standardgröße wie klassische Setups (modern ist sonst größer)
WizardSizePercent=100
; Startseite im Stil der Abschlussseite (großes Logo links); „Installieren“ sitzt auf der Ordnerwahl,
; die Seite „Bereit zur Installation“ entfällt (Aufbau wie beim Setup von KeeLiveSync)
DisableWelcomePage=no
DisableReadyPage=yes
SetupIconFile=..\branding\keepassferry.ico
; Logo (erzeugt mit tools/make-setup-images.ps1); Inno wählt je Anzeigegröße das passende Bild
WizardImageFile=wizard-202x386.png,wizard-336x643.png,wizard-430x824.png
WizardSmallImageFile=wizard-small-58.png,wizard-small-97.png,wizard-small-124.png
VersionInfoVersion={#AppVersion}
VersionInfoProductName=KeePassFerry

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
de.WelcomeLabel1=KeePassFerry {#AppVersion} installieren
de.WelcomeLabel2=Das Setup installiert KeePassFerry {#AppVersion} als Plugin in KeePass. Damit füllt die Browser-Erweiterung KeePassFerry Anmeldungen aus deiner KeePass-Datenbank aus.%n%nLäuft KeePass gerade, wird es dafür kurz geschlossen. Am Ende kannst du KeePass wieder starten.
de.ClickNext=
de.WizardSelectDir=KeePass-Ordner auswählen
de.SelectDirDesc=In welchem Ordner ist KeePass installiert?
de.SelectDirLabel3=KeePassFerry wird im Plugin-Ordner von KeePass installiert.
de.SelectDirBrowseLabel=Der Ordner deines KeePass ist bereits eingetragen. Verwendest du ein anderes, zum Beispiel eine portable Version, wähle über „Durchsuchen“ den Ordner mit KeePass.exe.
de.PreparingDesc=Das Setup bereitet die Installation von KeePassFerry vor.
de.ApplicationsFound=KeePass ist geöffnet. Damit KeePassFerry installiert werden kann, muss KeePass geschlossen werden.
de.ApplicationsFound2=KeePass ist geöffnet. Damit KeePassFerry installiert werden kann, muss KeePass geschlossen werden.
de.CloseApplications=KeePass &automatisch schließen
de.DontCloseApplications=KeePass &nicht schließen
de.InstallingLabel=KeePassFerry wird installiert …
de.FinishedHeadingLabel=KeePassFerry ist installiert
de.FinishedLabelNoIcons=KeePassFerry {#AppVersion} ist jetzt in KeePass installiert.
de.FinishedLabel=KeePassFerry {#AppVersion} ist jetzt in KeePass installiert.
de.ClickFinish=Klicke auf „Fertigstellen“, um das Setup zu beenden.
en.WelcomeLabel1=Install KeePassFerry {#AppVersion}
en.WelcomeLabel2=Setup installs KeePassFerry {#AppVersion} as a plugin in KeePass. With it, the KeePassFerry browser extension fills in sign-ins from your KeePass database.%n%nIf KeePass is running, it is closed briefly for this. At the end you can start KeePass again.
en.ClickNext=
en.WizardSelectDir=Select the KeePass folder
en.SelectDirDesc=Where is KeePass installed?
en.SelectDirLabel3=KeePassFerry is installed into the plugin folder of KeePass.
en.SelectDirBrowseLabel=The folder of your KeePass is already filled in. If you use a different one, for example a portable version, click Browse and select the folder containing KeePass.exe.
en.PreparingDesc=Setup is preparing to install KeePassFerry.
en.ApplicationsFound=KeePass is open. KeePass has to be closed so that KeePassFerry can be installed.
en.ApplicationsFound2=KeePass is open. KeePass has to be closed so that KeePassFerry can be installed.
en.CloseApplications=&Close KeePass automatically
en.DontCloseApplications=&Do not close KeePass
en.InstallingLabel=Installing KeePassFerry …
en.FinishedHeadingLabel=KeePassFerry is installed
en.FinishedLabelNoIcons=KeePassFerry {#AppVersion} is now installed in KeePass.
en.FinishedLabel=KeePassFerry {#AppVersion} is now installed in KeePass.
en.ClickFinish=Click Finish to exit Setup.

[CustomMessages]
de.NoKeePassExe=In diesem Ordner gibt es keine KeePass.exe. Bitte wähle den KeePass-Ordner.
en.NoKeePassExe=There is no KeePass.exe in this folder. Please select the KeePass folder.
de.FinishHint=Beim ersten Verbinden zeigen KeePass und der Browser denselben sechsstelligen Code – bestätige ihn in KeePass.
en.FinishHint=When connecting for the first time, KeePass and the browser show the same six-digit code – confirm it in KeePass.

de.TargetFolder=Zielordner:%n%1
en.TargetFolder=Target folder:%n%1

de.StartKeePass=KeePass wieder starten
en.StartKeePass=Start KeePass again

de.AddToEdge=Erweiterung in Microsoft Edge hinzufügen
en.AddToEdge=Add the extension to Microsoft Edge
de.AddToChrome=Erweiterung in Google Chrome hinzufügen
en.AddToChrome=Add the extension to Google Chrome
de.AddToFirefox=Erweiterung in Firefox hinzufügen
en.AddToFirefox=Add the extension to Firefox

[InstallDelete]
; Bis 1.0.14 mitgeliefert, die Public Suffix List ist jetzt im Plugin eingebettet
Type: files; Name: "{app}\Plugins\KeePassFerry\DomainPublicSuffix.dll"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}\Plugins\KeePassFerry"; Flags: ignoreversion recursesubdirs

[Run]
; KeePass wieder starten, wenn es vor der Installation lief (auch beim stillen Update aus dem Plugin)
Filename: "{app}\KeePass.exe"; Description: "{cm:StartKeePass}"; Flags: postinstall nowait runasoriginaluser; Check: KeePassWasRunning
; Letzte Seite: je installiertem Browser ein Häkchen; öffnet die Store-Seite der Erweiterung in genau diesem Browser (als normaler Benutzer)
Filename: "{code:BrowserExe|msedge}"; Parameters: """{#EdgeStoreUrl}"""; Description: "{cm:AddToEdge}"; Flags: postinstall nowait skipifsilent runasoriginaluser; Check: OfferBrowser('msedge', '{#EdgeStoreUrl}')
Filename: "{code:BrowserExe|chrome}"; Parameters: """{#ChromeStoreUrl}"""; Description: "{cm:AddToChrome}"; Flags: postinstall nowait skipifsilent runasoriginaluser; Check: OfferBrowser('chrome', '{#ChromeStoreUrl}')
Filename: "{code:BrowserExe|firefox}"; Parameters: """{#FirefoxStoreUrl}"""; Description: "{cm:AddToFirefox}"; Flags: postinstall nowait skipifsilent runasoriginaluser unchecked; Check: OfferBrowser('firefox', '{#FirefoxStoreUrl}')

[Code]
const
  OldUninstallKey = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}_is1';

var
  KeePassRunningAtStart: Boolean;
  TargetLabel: TNewStaticText;

// Läuft KeePass.exe gerade? (WMI; bei Fehlern: nein)
function IsKeePassRunning: Boolean;
var
  Locator, Service, Processes: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''KeePass.exe''');
    Result := Processes.Count > 0;
  except
  end;
end;

// Der Restart Manager prüft nur Dateien, die das Setup ersetzt; bei der Erstinstallation hält KeePass keine davon
// offen. Daher KeePass.exe des gewählten Ordners zusätzlich anmelden (nur dieses KeePass, keine portablen aus
// anderen Ordnern). Inno ruft das nach der Ordnerwahl auf, {app} steht dann fest. Wie KeeLiveSync (8dc197a)
procedure RegisterExtraCloseApplicationsResources;
begin
  RegisterExtraCloseApplicationsResource(False, ExpandConstant('{app}\KeePass.exe'));
end;

// Vor dem Beenden durch den Restart Manager merken, ob KeePass lief
function InitializeSetup: Boolean;
begin
  KeePassRunningAtStart := IsKeePassRunning;
  Result := True;
end;

// Eintrag einer früheren Version (bis 1.0.47) unter "Apps" entfernen, nur über die eigene AppId. Das zugehörige
// Deinstallationsprogramm wird nur gelöscht, wenn es laut diesem Eintrag im Plugin-Ordner oder (bis 1.0.4) im
// KeePass-Ordner dieser Installation liegt und "unins…" heißt; KeePass' eigenes unins000.exe steht nie im Eintrag.
procedure RemoveOldEntry(RootKey: Integer);
var
  Value, Old, Dir: String;
begin
  if not RegKeyExists(RootKey, OldUninstallKey) then Exit;
  if RegQueryStringValue(RootKey, OldUninstallKey, 'UninstallString', Value) then
  begin
    Old := RemoveQuotes(Value);
    Dir := RemoveBackslash(ExtractFileDir(Old));
    if ((CompareText(Dir, ExpandConstant('{app}\Plugins\KeePassFerry')) = 0) or
        (CompareText(Dir, RemoveBackslash(ExpandConstant('{app}'))) = 0)) and
       (Pos('unins', Lowercase(ExtractFileName(Old))) = 1) then
    begin
      DeleteFile(Old);
      DeleteFile(ChangeFileExt(Old, '.dat'));
      DeleteFile(ChangeFileExt(Old, '.msg'));
    end;
  end;
  if RegDeleteKeyIncludingSubkeys(RootKey, OldUninstallKey) then Log('Alter Apps-Eintrag entfernt');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then Exit;
  RemoveOldEntry(HKLM32);
  if IsWin64 then RemoveOldEntry(HKLM64);
  RemoveOldEntry(HKCU);
end;

function KeePassWasRunning: Boolean;
begin
  Result := KeePassRunningAtStart;
end;

// Ordner der ersten laufenden KeePass.exe (WMI), sonst leer
function RunningKeePassDir: String;
var
  Locator, Service, Processes, Process: Variant;
  I: Integer;
begin
  Result := '';
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ExecutablePath FROM Win32_Process WHERE Name = ''KeePass.exe''');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      if (Result = '') and not VarIsNull(Process.ExecutablePath) then Result := ExtractFileDir(Process.ExecutablePath);
    end;
  except
  end;
end;

// Vorschlag wie bei KeeLiveSync: laufendes KeePass (auch portabel), sonst die Installation von KeePass
// (Inno-Setup-Eintrag von KeePass), sonst der Standardpfad. Bei einem Update gilt der Ordner der letzten Installation.
function DefaultKeePassDir(Param: String): String;
var
  Dir: String;
begin
  Result := RunningKeePassDir;
  if (Result <> '') and FileExists(AddBackslash(Result) + 'KeePass.exe') then Exit;
  Result := '';
  if RegQueryStringValue(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KeePassPasswordSafe2_is1', 'InstallLocation', Dir) or
     RegQueryStringValue(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\KeePassPasswordSafe2_is1', 'InstallLocation', Dir) or
     RegQueryStringValue(HKCU, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KeePassPasswordSafe2_is1', 'InstallLocation', Dir) then
    Result := RemoveBackslashUnlessRoot(Dir);
  if (Result = '') or not FileExists(AddBackslash(Result) + 'KeePass.exe') then
  begin
    if FileExists(ExpandConstant('{commonpf}\KeePass Password Safe 2\KeePass.exe')) then
      Result := ExpandConstant('{commonpf}\KeePass Password Safe 2')
    else if FileExists(ExpandConstant('{commonpf32}\KeePass Password Safe 2\KeePass.exe')) then
      Result := ExpandConstant('{commonpf32}\KeePass Password Safe 2')
    else
      Result := ExpandConstant('{commonpf}\KeePass Password Safe 2');
  end;
end;

// Pfad eines installierten Browsers über "App Paths" (msedge, chrome, firefox); leer, wenn nicht installiert
function BrowserExe(Name: String): String;
var
  Path: String;
begin
  Result := '';
  if RegQueryStringValue(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\' + Name + '.exe', '', Path) or
     RegQueryStringValue(HKCU, 'SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\' + Name + '.exe', '', Path) then
  begin
    Path := RemoveQuotes(Path);
    if FileExists(Path) then Result := Path;
  end;
end;

function OfferBrowser(Name, StoreUrl: String): Boolean;
begin
  Result := (StoreUrl <> '') and (BrowserExe(Name) <> '');
end;

// Unter dem Ordnerfeld steht, wohin das Plugin genau kommt; folgt jeder Änderung des Felds
procedure UpdateTargetLabel(Sender: TObject);
begin
  TargetLabel.Caption := FmtMessage(CustomMessage('TargetFolder'), [AddBackslash(WizardForm.DirEdit.Text) + 'Plugins\KeePassFerry']);
end;

procedure InitializeWizard;
begin
  TargetLabel := TNewStaticText.Create(WizardForm);
  TargetLabel.Parent := WizardForm.SelectDirPage;
  TargetLabel.Left := WizardForm.DirEdit.Left;
  TargetLabel.Top := WizardForm.DirEdit.Top + WizardForm.DirEdit.Height + ScaleY(8);
  TargetLabel.Width := WizardForm.DirBrowseButton.Left + WizardForm.DirBrowseButton.Width - WizardForm.DirEdit.Left;
  TargetLabel.AutoSize := False;
  TargetLabel.WordWrap := True;
  TargetLabel.Height := ScaleY(30);
  TargetLabel.Font.Color := clGrayText;
  WizardForm.DirEdit.OnChange := @UpdateTargetLabel;
  UpdateTargetLabel(nil);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  // Ohne Seite „Bereit zur Installation“ startet die Ordnerwahl die Installation
  if CurPageID = wpSelectDir then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall);
  if CurPageID = wpFinished then
  begin
    // Inno setzt den Text erst beim Anzeigen der Seite: dann den Hinweis zum ersten Verbinden vor „Klicke auf …“ einfügen
    WizardForm.FinishedLabel.Caption := SetupMessage(msgFinishedLabel) + #13#10#13#10 + CustomMessage('FinishHint') + #13#10#13#10 + SetupMessage(msgClickFinish);
    WizardForm.AdjustLabelHeight(WizardForm.FinishedLabel);
    WizardForm.RunList.Top := WizardForm.FinishedLabel.Top + WizardForm.FinishedLabel.Height + ScaleY(12);
    // „Abbrechen“ ist auf der Abschlussseite ausgeblendet: „Fertigstellen“ an den rechten Rand
    WizardForm.NextButton.Left := WizardForm.CancelButton.Left + WizardForm.CancelButton.Width - WizardForm.NextButton.Width;
  end;
end;

// Nur in einen Ordner mit KeePass.exe installieren
function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and not FileExists(AddBackslash(WizardDirValue) + 'KeePass.exe') then
  begin
    MsgBox(CustomMessage('NoKeePassExe'), mbError, MB_OK);
    Result := False;
  end;
end;
