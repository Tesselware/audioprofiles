#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\publish\win-x64"
#endif
#ifndef OutputDir
  #define OutputDir "..\release\installer"
#endif

[Setup]
AppId={{B1A1F1E0-AD10-4F55-9C3E-AUDIOPROFILES010}}
AppName=Tesselware AudioProfiles
AppVersion={#AppVersion}
AppPublisher=Tesselware Labs
AppPublisherURL=https://github.com/tesselware
DefaultDirName={localappdata}\Programs\Tesselware AudioProfiles
DefaultGroupName=Tesselware AudioProfiles
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=Tesselware.AudioProfiles-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Tesselware.AudioProfiles.exe

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Tesselware AudioProfiles"; Filename: "{app}\Tesselware.AudioProfiles.exe"
Name: "{userdesktop}\Tesselware AudioProfiles"; Filename: "{app}\Tesselware.AudioProfiles.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"
