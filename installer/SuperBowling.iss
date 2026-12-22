; Inno Setup script for the Windows installer (SuperBowling-Setup.exe).
; Build:  iscc installer\SuperBowling.iss

#define AppVersion "1.0.0"

[Setup]
AppId={{5E0B7A94-2C1D-4B8F-9A63-7D4E21C8F5B2}
AppName=SuperBowling
AppVersion={#AppVersion}
AppPublisher=WilBrown Creative
AppPublisherURL=https://wilbrown.net/superbowling/
AppSupportURL=https://github.com/willowbrown/SuperBowling/issues
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\SuperBowling
DefaultGroupName=SuperBowling
SetupIconFile=icon.ico
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\Builds\Release
OutputBaseFilename=SuperBowling-Setup
UninstallDisplayIcon={app}\SuperBowling.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "..\Builds\SuperBowling\*"; DestDir: "{app}"; Excludes: "*_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame,UnityCrashHandler64.exe"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Shortcuts start the game through cmd: a game started straight from a .lnk can freeze during start-up.
Name: "{autoprograms}\SuperBowling"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\SuperBowling.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\SuperBowling.exe"; Flags: runminimized
Name: "{autodesktop}\SuperBowling"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\SuperBowling.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\SuperBowling.exe"; Flags: runminimized; Tasks: desktopicon

[Run]
Filename: "{app}\SuperBowling.exe"; Description: "Start SuperBowling"; Flags: nowait postinstall skipifsilent
