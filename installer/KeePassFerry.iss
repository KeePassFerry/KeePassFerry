; KeePassFerry – Installationsprogramm für das KeePass-Plugin (Inno Setup 6)
; Baut die Release-Action: iscc /DAppVersion=1.2.3 /DSourceDir=..\release\KeePassFerry installer\KeePassFerry.iss
; Kopiert das Plugin nach <KeePass>\Plugins\KeePassFerry. Das KeePass des gewählten Ordners in dieser Windows-Sitzung
; beendet das Setup selbst (Seite „KeePass schließen“) und startet es danach wieder (als normaler Benutzer). Dateien, die
; ein KeePass oder Host in einer anderen Sitzung (anderer Benutzer) noch geladen hat, werden umbenannt statt ersetzt.
; Kein Deinstallationsprogramm, kein Eintrag unter "Apps"/"Programme und Features" (wie bei KeeLiveSync): entfernt wird
; das Plugin wie jedes KeePass-Plugin durch Löschen des Ordners Plugins\KeePassFerry. Den Eintrag früherer Versionen
; entfernt das Setup (CurStepChanged).

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\KeePassFerry"
#endif
; Älteste KeePass-Version, die das Plugin lädt: die Version, gegen die es gebaut wird. Gleich halten mit KEEPASS_VERSION in
; .github/workflows/release.yml, MIN_KEEPASS_VERSION in extension/src/common/FeatureFlags.ts und der README
#define MinKeePass "2.61.1"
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
; Die Anwendungserkennung des Setups (Restart Manager) schließt nichts, sobald ein KeePass in einer anderen
; Windows-Sitzung läuft; daher eigene Seite „KeePass schließen“ (ClosePage) wie KeeLiveSync. Neustart über [Run].
CloseApplications=no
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
; Windows-Sprache, sonst die erste: Englisch (#74; seit 1.0.48 ohne Programmeintrag merkt sich Inno die Sprache nicht mehr)
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
; Fehlende Texte kommen aus Default.isl; bei traditionellem Chinesisch nimmt Inno Englisch
Name: "zh"; MessagesFile: "compiler:Default.isl,ChineseSimplified.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[Messages]
de.WelcomeLabel1=KeePassFerry {#AppVersion} installieren
de.WelcomeLabel2=Das Setup installiert KeePassFerry {#AppVersion} als Plugin in KeePass. Damit füllt die Browser-Erweiterung KeePassFerry Anmeldungen aus deiner KeePass-Datenbank aus.%n%nLäuft KeePass gerade, wird es dafür kurz geschlossen. Am Ende kannst du KeePass wieder starten.
de.ClickNext=
de.WizardSelectDir=KeePass-Ordner auswählen
de.SelectDirDesc=In welchem Ordner ist KeePass installiert?
de.SelectDirLabel3=KeePassFerry wird im Plugin-Ordner von KeePass installiert.
de.SelectDirBrowseLabel=Der Ordner deines KeePass ist bereits eingetragen. Verwendest du ein anderes, zum Beispiel eine portable Version, wähle über „Durchsuchen“ den Ordner mit KeePass.exe.
de.PreparingDesc=Das Setup bereitet die Installation von KeePassFerry vor.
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
en.InstallingLabel=Installing KeePassFerry …
en.FinishedHeadingLabel=KeePassFerry is installed
en.FinishedLabelNoIcons=KeePassFerry {#AppVersion} is now installed in KeePass.
en.FinishedLabel=KeePassFerry {#AppVersion} is now installed in KeePass.
en.ClickFinish=Click Finish to exit Setup.
zh.WelcomeLabel1=安装 KeePassFerry {#AppVersion}
zh.WelcomeLabel2=安装程序会将 KeePassFerry {#AppVersion} 作为插件安装到 KeePass 中。借助此插件，浏览器扩展 KeePassFerry 可从你的 KeePass 数据库填充登录信息。%n%n如果 KeePass 正在运行，安装时会将其短暂关闭。完成后可以重新启动 KeePass。
zh.ClickNext=
zh.WizardSelectDir=选择 KeePass 文件夹
zh.SelectDirDesc=KeePass 安装在哪个文件夹中？
zh.SelectDirLabel3=KeePassFerry 将安装到 KeePass 的插件文件夹中。
zh.SelectDirBrowseLabel=已填入你的 KeePass 所在的文件夹。如果使用其他 KeePass（例如便携版），请点击“浏览”并选择包含 KeePass.exe 的文件夹。
zh.PreparingDesc=安装程序正在准备安装 KeePassFerry。
zh.InstallingLabel=正在安装 KeePassFerry…
zh.FinishedHeadingLabel=KeePassFerry 已安装
zh.FinishedLabelNoIcons=KeePassFerry {#AppVersion} 已安装到 KeePass 中。
zh.FinishedLabel=KeePassFerry {#AppVersion} 已安装到 KeePass 中。
zh.ClickFinish=点击“完成”退出安装程序。
it.WelcomeLabel1=Installa KeePassFerry {#AppVersion}
it.WelcomeLabel2=Il programma di installazione installa KeePassFerry {#AppVersion} come plugin in KeePass. In questo modo l'estensione del browser KeePassFerry inserisce gli accessi dal tuo database KeePass.%n%nSe KeePass è in esecuzione, verrà chiuso brevemente. Alla fine potrai riavviare KeePass.
it.ClickNext=
it.WizardSelectDir=Seleziona la cartella di KeePass
it.SelectDirDesc=In quale cartella è installato KeePass?
it.SelectDirLabel3=KeePassFerry viene installato nella cartella dei plugin di KeePass.
it.SelectDirBrowseLabel=La cartella del tuo KeePass è già inserita. Se ne usi un altro, ad esempio una versione portatile, fai clic su “Sfoglia” e seleziona la cartella che contiene KeePass.exe.
it.PreparingDesc=Il programma di installazione sta preparando l'installazione di KeePassFerry.
it.InstallingLabel=Installazione di KeePassFerry…
it.FinishedHeadingLabel=KeePassFerry è installato
it.FinishedLabelNoIcons=KeePassFerry {#AppVersion} è ora installato in KeePass.
it.FinishedLabel=KeePassFerry {#AppVersion} è ora installato in KeePass.
it.ClickFinish=Fai clic su “Fine” per uscire dal programma di installazione.

[CustomMessages]
de.NoKeePassExe=In diesem Ordner gibt es keine KeePass.exe. Bitte wähle den KeePass-Ordner.
en.NoKeePassExe=There is no KeePass.exe in this folder. Please select the KeePass folder.
zh.NoKeePassExe=此文件夹中没有 KeePass.exe。请选择 KeePass 文件夹。
it.NoKeePassExe=In questa cartella non c'è KeePass.exe. Seleziona la cartella di KeePass.
de.KeePassTooOld=Für diese Version von KeePassFerry wird KeePass %1 oder neuer benötigt. In diesem Ordner ist KeePass %2 installiert.%n%nBitte aktualisiere zuerst KeePass und starte das Setup danach erneut. Es wurde nichts verändert.
en.KeePassTooOld=This version of KeePassFerry requires KeePass %1 or newer. KeePass %2 is installed in this folder.%n%nPlease update KeePass first and then start the setup again. Nothing has been changed.
zh.KeePassTooOld=此版本的 KeePassFerry 需要 KeePass %1 或更高版本。此文件夹中安装的是 KeePass %2。%n%n请先更新 KeePass，然后重新启动安装程序。未做任何更改。
it.KeePassTooOld=Questa versione di KeePassFerry richiede KeePass %1 o successivo. In questa cartella è installato KeePass %2.%n%nAggiorna prima KeePass e poi avvia di nuovo il programma di installazione. Non è stato modificato nulla.
de.NeedsAdmin=Für diesen Ordner braucht das Setup Administratorrechte. Starte das Setup erneut und wähle „Installation für alle Benutzer“.
en.NeedsAdmin=Setup needs administrator rights for this folder. Start the setup again and choose "Install for all users".
zh.NeedsAdmin=安装到此文件夹需要管理员权限。请重新启动安装程序，并选择“为所有用户安装”。
it.NeedsAdmin=Per questa cartella servono i diritti di amministratore. Avvia di nuovo il programma di installazione e scegli l'installazione per tutti gli utenti.
de.FinishHint=Beim ersten Verbinden zeigen KeePass und der Browser denselben sechsstelligen Code – bestätige ihn in KeePass.
en.FinishHint=When connecting for the first time, KeePass and the browser show the same six-digit code – confirm it in KeePass.
zh.FinishHint=首次连接时，KeePass 和浏览器会显示相同的 6 位配对码 – 请在 KeePass 中确认。
it.FinishHint=Alla prima connessione KeePass e il browser mostrano lo stesso codice di sei cifre: confermalo in KeePass.

de.TargetFolder=Zielordner:%n%1
en.TargetFolder=Target folder:%n%1
zh.TargetFolder=目标文件夹：%n%1
it.TargetFolder=Cartella di destinazione:%n%1

de.KeePassOpen=KeePass ist geöffnet. Damit KeePass die neue Version von KeePassFerry lädt, muss es geschlossen werden (wie Datei → Beenden). Am Ende kannst du KeePass wieder starten.
en.KeePassOpen=KeePass is open. It has to be closed so that it loads the new version of KeePassFerry (like File → Exit). At the end you can start KeePass again.
zh.KeePassOpen=KeePass 已打开。必须将其关闭，KeePass 才能加载新版本的 KeePassFerry（相当于“文件 → 退出”）。完成后可以重新启动 KeePass。
it.KeePassOpen=KeePass è aperto. Deve essere chiuso per caricare la nuova versione di KeePassFerry (come File → Esci). Alla fine potrai riavviare KeePass.
de.KeePassClose=KeePass automatisch schließen
en.KeePassClose=Close KeePass automatically
zh.KeePassClose=自动关闭 KeePass
it.KeePassClose=Chiudi KeePass automaticamente
de.KeePassKeep=KeePass nicht schließen (die neue Version gilt ab dem nächsten Start von KeePass)
en.KeePassKeep=Do not close KeePass (the new version applies from the next start of KeePass)
zh.KeePassKeep=不关闭 KeePass（新版本将在下次启动 KeePass 时生效）
it.KeePassKeep=Non chiudere KeePass (la nuova versione vale dal prossimo avvio di KeePass)
de.KeePassStillOpen=KeePass ließ sich nicht schließen. Bitte beende KeePass (Datei → Beenden) und klicke auf „Zurück“ und erneut auf „Installieren“.
en.KeePassStillOpen=KeePass could not be closed. Please exit KeePass (File → Exit), then click Back and Install again.
zh.KeePassStillOpen=无法关闭 KeePass。请退出 KeePass（文件 → 退出），然后点击“上一步”并再次点击“安装”。
it.KeePassStillOpen=Impossibile chiudere KeePass. Esci da KeePass (File → Esci), poi fai clic su “Indietro” e di nuovo su “Installa”.

de.StartKeePass=KeePass wieder starten
en.StartKeePass=Start KeePass again
zh.StartKeePass=重新启动 KeePass
it.StartKeePass=Riavvia KeePass

de.AddToEdge=Erweiterung in Microsoft Edge hinzufügen
en.AddToEdge=Add the extension to Microsoft Edge
zh.AddToEdge=将扩展添加到 Microsoft Edge
it.AddToEdge=Aggiungi l'estensione a Microsoft Edge
de.AddToChrome=Erweiterung in Google Chrome hinzufügen
en.AddToChrome=Add the extension to Google Chrome
zh.AddToChrome=将扩展添加到 Google Chrome
it.AddToChrome=Aggiungi l'estensione a Google Chrome
de.AddToFirefox=Erweiterung in Firefox hinzufügen
en.AddToFirefox=Add the extension to Firefox
zh.AddToFirefox=将扩展添加到 Firefox
it.AddToFirefox=Aggiungi l'estensione a Firefox

[InstallDelete]
; Bis 1.0.14 mitgeliefert, die Public Suffix List ist jetzt im Plugin eingebettet
Type: files; Name: "{app}\Plugins\KeePassFerry\DomainPublicSuffix.dll"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}\Plugins\KeePassFerry"; Flags: ignoreversion recursesubdirs

[Run]
; KeePass wieder starten, wenn das Setup es beendet hat (auch im stillen Modus, den Plugins bis 1.0.51 beim Update nutzen)
Filename: "{app}\KeePass.exe"; Description: "{cm:StartKeePass}"; Flags: postinstall nowait runasoriginaluser; Check: KeePassWasRunning
; Letzte Seite der Erstinstallation: je installiertem Browser ein Häkchen; öffnet die Store-Seite der Erweiterung in genau diesem Browser (als normaler Benutzer)
Filename: "{code:BrowserExe|msedge}"; Parameters: """{#EdgeStoreUrl}"""; Description: "{cm:AddToEdge}"; Flags: postinstall nowait skipifsilent runasoriginaluser; Check: OfferBrowser('msedge', '{#EdgeStoreUrl}')
Filename: "{code:BrowserExe|chrome}"; Parameters: """{#ChromeStoreUrl}"""; Description: "{cm:AddToChrome}"; Flags: postinstall nowait skipifsilent runasoriginaluser; Check: OfferBrowser('chrome', '{#ChromeStoreUrl}')
Filename: "{code:BrowserExe|firefox}"; Parameters: """{#FirefoxStoreUrl}"""; Description: "{cm:AddToFirefox}"; Flags: postinstall nowait skipifsilent runasoriginaluser unchecked; Check: OfferBrowser('firefox', '{#FirefoxStoreUrl}')

[Code]
const
  OldUninstallKey = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6E0F2F4B-6C55-4B6E-9A8E-4E4C1F1E8A2D}_is1';

var
  KeePassClosed: Boolean;
  PluginWasInstalled: Boolean;
  TargetLabel: TNewStaticText;
  ClosePage: TInputOptionWizardPage;

// Sitzung des Setups, für den Vergleich mit laufenden Prozessen
function GetCurrentProcessId: Cardinal; external 'GetCurrentProcessId@kernel32.dll stdcall';
function ProcessIdToSessionId(ProcessId: Cardinal; var SessionId: Cardinal): Boolean; external 'ProcessIdToSessionId@kernel32.dll stdcall';

// Prozesse Name mit genau diesem Pfad in dieser Windows-Sitzung zählen, auf Wunsch beenden (WMI; bei Fehlern: 0)
function ProcessesHere(Name, Exe: String; Kill: Boolean): Integer;
var
  Session: Cardinal;
  Locator, Service, Found: Variant;
  I: Integer;
begin
  Result := 0;
  if not ProcessIdToSessionId(GetCurrentProcessId, Session) then Exit;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Found := Service.ExecQuery('SELECT SessionId, ExecutablePath FROM Win32_Process WHERE Name = ''' + Name + '''');
    for I := 0 to Found.Count - 1 do
      if (Found.ItemIndex(I).SessionId = Session) and not VarIsNull(Found.ItemIndex(I).ExecutablePath) then
        if CompareText(Found.ItemIndex(I).ExecutablePath, Exe) = 0 then
        begin
          Result := Result + 1;
          if Kill then Found.ItemIndex(I).Terminate;
        end;
  except
    Log('Prozessliste nicht lesbar: ' + GetExceptionMessage);
  end;
end;

// Läuft das KeePass des gewählten Ordners in dieser Windows-Sitzung?
function KeePassOpen: Boolean;
begin
  Result := ProcessesHere('KeePass.exe', AddBackslash(WizardDirValue) + 'KeePass.exe', False) > 0;
end;

function RegisterWindowMessage(Name: String): Cardinal; external 'RegisterWindowMessageW@user32.dll stdcall';
function GetDesktopWindow: HWND; external 'GetDesktopWindow@user32.dll stdcall';
function GetWindow(Wnd: HWND; Cmd: Cardinal): HWND; external 'GetWindow@user32.dll stdcall';
function GetWindowThreadProcessId(Wnd: HWND; var ProcessId: Cardinal): Cardinal; external 'GetWindowThreadProcessId@user32.dll stdcall';
function PostMessageW(Wnd: HWND; Msg: Cardinal; WParam, LParam: Longint): Boolean; external 'PostMessageW@user32.dll stdcall';

// Wie KeePass.exe -exit-all (IpcBroadcast: registrierte Fensternachricht, wParam AppMessage.Exit = 2 → Datei → Beenden),
// aber nur an die Fenster der KeePass-Prozesse mit genau diesem Pfad in dieser Sitzung. -exit-all sendet an alle
// Fenster und beendet jedes KeePass der Sitzung, auch ein portables aus einem anderen Ordner.
// Wie KeePassFerry-Einrichtungsassistent.ps1 (Send-KeePassBeenden)
function SendKeePassExit(Exe: String): Integer;
var
  Session, Pid: Cardinal;
  Locator, Service, Found: Variant;
  Pids: TArrayOfString;
  Msg: Cardinal;
  Wnd: HWND;
  I: Integer;
begin
  Result := 0;
  if not ProcessIdToSessionId(GetCurrentProcessId, Session) then Exit;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Found := Service.ExecQuery('SELECT ProcessId, SessionId, ExecutablePath FROM Win32_Process WHERE Name = ''KeePass.exe''');
    for I := 0 to Found.Count - 1 do
      if (Found.ItemIndex(I).SessionId = Session) and not VarIsNull(Found.ItemIndex(I).ExecutablePath) then
        if CompareText(Found.ItemIndex(I).ExecutablePath, Exe) = 0 then
        begin
          SetArrayLength(Pids, GetArrayLength(Pids) + 1);
          Pids[GetArrayLength(Pids) - 1] := IntToStr(Found.ItemIndex(I).ProcessId);
        end;
  except
    Log('Prozessliste nicht lesbar: ' + GetExceptionMessage);
    Exit;
  end;
  Msg := RegisterWindowMessage('EB2FE38E1A6A4A138CF561442F1CF25A');
  Wnd := GetWindow(GetDesktopWindow, 5); // GW_CHILD: erstes Fenster oberster Ebene
  while Wnd <> 0 do
  begin
    Pid := 0;
    GetWindowThreadProcessId(Wnd, Pid);
    for I := 0 to GetArrayLength(Pids) - 1 do
      if (IntToStr(Pid) = Pids[I]) and PostMessageW(Wnd, Msg, 2, 0) then Result := Result + 1;
    Wnd := GetWindow(Wnd, 2); // GW_HWNDNEXT
  end;
  Log('Beenden-Nachricht an ' + IntToStr(Result) + ' Fenster von ' + IntToStr(GetArrayLength(Pids)) + ' KeePass-Prozess(en) gesendet');
end;

// KeePass dieser Sitzung selbst beenden (wie Datei → Beenden, KeePass fragt bei ungespeicherten Änderungen), danach
// den Host dieser Sitzung, damit der Browser den neuen startet. Ablauf wie KeeLiveSync (e1f8849), Beenden gezielt
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Exe: String;
  Waited: Integer;
begin
  Result := '';
  Exe := ExpandConstant('{app}\KeePass.exe');
  if FileExists(Exe) and (ProcessesHere('KeePass.exe', Exe, False) > 0) then
  begin
    if ClosePage.SelectedValueIndex = 1 then
      Log('KeePass läuft, bleibt auf Wunsch offen')
    else
    begin
      Log('KeePass läuft, wird beendet');
      SendKeePassExit(Exe);
      Waited := 0;
      while (ProcessesHere('KeePass.exe', Exe, False) > 0) and (Waited < 30000) do
      begin
        Sleep(500);
        Waited := Waited + 500;
      end;
      if ProcessesHere('KeePass.exe', Exe, False) > 0 then
      begin
        Result := CustomMessage('KeePassStillOpen');
        Exit;
      end;
      Log('KeePass beendet');
      KeePassClosed := True;
    end;
  end;
  if ProcessesHere('KeePassFerryHost.exe', ExpandConstant('{app}\Plugins\KeePassFerry\KeePassFerryHost.exe'), True) > 0 then
    Log('Host dieser Sitzung beendet');
end;

// Dateien des Plugins, die ein KeePass oder Host in einer anderen Windows-Sitzung noch geladen hat (das Setup kann
// sie dort nicht schließen): umbenennen statt ersetzen. Das laufende KeePass arbeitet mit den alten Dateien weiter
// und lädt beim nächsten Start die neuen; KeePass lädt *.old nicht. Reste früherer Ersetzungen werden hier gelöscht.
procedure MoveAsideFilesInUse;
var
  Dir, Old: String;
  FindRec: TFindRec;
begin
  Dir := ExpandConstant('{app}\Plugins\KeePassFerry\');
  if FindFirst(Dir + '*.old', FindRec) then
  try
    repeat
      if DeleteFile(Dir + FindRec.Name) then Log('Alte Plugin-Datei gelöscht: ' + FindRec.Name);
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
  if FindFirst(Dir + '*', FindRec) then
  try
    repeat
      if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY = 0) and
         ((CompareText(ExtractFileExt(FindRec.Name), '.dll') = 0) or (CompareText(ExtractFileExt(FindRec.Name), '.exe') = 0)) and
         not DeleteFile(Dir + FindRec.Name) then
      begin
        Old := Dir + FindRec.Name + '.' + GetDateTimeString('yyyymmddhhnnss', #0, #0) + '.old';
        if RenameFile(Dir + FindRec.Name, Old) then Log('Plugin-Datei in Gebrauch, umbenannt in ' + Old)
        else Log('Plugin-Datei in Gebrauch, Umbenennen fehlgeschlagen: ' + FindRec.Name);
      end;
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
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
  if CurStep = ssInstall then
  begin
    PluginWasInstalled := FileExists(ExpandConstant('{app}\Plugins\KeePassFerry\KeePassFerry.dll'));
    MoveAsideFilesInUse;
  end;
  if CurStep <> ssPostInstall then Exit;
  RemoveOldEntry(HKLM32);
  if IsWin64 then RemoveOldEntry(HKLM64);
  RemoveOldEntry(HKCU);
end;

function KeePassWasRunning: Boolean;
begin
  Result := KeePassClosed;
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

// Nur bei der Erstinstallation: Bei einem Update ist die Erweiterung (normal oder Prerelease) schon eingerichtet
function OfferBrowser(Name, StoreUrl: String): Boolean;
begin
  Result := not PluginWasInstalled and (StoreUrl <> '') and (BrowserExe(Name) <> '');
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
  // Seite „KeePass schließen“ wie bei der Anwendungserkennung des Setups; nur wenn KeePass offen ist
  ClosePage := CreateInputOptionPage(wpSelectDir, SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc),
    CustomMessage('KeePassOpen'), True, False);
  ClosePage.Add(CustomMessage('KeePassClose'));
  ClosePage.Add(CustomMessage('KeePassKeep'));
  ClosePage.SelectedValueIndex := 0;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = ClosePage.ID) and not KeePassOpen;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Hint: String;
begin
  // Ohne Seite „Bereit zur Installation“ startet die Ordnerwahl oder die Seite „KeePass schließen“ die Installation
  if ((CurPageID = wpSelectDir) and not KeePassOpen) or (CurPageID = ClosePage.ID) then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonInstall)
  else if CurPageID = wpSelectDir then
    WizardForm.NextButton.Caption := SetupMessage(msgButtonNext);
  if CurPageID = wpFinished then
  begin
    // Inno setzt den Text erst beim Anzeigen der Seite: dann den Hinweis zum ersten Verbinden vor „Klicke auf …“ einfügen
    if not PluginWasInstalled then Hint := CustomMessage('FinishHint') + #13#10#13#10;
    WizardForm.FinishedLabel.Caption := SetupMessage(msgFinishedLabel) + #13#10#13#10 + Hint + SetupMessage(msgClickFinish);
    WizardForm.AdjustLabelHeight(WizardForm.FinishedLabel);
    WizardForm.RunList.Top := WizardForm.FinishedLabel.Top + WizardForm.FinishedLabel.Height + ScaleY(12);
    // „Abbrechen“ ist auf der Abschlussseite ausgeblendet: „Fertigstellen“ an den rechten Rand
    WizardForm.NextButton.Left := WizardForm.CancelButton.Left + WizardForm.CancelButton.Width - WizardForm.NextButton.Width;
  end;
end;

// Darf das Setup in den Plugin-Ordner (bzw. den KeePass-Ordner, wenn es ihn noch nicht gibt) schreiben?
function DirWritable(Dir: String): Boolean;
var
  Target, Probe: String;
begin
  Target := AddBackslash(Dir) + 'Plugins';
  if not DirExists(Target) then Target := Dir;
  Probe := AddBackslash(Target) + 'keepassferry-write-test.tmp';
  Result := SaveStringToFile(Probe, '', False);
  if Result then DeleteFile(Probe);
end;

// Version der KeePass.exe im Ordner, wenn sie für das Plugin zu alt ist; sonst leer (auch wenn sie nicht lesbar ist)
function OldKeePassVersion(Dir: String): String;
var
  Installed, Required: Int64;
  Major, Minor, Build, Revision: Word;
begin
  Result := '';
  if not GetPackedVersion(AddBackslash(Dir) + 'KeePass.exe', Installed) or not StrToVersion('{#MinKeePass}', Required) then Exit;
  if ComparePackedVersion(Installed, Required) >= 0 then Exit;
  UnpackVersionComponents(Installed, Major, Minor, Build, Revision);
  Result := Format('%d.%d', [Major, Minor]);
  if Build > 0 then Result := Result + Format('.%d', [Build]);
end;

// Nur in einen Ordner mit KeePass.exe installieren; ohne Administratorrechte nur in einen beschreibbaren
function NextButtonClick(CurPageID: Integer): Boolean;
var
  OldVersion: String;
begin
  Result := True;
  if CurPageID <> wpSelectDir then Exit;
  if not FileExists(AddBackslash(WizardDirValue) + 'KeePass.exe') then
  begin
    MsgBox(CustomMessage('NoKeePassExe'), mbError, MB_OK);
    Result := False;
  end
  else if not IsAdminInstallMode and not DirWritable(WizardDirValue) then
  begin
    MsgBox(CustomMessage('NeedsAdmin'), mbError, MB_OK);
    Result := False;
  end
  else
  begin
    OldVersion := OldKeePassVersion(WizardDirValue);
    if OldVersion = '' then Exit;
    Log('KeePass zu alt: ' + OldVersion);
    MsgBox(FmtMessage(CustomMessage('KeePassTooOld'), ['{#MinKeePass}', OldVersion]), mbError, MB_OK);
    Result := False;
  end;
end;
