[Setup]
AppId=TakeABreak.Local
AppName=Take a Break
AppVersion=9.0
AppVerName=Take a Break 9.0
VersionInfoVersion=9.0.0.0
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\Take a Break
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
WizardStyle=modern
OutputDir=..\build
OutputBaseFilename=Take a Break Setup
SetupIconFile=brain.ico
UninstallDisplayName=Take a Break
UninstallDisplayIcon={app}\Take a Break.exe
AppMutex=Local\ReelGuard_v1
Compression=lzma2
SolidCompression=yes
MinVersion=10.0
UsePreviousTasks=no

[Messages]
SetupAppRunningError=Choose Exit Take a Break from the system tray. For an older portable version, sync first, then end Take a Break in Task Manager. Click OK to continue.
UninstallAppRunningError=Choose Exit Take a Break from the system tray menu, then click OK to uninstall.

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start Take a Break when I sign in to Windows"; Flags: unchecked

[Files]
Source: "..\build\Take a Break.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Take a Break"; Filename: "{app}\Take a Break.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Take a Break"; Filename: "{app}\Take a Break.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ReelGuard"; ValueData: """{app}\Take a Break.exe"" --tray"; Tasks: startup; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "ReelGuard"; Tasks: not startup; Flags: deletevalue uninsdeletevalue

[Run]
Filename: "{app}\Take a Break.exe"; Description: "Open Take a Break"; Flags: nowait postinstall skipifsilent

[Code]
procedure InitializeWizard;
begin
  if (not WizardSilent) and RegValueExists(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','ReelGuard') then
    WizardSelectTasks('startup');
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then
    if not UninstallSilent then
      if MsgBox('Also remove your local sign-in and unsynced counts? Your online account and other devices will stay unchanged.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then begin
        DeleteFile(ExpandConstant('{localappdata}\ReelGuard\account-v7'));
        DeleteFile(ExpandConstant('{localappdata}\ReelGuard\account-v7.tmp'));
        DeleteFile(ExpandConstant('{localappdata}\ReelGuard\installation'));
      end;
end;