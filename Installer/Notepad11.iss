; Notepad 11 — Inno Setup installer script (per-user, no admin rights required)
; Build:  ISCC.exe Installer\Notepad11.iss        (produces Notepad11-Setup.exe in this folder's parent)
; By mk (mohith-krishnaa) — https://github.com/mohith-krishnaa

#define AppName "Notepad 11"
#define AppVersion "1.0.0"
#define AppPublisher "mk (mohith-krishnaa)"
#define AppExeName "Notepad11.exe"

[Setup]
AppId={{B6CC3EBF-7376-4447-AA0D-EC00DDD480D1}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/mohith-krishnaa
AppSupportURL=https://github.com/mohith-krishnaa
DefaultDirName={localappdata}\Programs\Notepad11
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..
OutputBaseFilename=Notepad11-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\Native\app.ico
UninstallDisplayIcon={app}\{#AppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\Notepad11.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Scintilla.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Lexilla.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion isreadme

[Icons]
Name: "{autoprograms}\Notepad 11"; Filename: "{app}\{#AppExeName}"; Comment: "Notepad 11 — by mk (mohith-krishnaa)"
Name: "{autodesktop}\Notepad 11"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon; Comment: "Notepad 11 — by mk (mohith-krishnaa)"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
