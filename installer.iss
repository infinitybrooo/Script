#ifndef AppVersion
#define AppVersion "1.15.2"
#endif
#ifndef PublishDirectory
#define PublishDirectory "..\..\outputs\cheatguys-script\Windows-" + AppVersion
#endif
[Setup]
AppId={{4AB9A6DF-8C64-467B-9D70-2D4169970400}
AppName=Infinity Brothers Script Editor
AppVersion={#AppVersion}
AppPublisher=Infinity Brothers Studios
DefaultDirName={localappdata}\Programs\CheatGuysScript
DefaultGroupName=CheatGuys Script
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\outputs\cheatguys-script\Installer
OutputBaseFilename=Infinity-Brothers-Script-Editor-{#AppVersion}-Setup
SetupIconFile=app\Assets\infinity-script.ico
UninstallDisplayIcon={app}\CheatGuys.Script.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
RestartApplications=no
[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
[Files]
Source: "{#PublishDirectory}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\CheatGuys Script"; Filename: "{app}\CheatGuys.Script.exe"
Name: "{userdesktop}\CheatGuys Script"; Filename: "{app}\CheatGuys.Script.exe"
Name: "{group}\Desinstalar CheatGuys Script"; Filename: "{uninstallexe}"
