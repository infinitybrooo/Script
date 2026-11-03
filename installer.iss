[Setup]
AppId={{4AB9A6DF-8C64-467B-9D70-2D4169970400}
AppName=Infinity Brothers Script Editor
AppVersion=1.0.0
AppPublisher=Infinity Brothers Studios
DefaultDirName={localappdata}\Programs\CheatGuysScript
DefaultGroupName=CheatGuys Script
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\outputs\cheatguys-script\Installer
OutputBaseFilename=Infinity-Brothers-Script-Editor-1.0-Setup
SetupIconFile=app\Assets\cheatguys-script.ico
UninstallDisplayIcon={app}\CheatGuys.Script.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
RestartApplications=no
[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
[Files]
Source: "..\..\outputs\cheatguys-script\Windows-1.0-stage1\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\CheatGuys Script"; Filename: "{app}\CheatGuys.Script.exe"
Name: "{userdesktop}\CheatGuys Script"; Filename: "{app}\CheatGuys.Script.exe"
Name: "{group}\Desinstalar CheatGuys Script"; Filename: "{uninstallexe}"
