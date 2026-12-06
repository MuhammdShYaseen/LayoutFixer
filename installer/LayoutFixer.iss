#define MyAppName "LayoutFixer"
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

[Setup]
AppId={{88073C64-6547-4E13-8EBC-A3E24AFE81FA}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Muhammad Yaseen
AppPublisherURL=https://github.com/MuhammdShYaseen/layoutfixer
DefaultDirName={autopf}\{#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=LayoutFixer-Setup-{#MyAppVersion}
SetupIconFile=..\LayoutFixer\layoutfixer.ico
UninstallDisplayIcon={app}\LayoutFixer.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=LayoutFixer.SingleInstance

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "Start LayoutFixer with Windows"; GroupDescription: "Other:"

[Files]
Source: "..\publish\LayoutFixer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\dict\*"; DestDir: "{app}\dict"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\LayoutFixer.exe"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\LayoutFixer.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LayoutFixer"; ValueData: """{app}\LayoutFixer.exe"""; Tasks: startup

[Run]
Filename: "{app}\LayoutFixer.exe"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\exclude.txt"
Type: files; Name: "{app}\ignore.txt"

[UninstallRun]
Filename: "{sys}\reg.exe"; Parameters: "delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Run"" /v LayoutFixer /f"; Flags: runhidden; RunOnceId: "RemoveStartup"