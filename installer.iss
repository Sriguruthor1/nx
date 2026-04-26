; NX CAD Agent - Inno Setup Installer Script
; Requires Inno Setup 6.0 or later (download from https://jrsoftware.org/isinfo.php)

#define MyAppName "NX CAD Agent"
#define MyAppVersion "1.0"
#define MyAppPublisher "NX CAD Solutions"
#define MyAppExeName "NXCadAgent.exe"

[Setup]
AppId={{A7B3C4D5-E6F7-8901-2345-6789ABCDEF01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=installer_output
OutputBaseFilename=NXCadAgent_Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Main executable
Source: "bin\Release\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
; All DLLs and dependencies
Source: "bin\Release\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Release\*.config"; DestDir: "{app}"; Flags: ignoreversion
; Documentation
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "DISTRIBUTION_GUIDE.md"; DestDir: "{app}"; Flags: ignoreversion isreadme
Source: "PRODUCTION_SAFETY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "PRODUCTION_UI.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "AI_UI_STABILITY.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Start Menu shortcut
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{group}\Documentation"; Filename: "{app}\README.md"
; Desktop shortcut
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Option to launch after installation
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
  if MsgBox('This installer will install NX CAD Agent.' + #13#10#13#10 + 
            'IMPORTANT: Siemens NX 2206 must be installed and running before using this application.' + #13#10#13#10 +
            'Continue with installation?', mbConfirmation, MB_YESNO) = IDNO then
  begin
    Result := False;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    MsgBox('Installation complete!' + #13#10#13#10 +
           'To use NX CAD Agent:' + #13#10 +
           '1. Start Siemens NX' + #13#10 +
           '2. Open a part file' + #13#10 +
           '3. Launch NX CAD Agent from desktop or Start Menu' + #13#10#13#10 +
           'See README.md for usage instructions.', mbInformation, MB_OK);
  end;
end;
