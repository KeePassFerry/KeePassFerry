; KeePassFerry – Installationsprogramm für das KeePass-Plugin (Inno Setup 6)
; Baut die Release-Action: iscc /DAppVersion=1.2.3 /DSourceDir=..\release\KeePassFerry installer\KeePassFerry.iss
; Kopiert das Plugin nach <KeePass>\Plugins\KeePassFerry. KeePass wird über den Restart Manager beendet und
; danach vom Setup wieder gestartet (als normaler Benutzer), sofern es vorher lief. Beim Deinstallieren werden auch die Native-Messaging-Einträge des Plugins entfernt.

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
UsePreviousAppDir=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.dll
; KeePass meldet sich nicht beim Restart Manager an; den Neustart übernimmt [Run] (StartKeePass)
RestartApplications=no
OutputDir=..\release
OutputBaseFilename=KeePassFerry-Setup-{#AppVersion}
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
; Deinstallationsprogramm im Plugin-Ordner, nicht neben dem von KeePass; es trägt das KeePassFerry-Symbol
UninstallFilesDir={app}\Plugins\KeePassFerry
UninstallDisplayIcon={uninstallexe}
UninstallDisplayName=KeePassFerry (KeePass-Plugin)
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
de.ApplicationsFound=KeePass verwendet KeePassFerry gerade. Damit das Plugin ersetzt werden kann, muss KeePass geschlossen werden.
de.ApplicationsFound2=KeePass verwendet KeePassFerry gerade. Damit das Plugin ersetzt werden kann, muss KeePass geschlossen werden.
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
en.ApplicationsFound=KeePass is using KeePassFerry. KeePass has to be closed so that the plugin can be replaced.
en.ApplicationsFound2=KeePass is using KeePassFerry. KeePass has to be closed so that the plugin can be replaced.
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

de.CloseKeePassForUninstall=KeePass läuft noch und verwendet KeePassFerry. KeePass wird jetzt beendet; bei ungespeicherten Änderungen fragt KeePass nach.
en.CloseKeePassForUninstall=KeePass is still running and uses KeePassFerry. KeePass will now be closed; KeePass asks about unsaved changes.
de.KeePassStillRunning=KeePass läuft weiterhin. Speichere und beende KeePass und klicke auf „Wiederholen“. Mit „Abbrechen“ werden die übrigen Dateien erst nach einem Neustart entfernt.
en.KeePassStillRunning=KeePass is still running. Save and close KeePass, then click Retry. If you click Cancel, the remaining files are removed after a restart.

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

[UninstallDelete]
Type: dirifempty; Name: "{app}\Plugins\KeePassFerry"

[Code]
var
  KeePassRunningAtStart: Boolean;
  TargetLabel: TNewStaticText;
  PreviousUninstaller: String;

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

// Deinstallationsprogramm einer früheren Installation (laut Registry), sonst leer
function RegisteredUninstaller: String;
var
  Key, Value: String;
begin
  Result := '';
  Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}_is1';
  if RegQueryStringValue(HKLM, Key, 'UninstallString', Value) or
     RegQueryStringValue(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}_is1', 'UninstallString', Value) or
     RegQueryStringValue(HKCU, Key, 'UninstallString', Value) then
    Result := RemoveQuotes(Value);
end;

// Vor dem Beenden durch den Restart Manager merken, ob KeePass lief
function InitializeSetup: Boolean;
begin
  KeePassRunningAtStart := IsKeePassRunning;
  PreviousUninstaller := RegisteredUninstaller;
  Result := True;
end;

// Versionen bis 1.0.4 legten das Deinstallationsprogramm in den KeePass-Ordner (unins001.exe o. ä.).
// Nur genau dieses, laut Registry unser eigenes, wird entfernt; das von KeePass (unins000.exe) bleibt unberührt.
procedure CurStepChanged(CurStep: TSetupStep);
var
  Old: String;
begin
  if CurStep <> ssPostInstall then Exit;
  // InstallLocation wäre sonst der KeePass-Ordner ({app}); Deinstallations-Werkzeuge wie HiBit oder Revo bieten
  // diesen Ordner danach als "Reste" zum Löschen an. "Inno Setup: App Path" bleibt {app} (für Updates).
  RegWriteStringValue(HKA, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}_is1',
    'InstallLocation', ExpandConstant('{app}\Plugins\KeePassFerry\'));
  Old := PreviousUninstaller;
  if (Old = '') or (CompareText(Old, ExpandConstant('{uninstallexe}')) = 0) then Exit;
  if CompareText(RemoveBackslash(ExtractFileDir(Old)), RemoveBackslash(ExpandConstant('{app}'))) <> 0 then Exit;
  if Pos('unins', Lowercase(ExtractFileName(Old))) <> 1 then Exit;
  DeleteFile(Old);
  DeleteFile(ChangeFileExt(Old, '.dat'));
  DeleteFile(ChangeFileExt(Old, '.msg'));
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

// Laufende Prozesse "Name" aus dem Ordner Dir zählen, mit Terminate dabei beenden (WMI; bei Fehlern: 0)
function ProcessesIn(Name, Dir: String; Terminate: Boolean): Integer;
var
  Locator, Service, Processes, Process: Variant;
  I: Integer;
begin
  Result := 0;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ExecutablePath FROM Win32_Process WHERE Name = ''' + Name + '''');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      if not VarIsNull(Process.ExecutablePath) then
        if CompareText(ExtractFileDir(Process.ExecutablePath), RemoveBackslash(Dir)) = 0 then
        begin
          Result := Result + 1;
          if Terminate then Process.Terminate();
        end;
    end;
  except
  end;
end;

// Unmittelbar vor dem Löschen (nach der Rückfrage "Sind Sie sicher"): KeePass beenden, sonst sind die Plugin-DLLs
// geladen und bleiben bis zum Neustart liegen. "--exit-all" schließt KeePass wie über "Beenden" (Rückfrage bei
// ungespeicherten Änderungen). Den Verbindungs-Helfer startet der Browser, er läuft auch ohne KeePass weiter.
procedure CloseKeePassAndHost;
var
  Dir: String;
  ResultCode, Waited: Integer;
begin
  Dir := ExpandConstant('{app}');
  if ProcessesIn('KeePass.exe', Dir, False) > 0 then
  begin
    if not UninstallSilent then MsgBox(CustomMessage('CloseKeePassForUninstall'), mbInformation, MB_OK);
    repeat
      Exec(AddBackslash(Dir) + 'KeePass.exe', '--exit-all', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
      Waited := 0;
      while (ProcessesIn('KeePass.exe', Dir, False) > 0) and (Waited < 30) do
      begin
        Sleep(1000);
        Waited := Waited + 1;
      end;
    until (ProcessesIn('KeePass.exe', Dir, False) = 0) or UninstallSilent or
          (MsgBox(CustomMessage('KeePassStillRunning'), mbError, MB_RETRYCANCEL) <> IDRETRY);
  end;
  ProcessesIn('KeePassFerryHost.exe', ExpandConstant('{app}\Plugins\KeePassFerry'), True);
end;

// Beim Deinstallieren die Registrierung des Native-Messaging-Hosts (vom Plugin angelegt) entfernen
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then CloseKeePassAndHost;
  if CurUninstallStep = usPostUninstall then
  begin
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Microsoft\Edge\NativeMessagingHosts\keepassferry');
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Google\Chrome\NativeMessagingHosts\keepassferry');
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Mozilla\NativeMessagingHosts\keepassferry');
    DeleteFile(ExpandConstant('{localappdata}\KeePassFerry\keepassferry.chromium.json'));
    DeleteFile(ExpandConstant('{localappdata}\KeePassFerry\keepassferry.firefox.json'));
  end;
end;
