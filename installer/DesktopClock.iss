; Inno Setup script for Shan Desktop Clock.
; Build with: iscc installer\DesktopClock.iss /DMyAppVersion=1.0.0 /DSourceDir=<folder containing DesktopClock.exe>
; (or run .\build-installer.ps1, which publishes the app and runs this for you)

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\installer-src"
#endif

#define MyAppName "Shan Desktop Clock"
#define MyAppExe "DesktopClock.exe"
#define MyAppPublisher "bdshanto"
#define MyAppURL "https://github.com/bdshanto/shan-desktop-clock"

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
OutputBaseFilename=shan-desktop-clock-setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\assets\app.ico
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
Name: "{autoprograms}\Desktop Clock"; Filename: "{app}\{#MyAppExe}"; Comment: "Always-on-top desktop digital clock"
Name: "{autodesktop}\Desktop Clock"; Filename: "{app}\{#MyAppExe}"; Check: WantDesktopIcon

[Registry]
; Same value the app's "Start with Windows" menu item uses.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "DesktopClock"; ValueData: """{app}\{#MyAppExe}"""; Check: WantStartup; Flags: uninsdeletevalue

; "Launch the app" is a standard checkbox on the finish page, added in [Code]
; (the built-in postinstall checkbox uses the same owner-drawn list as the task list).

[UninstallDelete]
; Remove shortcuts the app may have created itself from its tray menu.
Type: files; Name: "{autodesktop}\Desktop Clock.lnk"
Type: files; Name: "{autoprograms}\Desktop Clock.lnk"

[Code]
var
  OptionsPage: TWizardPage;
  DesktopIconBox, StartupBox, LaunchBox: TNewCheckBox;

procedure InitializeWizard;
var
  Heading: TNewStaticText;
begin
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

  // The wizard already required accepting the MIT License, so skip the app's first-run license prompt.
  if CurStep = ssPostInstall then
  begin
    SettingsFile := ExpandConstant('{userappdata}\DesktopClock\settings.json');
    if not FileExists(SettingsFile) then
    begin
      ForceDirectories(ExtractFilePath(SettingsFile));
      // AutostartDefaultApplied: the wizard's startup checkbox already decided this, so the app must not override it.
      SaveStringToFile(SettingsFile, '{"LicenseAccepted": true, "AutostartDefaultApplied": true}', False);
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    // Remove the startup entry however it was created (installer task or the app's own menu).
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DesktopClock');

    if not UninstallSilent then
    begin
      if MsgBox('Also remove your Desktop Clock settings (position, size, colors)?',
                mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(ExpandConstant('{userappdata}\DesktopClock'), True, True, True);
    end;
  end;
end;
