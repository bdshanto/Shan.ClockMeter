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
; Shown in Settings > Apps > Installed apps and Programs and Features.
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExe}
; Close the running clock before replacing or removing its files.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"
Name: "startup"; Description: "Start {#MyAppName} when I sign in to Windows"; GroupDescription: "Startup:"

[Files]
Source: "{#SourceDir}\{#MyAppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Names match the shortcuts the app's own tray menu creates, so they are never duplicated.
Name: "{autoprograms}\Desktop Clock"; Filename: "{app}\{#MyAppExe}"; Comment: "Always-on-top desktop digital clock"
Name: "{autodesktop}\Desktop Clock"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Registry]
; Same value the app's "Start with Windows" menu item uses.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "DesktopClock"; ValueData: """{app}\{#MyAppExe}"""; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Remove shortcuts the app may have created itself from its tray menu.
Type: files; Name: "{autodesktop}\Desktop Clock.lnk"
Type: files; Name: "{autoprograms}\Desktop Clock.lnk"

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  SettingsFile: String;
begin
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
