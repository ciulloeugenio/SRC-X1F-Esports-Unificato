#ifndef AppVersion
  #error AppVersion must be supplied by scripts/build-installer.ps1
#endif
#define Root AddBackslash(SourcePath) + "..\..\"
#ifdef InstallerTestBuild
  #define Product "SRC-X1F Unificato QA"
#else
  #define Product "SRC-X1F ESPORTS Unificato"
#endif
#define PluginFile "PedalHaptics.SimHub.dll"

[Setup]
#ifdef InstallerTestBuild
AppId=SRC-X1F-Unified-InstallerQA
PrivilegesRequired=lowest
#else
AppId=SRC-X1F-Unified
PrivilegesRequired=admin
#endif
AppName={#Product}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
VersionInfoTextVersion={#AppVersion}
AppPublisher=Sim Race Components
AppPublisherURL=https://simracecomponents.com/
DefaultDirName={autopf}\SRC-X1F Unificato
DefaultGroupName={#Product}
DisableProgramGroupPage=yes
OutputDir={#Root}bin
OutputBaseFilename=SRC-X1F-ESPORTS-Unificato-{#AppVersion}-Setup
SetupIconFile={#Root}gui_csharp\src\Assets\src-pedals.ico
UninstallDisplayIcon={app}\SRC_X1F_ESPORTS.exe
WizardImageFile={#Root}installer\assets\wizard.bmp
WizardSmallImageFile={#Root}installer\assets\wizard-small.bmp
WizardStyle=modern
WizardSizePercent=120
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
UninstallDisplayName={#Product}
VersionInfoDescription=SRC-X1F ESPORTS Unificato Setup
LanguageDetectionMethod=none
ShowLanguageDialog=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

#include "..\assets\messages.iss"

[Tasks]
Name: "desktopicon"; Description: "{cm:S5D8A9A4387D5387A}"; GroupDescription: "{cm:S45E926A000AA5141}"; Flags: checkedonce

[Files]
Source: "{#Root}Firmware\*.hex"; DestDir: "{app}\firmware"; Flags: ignoreversion
Source: "{#Root}Firmware\manifest.json"; DestDir: "{app}\firmware"; Flags: ignoreversion
Source: "{#Root}README.md"; DestDir: "{app}\documentazione"; Flags: ignoreversion
Source: "{#Root}docs\*.md"; DestDir: "{app}\documentazione"; Flags: ignoreversion
Source: "{#Root}third_party\avrdude\*"; DestDir: "{app}\licenze\avrdude"; Flags: ignoreversion
Source: "{#Root}GUI\SRC_X1F_ESPORTS.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Root}gui_csharp\src\Assets\src-pedals.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Root}GUI\simhub\{#PluginFile}"; DestDir: "{app}\simhub"; Flags: ignoreversion
Source: "{#Root}installer\src\primi-passi.html"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\src\guida-simhub.html"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\src\guida-simhub-*.html"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\assets\simhub-features.png"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\assets\simhub-search.png"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\assets\simhub-src-plugin.png"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\assets\pedals-original.jpg"; DestDir: "{app}\guida"; Flags: ignoreversion
Source: "{#Root}installer\assets\simhub-features.bmp"; Flags: dontcopy
Source: "{#Root}installer\assets\simhub-search.bmp"; Flags: dontcopy
Source: "{#Root}installer\assets\simhub-src-plugin.bmp"; Flags: dontcopy
Source: "{#Root}GUI\simhub\{#PluginFile}"; DestDir: "{code:SimHubDirectory}"; Flags: ignoreversion uninsneveruninstall; Check: WantSimHub; BeforeInstall: BackupPlugin; AfterInstall: RecordPlugin

[Icons]
Name: "{group}\Primi passi SRC-X1F"; Filename: "{app}\guida\primi-passi.html"
Name: "{group}\SRC-X1F ESPORTS Unificato"; Filename: "{app}\SRC_X1F_ESPORTS.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:S7D139B8B0DF47C17}"; Filename: "{code:GuidePath}"
Name: "{group}\{cm:S4AA39AA31BF36066}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#Product}"; Filename: "{app}\SRC_X1F_ESPORTS.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{code:GuidePath}"; Description: "{cm:SD24C65CD5090EE18}"; Flags: postinstall shellexec skipifsilent unchecked runasoriginaluser
Filename: "{app}\SRC_X1F_ESPORTS.exe"; Description: "{cm:S628547DC50112871}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[Code]
var
  SimHubPage: TInputDirWizardPage;
  InstallPlugin: TNewCheckBox;
  JournalIndex: Integer;
  TestMode: Boolean;

function GuidePath(Param: String): String;
var LanguageCode: String;
begin
  LanguageCode := 'en';
  if ActiveLanguage = 'italian' then LanguageCode := 'it';
  if ActiveLanguage = 'german' then LanguageCode := 'de';
  if ActiveLanguage = 'french' then LanguageCode := 'fr';
  if ActiveLanguage = 'spanish' then LanguageCode := 'es';
  Result := ExpandConstant('{app}\guida\guida-simhub-') + LanguageCode + '.html';
end;

function StateFile: String;
begin
  Result := ExpandConstant('{app}\simhub-install.ini');
end;

function ProcessRunning(Name: String): Boolean;
var Locator, Service, Processes: Variant;
begin
#ifdef InstallerTestBuild
  { QA writes only disposable paths; leave the user's running applications alone. }
  Result := False;
#else
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('', 'root\CIMV2');
    Processes := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name="' + Name + '"');
    Result := Processes.Count > 0;
  except
    Log('Impossibile verificare i processi: ' + GetExceptionMessage);
    Result := True;
  end;
#endif
end;

function DetectSimHub: String;
var Roots: array[0..3] of Integer; Keys: TArrayOfString; I, J: Integer; P, DisplayName: String;
begin
  Result := GetPreviousData('SimHubDirectory', '');
  if FileExists(AddBackslash(Result) + 'SimHubWPF.exe') then exit;
  Result := ExpandConstant('{pf32}\SimHub');
  if FileExists(Result + '\SimHubWPF.exe') then exit;
  Result := ExpandConstant('{pf64}\SimHub');
  if FileExists(Result + '\SimHubWPF.exe') then exit;
  Roots[0] := HKLM32; Roots[1] := HKLM64; Roots[2] := HKCU32; Roots[3] := HKCU64;
  for I := 0 to 3 do
    if RegGetSubkeyNames(Roots[I], 'Software\Microsoft\Windows\CurrentVersion\Uninstall', Keys) then
      for J := 0 to GetArrayLength(Keys) - 1 do begin
        P := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + Keys[J];
        if RegQueryStringValue(Roots[I], P, 'DisplayName', DisplayName) and (Pos('simhub', Lowercase(DisplayName)) > 0) then
          if RegQueryStringValue(Roots[I], P, 'InstallLocation', Result) then
            if FileExists(AddBackslash(Result) + 'SimHubWPF.exe') then exit;
      end;
  Result := '';
end;

function WantSimHub: Boolean;
begin
  Result := InstallPlugin.Checked;
end;

function SimHubDirectory(Param: String): String;
begin
  Result := RemoveBackslashUnlessRoot(Trim(SimHubPage.Values[0]));
end;

procedure PluginChoiceChanged(Sender: TObject);
begin
  SimHubPage.Edits[0].Enabled := InstallPlugin.Checked;
  SimHubPage.Buttons[0].Enabled := InstallPlugin.Checked;
end;

procedure InitializeWizard;
var Hint: TNewStaticText; Detected, OverridePath: String;
begin
  { Test mode only controls popups/launches in the disposable verification install. }
  TestMode := ExpandConstant('{param:INSTALLERTEST|0}') = '1';
  Detected := DetectSimHub;
  OverridePath := ExpandConstant('{param:SIMHUBDIR|}');
  if OverridePath <> '' then Detected := OverridePath;
  SimHubPage := CreateInputDirPage(wpSelectDir, CustomMessage('SBDEC960A6858C3AA'),
    CustomMessage('SD0AC7B20C719330A'),
    CustomMessage('S3F91509959E0CF78'), False, '');
  SimHubPage.Add(CustomMessage('S624B79A50AEB60A0'));
  SimHubPage.Values[0] := Detected;
  InstallPlugin := TNewCheckBox.Create(SimHubPage);
  InstallPlugin.Parent := SimHubPage.Surface;
  InstallPlugin.SetBounds(0, ScaleY(120), SimHubPage.SurfaceWidth, ScaleY(24));
  InstallPlugin.Caption := CustomMessage('S5B9A03547731B26F');
  InstallPlugin.Checked := Detected <> '';
  if ExpandConstant('{param:INSTALLSIMHUB|}') = '0' then InstallPlugin.Checked := False;
  if ExpandConstant('{param:INSTALLSIMHUB|}') = '1' then InstallPlugin.Checked := True;
  InstallPlugin.OnClick := @PluginChoiceChanged;
  Hint := TNewStaticText.Create(SimHubPage);
  Hint.Parent := SimHubPage.Surface;
  Hint.SetBounds(0, ScaleY(157), SimHubPage.SurfaceWidth, ScaleY(82));
  Hint.AutoSize := False; Hint.WordWrap := True;
  Hint.Caption := CustomMessage('S164C4C5AD233F628');
  PluginChoiceChanged(nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = SimHubPage.ID) and WantSimHub then begin
    Result := FileExists(AddBackslash(SimHubDirectory('')) + 'SimHubWPF.exe');
    if not Result then MsgBox(CustomMessage('S385C52615C5B56A6'), mbError, MB_OK);
  end;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'SimHubDirectory', SimHubDirectory(''));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if ProcessRunning('SRC_X1F_ESPORTS.exe') then
    Result := CustomMessage('SCB521C53ABB4F887')
  else if WantSimHub then begin
    if not FileExists(AddBackslash(SimHubDirectory('')) + 'SimHubWPF.exe') then
      Result := CustomMessage('S7432A128116969F6')
    else if ProcessRunning('SimHubWPF.exe') then
      Result := CustomMessage('S980583C991A91C35');
  end;
end;

procedure BackupPlugin;
var I, Count: Integer; Section, Target, Backup, OldHash: String;
begin
  Target := AddBackslash(SimHubDirectory('')) + '{#PluginFile}';
  Count := StrToIntDef(GetIniString('State', 'Count', '0', StateFile), -1);
  if (Count < 0) or (Count > 32) then RaiseException(CustomMessage('S0AE091FAC516F50B'));
  JournalIndex := Count;
  for I := 0 to Count - 1 do
    if CompareText(GetIniString('Plugin' + IntToStr(I), 'Target', '', StateFile), Target) = 0 then JournalIndex := I;
  Section := 'Plugin' + IntToStr(JournalIndex);
  Backup := ExpandConstant('{app}\simhub-backup\plugin-') + IntToStr(JournalIndex) + '.dll';
  OldHash := GetIniString(Section, 'InstalledHash', '', StateFile);
  { On upgrade retain the original backup, unless another tool replaced our DLL. }
  if FileExists(Target) then begin
    if (OldHash = '') or (CompareText(GetSHA256OfFile(Target), OldHash) <> 0) then begin
      if not ForceDirectories(ExtractFileDir(Backup)) then RaiseException(CustomMessage('S5E0BB9BA46EFB25A'));
      if not CopyFile(Target, Backup, False) then RaiseException(CustomMessage('S15ECA16AF96994BA'));
      SetIniString(Section, 'PreviousHash', GetSHA256OfFile(Backup), StateFile);
      SetIniString(Section, 'HadPrevious', '1', StateFile);
    end;
  end else SetIniString(Section, 'HadPrevious', '0', StateFile);
  SetIniString(Section, 'Target', Target, StateFile);
  if JournalIndex = Count then SetIniString('State', 'Count', IntToStr(Count + 1), StateFile);
end;

procedure RecordPlugin;
var Target: String;
begin
  Target := AddBackslash(SimHubDirectory('')) + '{#PluginFile}';
  if CompareText(GetSHA256OfFile(Target), GetSHA256OfFile(ExpandConstant('{app}\simhub\{#PluginFile}'))) <> 0 then
    RaiseException(CustomMessage('S10333C29C629E310'));
  SetIniString('Plugin' + IntToStr(JournalIndex), 'InstalledHash', GetSHA256OfFile(Target), StateFile);
end;

procedure ShowPitStop(ImageFile, Title, MessageText, ButtonText: String);
var Form: TSetupForm; Photo: TBitmapImage; LabelText: TNewStaticText; OKButton: TNewButton;
  AvailableWidth, AvailableHeight, ImageWidth, ImageHeight: Integer;
  SourceImage: TBitmap;
begin
  if WizardSilent or TestMode then exit;
  ExtractTemporaryFile(ImageFile);
  SourceImage := TBitmap.Create;
  SourceImage.LoadFromFile(ExpandConstant('{tmp}\') + ImageFile);
  ImageWidth := ScaleX(600);
  if ImageWidth > SourceImage.Width then ImageWidth := SourceImage.Width;
  ImageHeight := ImageWidth * SourceImage.Height div SourceImage.Width;
  if ImageHeight > ScaleY(280) then ImageHeight := ScaleY(280);
  Form := CreateCustomForm(ScaleX(636), ImageHeight + ScaleY(128), True, True);
  try
    Form.Caption := Title;
    LabelText := TNewStaticText.Create(Form);
    LabelText.Parent := Form;
    LabelText.SetBounds(ScaleX(18), ScaleY(10), Form.ClientWidth - ScaleX(36), ScaleY(68));
    LabelText.Anchors := [akLeft, akTop, akRight];
    LabelText.AutoSize := False; LabelText.WordWrap := True;
    LabelText.Caption := MessageText;
    Photo := TBitmapImage.Create(Form);
    Photo.Parent := Form;
    Photo.Bitmap.Assign(SourceImage);
    AvailableWidth := Form.ClientWidth - ScaleX(36);
    AvailableHeight := Form.ClientHeight - ScaleY(128);
    ImageWidth := AvailableWidth;
    if ImageWidth > SourceImage.Width then ImageWidth := SourceImage.Width;
    ImageHeight := ImageWidth * SourceImage.Height div SourceImage.Width;
    if ImageHeight > AvailableHeight then begin
      ImageHeight := AvailableHeight;
      ImageWidth := ImageHeight * SourceImage.Width div SourceImage.Height;
    end;
    Photo.SetBounds((Form.ClientWidth - ImageWidth) div 2,
      ScaleY(82) + (AvailableHeight - ImageHeight) div 2, ImageWidth, ImageHeight);
    Photo.Stretch := True;
    OKButton := TNewButton.Create(Form);
    OKButton.Parent := Form;
    OKButton.SetBounds(Form.ClientWidth - ScaleX(218), Form.ClientHeight - ScaleY(34), ScaleX(200), ScaleY(26));
    OKButton.Anchors := [akRight, akBottom];
    OKButton.Caption := ButtonText;
    OKButton.ModalResult := mrOk; OKButton.Default := True;
    Form.ActiveControl := OKButton;
    Form.ShowModal;
  finally
    Form.Free;
    SourceImage.Free;
  end;
end;

procedure ShowNavigationTip;
begin
  ShowPitStop('simhub-features.bmp', CustomMessage('S15E2142FA884FBA4'),
    CustomMessage('S5B5C79C6841DE938'), CustomMessage('S8E033ED812D3C80D'));
end;

procedure ShowSearchTip;
begin
  ShowPitStop('simhub-search.bmp', CustomMessage('S7D22ACF6709E0C6C'),
    CustomMessage('S7023B1E66A678913'), CustomMessage('S68C02D2B550CDDDB'));
end;

procedure ShowActivationTip;
begin
  ShowPitStop('simhub-src-plugin.bmp', CustomMessage('S1E3089FDB167F776'),
    CustomMessage('SDBDEC2302168E6DA'), CustomMessage('SB4FFFF6A03CC57DD'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssInstall) and WantSimHub then
    ShowNavigationTip;
  if CurStep = ssPostInstall then begin
    if WantSimHub then begin
      ShowSearchTip;
      ShowActivationTip;
    end;
    WizardForm.FinishedLabel.Caption := CustomMessage('S99B827FDC4583970') + #13#10 + #13#10 +
      CustomMessage('S5A9C6C4C53BE55F3');
  end;
end;

#ifdef InstallerTestBuild
{ Visual verification without copying files, writing registry keys or opening COM. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpWelcome) and (ExpandConstant('{param:GUIDEPREVIEW|0}') = '1') then begin
    ShowNavigationTip;
    ShowSearchTip;
    ShowActivationTip;
  end;
end;
#endif

function InitializeUninstall: Boolean;
begin
  Result := not ProcessRunning('SRC_X1F_ESPORTS.exe');
  if Result and FileExists(StateFile) then Result := not ProcessRunning('SimHubWPF.exe');
  if not Result then MsgBox(CustomMessage('SBB384D701143B7D8'), mbError, MB_OK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var I, Count: Integer; Section, Target, Backup, Hash, StartupCommand: String; Clean, Success: Boolean;
begin
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'SRC-X1F Unificato', StartupCommand) then
      if CompareText(StartupCommand, '"' + ExpandConstant('{app}\SRC_X1F_ESPORTS.exe') + '" --autostart') = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'SRC-X1F Unificato');
  if (CurUninstallStep <> usUninstall) or not FileExists(StateFile) then exit;
  Count := StrToIntDef(GetIniString('State', 'Count', '0', StateFile), -1);
  if (Count < 0) or (Count > 32) then exit;
  Clean := True;
  for I := 0 to Count - 1 do begin
    Section := 'Plugin' + IntToStr(I);
    Target := GetIniString(Section, 'Target', '', StateFile);
    Hash := GetIniString(Section, 'InstalledHash', '', StateFile);
    Backup := ExpandConstant('{app}\simhub-backup\plugin-') + IntToStr(I) + '.dll';
    Success := True;
    { Touch only the exact DLL we installed, never another plugin or a newer DLL. }
    if (ExtractFileName(Target) = '{#PluginFile}') and FileExists(Target) and (Hash <> '') then
      if CompareText(GetSHA256OfFile(Target), Hash) = 0 then begin
        if GetIniString(Section, 'HadPrevious', '0', StateFile) = '1' then begin
          Success := FileExists(Backup);
          if Success then Success := CompareText(GetSHA256OfFile(Backup), GetIniString(Section, 'PreviousHash', '', StateFile)) = 0;
          if Success then Success := CopyFile(Backup, Target, False);
        end else Success := DeleteFile(Target);
      end else Log('Plugin modificato da altri: conservato ' + Target);
    if Success then DeleteFile(Backup) else Clean := False;
  end;
  if Clean then begin
    DeleteFile(StateFile);
    RemoveDir(ExpandConstant('{app}\simhub-backup'));
  end else if not UninstallSilent then
    MsgBox(CustomMessage('SD20DBBC1B490336C'), mbInformation, MB_OK);
end;