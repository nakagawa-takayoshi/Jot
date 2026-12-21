#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif

#define AppName "Jot"
#define AppExeName "Jot.App.exe"

[Setup]
AppId={{7C1B6E52-3A44-4E0B-9D58-2F6A1E8B4C73}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={src}\{#AppName}
DisableDirPage=yes
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=Jot.Setup
SetupIconFile=..\Jot.App\app.ico
UninstallDisplayIcon={app}\{#AppExeName}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  probePath: string;
begin
  probePath := ExpandConstant('{src}\.jot-write-test');
  Result := SaveStringToFile(probePath, '', False);
  if Result then
    DeleteFile(probePath)
  else
    MsgBox('Setup.exe があるフォルダに書き込めません。書き込み可能なフォルダに Setup.exe を移動して再実行してください。', mbError, MB_OK);
end;
