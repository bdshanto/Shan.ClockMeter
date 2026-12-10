; Inno Setup script for ClockMeter.
; Build with: iscc installer\ClockMeter.iss /DMyAppVersion=1.0.0 /DSourceDir=<folder containing ClockMeter.exe>
; (or run .\scripts\build-installer.ps1, which publishes the app and runs this for you)

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\installer-src"
#endif

#define MyAppName "ClockMeter"
#define MyAppExe "ClockMeter.exe"
#define MyAppPublisher "bdshanto"
#define MyAppURL "https://github.com/bdshanto/Shan.ClockMeter"

[Setup]
; AppId identifies the app for upgrades and uninstall. Never change it.
AppId={{8F3C2A5E-6B1D-4E7A-9C42-5D1E0A7B9F31}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Per-user install by default (no admin prompt); the wizard offers "all users" as an option.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE
OutputDir=..\publish\installer
OutputBaseFilename=Shan.ClockMeter-setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\ClockMeter\Assets\app.ico
WizardImageFile=wizard-large-164.bmp,wizard-large-192.bmp,wizard-large-246.bmp,wizard-large-328.bmp
WizardSmallImageFile=wizard-small-55.bmp,wizard-small-64.bmp,wizard-small-80.bmp,wizard-small-110.bmp
; Shown in Settings > Apps > Installed apps and Programs and Features.
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExe}
; Close the running clock before replacing or removing its files.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

; The optional extras (desktop shortcut, start with Windows) are asked on a custom page with standard
; Windows checkboxes (see [Code]); the built-in task list draws its own checkboxes, which can render
; clipped on some high-DPI setups.

[Files]
Source: "{#SourceDir}\{#MyAppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Names match the shortcuts the app's own tray menu creates, so they are never duplicated.
Name: "{autoprograms}\ClockMeter"; Filename: "{app}\{#MyAppExe}"; Comment: "Always-on-top desktop digital clock"
Name: "{autodesktop}\ClockMeter"; Filename: "{app}\{#MyAppExe}"; Check: WantDesktopIcon

[Registry]
; Same value the app's "Start with Windows" menu item uses.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ClockMeter"; ValueData: """{app}\{#MyAppExe}"""; Check: WantStartup; Flags: uninsdeletevalue

; "Launch the app" is a standard checkbox on the finish page, added in [Code]
; (the built-in postinstall checkbox uses the same owner-drawn list as the task list).

[InstallDelete]
; Upgrading from the app's earlier name (Desktop Clock): remove the old program and shortcuts.
Type: files; Name: "{app}\DesktopClock.exe"
Type: files; Name: "{autodesktop}\Desktop Clock.lnk"
Type: files; Name: "{autoprograms}\Desktop Clock.lnk"

[UninstallDelete]
; Remove shortcuts the app may have created itself from its tray menu.
Type: files; Name: "{autodesktop}\ClockMeter.lnk"
Type: files; Name: "{autoprograms}\ClockMeter.lnk"

[Code]
const
  // Microsoft's permanent link to the latest .NET 10 Desktop Runtime (x64) installer.
  RuntimeUrl = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe';
  RuntimeFile = 'windowsdesktop-runtime-win-x64.exe';

var
  DownloadPage: TDownloadWizardPage;
  OptionsPage: TWizardPage;
  DesktopIconBox, StartupBox, LaunchBox: TNewCheckBox;

// Close the running clock before its files are replaced or removed. First run "--exit" so it quits cleanly (it
// removes its own tray icon when it does), then force-stop whatever is still running. The old
// program name (DesktopClock.exe) is covered too, for upgrades.
procedure StopRunningApp;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\{#MyAppExe}')) then
    Exec(ExpandConstant('{app}\{#MyAppExe}'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(2000);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /T /IM {#MyAppExe}', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /T /IM DesktopClock.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

procedure InitializeWizard;
var
  Heading: TNewStaticText;
begin
  DownloadPage := CreateDownloadPage(SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), nil);
  OptionsPage := CreateCustomPage(wpSelectDir, 'Additional Tasks', 'Which additional tasks should be performed?');

  Heading := TNewStaticText.Create(OptionsPage);
  Heading.Parent := OptionsPage.Surface;
  Heading.Caption := 'Select the additional tasks you would like Setup to perform, then click Next.';
  Heading.AutoSize := False;
  Heading.WordWrap := True;
  Heading.Left := 0;
  Heading.Top := 0;
  Heading.Width := OptionsPage.SurfaceWidth;
  Heading.Height := ScaleY(32);

  DesktopIconBox := TNewCheckBox.Create(OptionsPage);
  DesktopIconBox.Parent := OptionsPage.Surface;
  DesktopIconBox.Caption := 'Create a &desktop shortcut';
  DesktopIconBox.Checked := True;
  DesktopIconBox.Left := 0;
  DesktopIconBox.Top := Heading.Top + Heading.Height + ScaleY(8);
  DesktopIconBox.Width := OptionsPage.SurfaceWidth;
  DesktopIconBox.Height := ScaleY(22);

  StartupBox := TNewCheckBox.Create(OptionsPage);
  StartupBox.Parent := OptionsPage.Surface;
  StartupBox.Caption := 'Start {#MyAppName} when I sign in to &Windows';
  StartupBox.Checked := True;
  StartupBox.Left := 0;
  StartupBox.Top := DesktopIconBox.Top + DesktopIconBox.Height + ScaleY(8);
  StartupBox.Width := OptionsPage.SurfaceWidth;
  StartupBox.Height := ScaleY(22);
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
  begin
    if LaunchBox = nil then
    begin
      LaunchBox := TNewCheckBox.Create(WizardForm);
      LaunchBox.Parent := WizardForm.FinishedPage;
      LaunchBox.Caption := 'Launch {#MyAppName}';
      LaunchBox.Checked := True;
      LaunchBox.Left := WizardForm.FinishedLabel.Left;
      LaunchBox.Top := WizardForm.FinishedLabel.Top + WizardForm.FinishedLabel.Height + ScaleY(24);
      LaunchBox.Width := WizardForm.FinishedLabel.Width;
      LaunchBox.Height := ScaleY(22);
    end;
  end;
end;

// True when any .NET 10 Desktop Runtime (x64) is installed.
function DesktopRuntimeInstalled: Boolean;
var
  Names: TArrayOfString;
  I: Integer;
  Found: TFindRec;
begin
  Result := False;
  // Installed through the runtime installer: listed in the registry.
  // Installed another way (SDK, zip): present as a folder under Program Files\dotnet.
  if FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), Found) then
  begin
    FindClose(Found);
    Result := True;
    Exit;
  end;
  if RegGetValueNames(HKLM64, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App', Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if Copy(Names[I], 1, 3) = '10.' then
      begin
        Result := True;
        Exit;
      end;
end;

// The app is small because it uses the shared .NET runtime. If the runtime is missing, download
// Microsoft's installer for it and run it (Windows asks for administrator permission once).
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  StopRunningApp;
  if DesktopRuntimeInstalled then Exit;

  DownloadPage.Clear;
  DownloadPage.Add(RuntimeUrl, RuntimeFile, '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      Result := 'Setup needs the .NET 10 Desktop Runtime but could not download it: ' + GetExceptionMessage + #13#10#13#10 +
                'Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run Setup again.';
      Exit;
    end;
  finally
    DownloadPage.Hide;
  end;

  if not ShellExec('runas', ExpandConstant('{tmp}\' + RuntimeFile), '/install /quiet /norestart', '',
                   SW_SHOWNORMAL, ewWaitUntilTerminated, ResultCode) then
    Result := 'Setup could not start the .NET 10 Desktop Runtime installer. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run Setup again.'
  else if (ResultCode <> 0) and (ResultCode <> 1638) and (ResultCode <> 3010) then
    Result := 'The .NET 10 Desktop Runtime installer failed (code ' + IntToStr(ResultCode) + '). Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run Setup again.';
end;

function WantDesktopIcon: Boolean;
begin
  Result := DesktopIconBox.Checked;
end;

function WantStartup: Boolean;
begin
  Result := StartupBox.Checked;
end;
procedure CurStepChanged(CurStep: TSetupStep);
var
  SettingsFile: String;
  ResultCode: Integer;
begin
  if (CurStep = ssDone) and (LaunchBox <> nil) and LaunchBox.Checked and not WizardSilent then
    ExecAsOriginalUser(ExpandConstant('{app}\{#MyAppExe}'), '', '', SW_SHOW, ewNoWait, ResultCode);

  if CurStep = ssPostInstall then
  begin
    // The startup entry used to be called DesktopClock; the new one is written by the [Registry] section.
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DesktopClock');
    SettingsFile := ExpandConstant('{userappdata}\ClockMeter\settings.json');
    // An existing DesktopClock settings file is copied over by the app on first start, so leave it alone.
    if not FileExists(SettingsFile) and not FileExists(ExpandConstant('{userappdata}\DesktopClock\settings.json')) then
    begin
      ForceDirectories(ExtractFilePath(SettingsFile));
      // AutostartDefaultApplied: the wizard's startup checkbox already decided this, so the app must not override it.
      SaveStringToFile(SettingsFile, '{"AutostartDefaultApplied": true}', False);
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // Stop the running app (and its tray icon) before any file is removed.
  if CurUninstallStep = usUninstall then StopRunningApp;

  if CurUninstallStep = usPostUninstall then
  begin
    // Remove the startup entry however it was created (installer task or the app's own menu).
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ClockMeter');

    if not UninstallSilent then
    begin
      if MsgBox('Also remove your ClockMeter settings (position, size, colors)?',
                mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        begin
          DelTree(ExpandConstant('{userappdata}\ClockMeter'), True, True, True);
          DelTree(ExpandConstant('{userappdata}\DesktopClock'), True, True, True);
        end;
    end;
  end;
end;
