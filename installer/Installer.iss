; Inno Setup script for the Windows installer: Hotel-Business-Simulator-Setup.exe
; Build the player first (Unity: Hotel > Build Windows Player), then compile this with Inno Setup:
;   "ISCC.exe" installer\Installer.iss
; The installer is written to Builds\Installer.

#define AppName "Hotel Business Simulator"
#define AppVersion "0.1.0"
#define AppExe "Hotel-Business-Simulator.exe"

[Setup]
AppId={{7BDE28FF-47EB-4431-9F8F-B006612BFD3D}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Web Art Work
AppPublisherURL=https://hotel.webart.work
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\Builds\Installer
OutputBaseFilename=Hotel-Business-Simulator-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern

[Files]
Source: "..\Builds\Windows\Game\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Run]
; No skipifsilent: when the game updates itself the installer runs silently and must start the game again.
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName}"; Flags: nowait postinstall
