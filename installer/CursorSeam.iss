[Setup]
AppId={{3FCD6D2E-9D3B-4AA2-8BDC-BBE942DEE629}
AppName={code:ProductTitle}
VersionInfoProductName=CursorSeam
VersionInfoDescription=CursorSeam Setup
AppVersion={#AppVersion}
AppPublisher=nekomimiyks
AppPublisherURL=https://github.com/nekomimiyks/CursorSeam
AppSupportURL=https://github.com/nekomimiyks/CursorSeam/issues
AppUpdatesURL=https://github.com/nekomimiyks/CursorSeam/releases/latest
DefaultDirName={localappdata}\Programs\CursorSeam
DefaultGroupName={code:ProductTitle}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.19041
AppMutex={code:UninstallAppMutex}
SetupMutex=Local\CursorSeam.Setup
CloseApplications=no
UninstallDisplayIcon={app}\CursorSeam.exe
SetupIconFile=..\CursorSeam.ico
OutputDir={#OutputDirectory}
OutputBaseFilename=CursorSeam-{#AppVersion}-Setup
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "simplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "traditional"; MessagesFile: "compiler:Languages\ChineseTraditional.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "brazilian"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
english.LaunchQuestion=Do you want to start CursorSeam now?
japanese.LaunchQuestion=今すぐアプリを起動しますか？
korean.LaunchQuestion=지금 CursorSeam을 시작할까요?
simplified.LaunchQuestion=现在启动 CursorSeam 吗？
traditional.LaunchQuestion=要立即啟動 CursorSeam 嗎？
german.LaunchQuestion=Möchten Sie CursorSeam jetzt starten?
french.LaunchQuestion=Voulez-vous lancer CursorSeam maintenant ?
spanish.LaunchQuestion=¿Quieres iniciar CursorSeam ahora?
brazilian.LaunchQuestion=Deseja iniciar o CursorSeam agora?
english.LaunchFailed=Could not start CursorSeam. Open it from the Start menu.
japanese.LaunchFailed=CursorSeamを起動できませんでした。スタートメニューから起動してください。
korean.LaunchFailed=CursorSeam을 시작할 수 없습니다. 시작 메뉴에서 열어 주세요.
simplified.LaunchFailed=无法启动 CursorSeam。请从开始菜单打开。
traditional.LaunchFailed=無法啟動 CursorSeam。請從開始功能表開啟。
german.LaunchFailed=CursorSeam konnte nicht gestartet werden. Öffnen Sie die App über das Startmenü.
french.LaunchFailed=Impossible de lancer CursorSeam. Ouvrez l’application depuis le menu Démarrer.
spanish.LaunchFailed=No se pudo iniciar CursorSeam. Ábrelo desde el menú Inicio.
brazilian.LaunchFailed=Não foi possível iniciar o CursorSeam. Abra o aplicativo pelo menu Iniciar.

[Files]
Source: "{#Application}"; DestName: "CursorSeam-update-helper.exe"; Flags: dontcopy
Source: "{#Application}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autodesktop}\{code:ProductTitle}"; Filename: "{app}\CursorSeam.exe"; WorkingDir: "{app}"; Check: ShouldCreateDesktopLink
Name: "{autoprograms}\{code:ProductTitle}"; Filename: "{app}\CursorSeam.exe"


[Code]
var
  CreateDesktopLink: Boolean;
  PreviousTitle: String;

function WindowsUILanguage: Word;
  external 'GetUserDefaultUILanguage@kernel32.dll stdcall';

function ProductTitle(Param: String): String;
var
  Lang: Word;
begin
  Lang := WindowsUILanguage;
  case Lang and $3FF of
    $11: Result := 'CursorSeam – マルチモニターのカーソル補正';
    $12: Result := 'CursorSeam – 다중 모니터 커서 보정';
    $04: if (Lang = $0404) or (Lang = $0C04) or (Lang = $1404) or (Lang = $7C04) then
           Result := 'CursorSeam – 多螢幕游標校正'
         else Result := 'CursorSeam – 多显示器光标校准';
    $07: Result := 'CursorSeam – Cursor auf Monitoren ausrichten';
    $0C: Result := 'CursorSeam – Alignement du curseur multi-écran';
    $0A: Result := 'CursorSeam – Ajuste del cursor entre monitores';
    $16: Result := 'CursorSeam – Ajuste do cursor entre monitores';
  else Result := 'CursorSeam – Multi-Monitor Cursor Alignment';
  end;
end;

function ShouldCreateDesktopLink: Boolean;
begin
  Result := CreateDesktopLink;
end;

function OwnLink(Path: String): Boolean;
var
  Shell, Link: Variant;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Path);
    Result := (CompareText(Link.TargetPath, ExpandConstant('{app}\CursorSeam.exe')) = 0) and
              (Link.Arguments = '');
  except
    Log('Could not verify shortcut ' + Path);
  end;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'ShortcutTitle', ProductTitle(''));
end;

procedure CheckInstall;
begin
  { Check before [Files] replaces the executable, including on silent upgrades. }
  PreviousTitle := GetPreviousData('ShortcutTitle', 'CursorSeam');
  if (ExtractFileName(PreviousTitle) <> PreviousTitle) or
     (Pos('CursorSeam – ', PreviousTitle) <> 1) then
    PreviousTitle := 'CursorSeam';
  CreateDesktopLink :=
    not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{3FCD6D2E-9D3B-4AA2-8BDC-BBE942DEE629}_is1') and
    not FileExists(ExpandConstant('{app}\CursorSeam.exe')) and
    not FileExists(ExpandConstant('{autodesktop}\CursorSeam.lnk')) and
    not FileExists(ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk'));
end;

procedure MigrateLinks;
var
  OldDesktop, NewDesktop, OldStart: String;
begin
  OldDesktop := ExpandConstant('{autodesktop}\') + PreviousTitle + '.lnk';
  NewDesktop := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  OldStart := ExpandConstant('{autoprograms}\') + PreviousTitle + '.lnk';
  if (PreviousTitle <> ProductTitle('')) and OwnLink(OldStart) and OwnLink(ExpandConstant('{autoprograms}\{code:ProductTitle}.lnk')) then
    DeleteFile(OldStart);
  if OwnLink(OldDesktop) and not FileExists(NewDesktop) then
    RenameFile(OldDesktop, NewDesktop);
end;

procedure RemoveMigratedLink;
var
  Path: String;
begin
  Path := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  if OwnLink(Path) then DeleteFile(Path);
end;


const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  CursorSeamMutex = 'Local\CursorSeam';

function UninstallAppMutex(Param: String): String;
begin
  Result := '';
  if IsUninstaller then Result := CursorSeamMutex;
end;

function InAppUpdate: Boolean;
var
  Index: Integer;
begin
  Result := False;
  if not WizardSilent then exit;
  for Index := 1 to ParamCount do
    if CompareText(ParamStr(Index), '/INAPPUPDATE') = 0 then
    begin
      Result := True;
      exit;
    end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Arguments: String;
  ResultCode: Integer;
begin
  Result := '';
  if not CheckForMutexes(CursorSeamMutex) then exit;
  ExtractTemporaryFile('CursorSeam-update-helper.exe');
  Arguments := '--close-for-update';
  if WizardSilent and not InAppUpdate then Arguments := Arguments + ' --silent-update';
  if not Exec(ExpandConstant('{tmp}\CursorSeam-update-helper.exe'), Arguments, ExpandConstant('{tmp}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
     or (ResultCode <> 0) or CheckForMutexes(CursorSeamMutex) then
    Result := FmtMessage(SetupMessage(msgSetupAppRunningError), ['CursorSeam']);
end;

function InstalledCommand: String;
begin
  Result := '"' + ExpandConstant('{app}\CursorSeam.exe') + '" --startup';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Command: String;
  ResultCode: Integer;
  Launch: Boolean;
begin
  if CurStep = ssInstall then CheckInstall;
  if CurStep = ssPostInstall then MigrateLinks;
  if CurStep = ssPostInstall then
  begin
    if RegQueryStringValue(HKCU, RunKey, 'CursorSeam', Command) and
       (Pos('\cursorseam.exe" --startup', Lowercase(Command)) > 0) then
      RegWriteStringValue(HKCU, RunKey, 'CursorSeam', InstalledCommand);
  end;
  if CurStep = ssDone then
  begin
    Launch := InAppUpdate;
    if not WizardSilent then
      Launch := MsgBox(CustomMessage('LaunchQuestion'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
    if Launch then
      if not Exec(ExpandConstant('{app}\CursorSeam.exe'), '', ExpandConstant('{app}'), SW_SHOWNORMAL, ewNoWait, ResultCode) then
        MsgBox(CustomMessage('LaunchFailed'), mbError, MB_OK);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep = usUninstall then RemoveMigratedLink;
  if (CurUninstallStep = usPostUninstall) and RegQueryStringValue(HKCU, RunKey, 'CursorSeam', Command) then
    if CompareText(Command, InstalledCommand) = 0 then RegDeleteValue(HKCU, RunKey, 'CursorSeam');
end;
