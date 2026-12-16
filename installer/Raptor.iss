#ifndef MyAppVersion
  #define MyAppVersion "0.1.1"
#endif
#define MyAppName "Raptor"
#define MyAppPublisher "Shefo Apps"
#define MyAppURL "https://github.com/shefo511/Raptor"

[Setup]
AppId={{C23F8E90-9C72-4BA9-AC41-6D9E4F8A22C1}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={localappdata}\ShefoApps.Raptor
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
Uninstallable=no
OutputDir=..\dist
OutputBaseFilename=Raptor-Setup
SetupIconFile=..\src\Raptor\Assets\Raptor.ico
WizardStyle=modern
WizardSizePercent=110
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
VersionInfoDescription=Raptor Installer
VersionInfoProductName=Raptor
VersionInfoCompany=Shefo Apps

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional options:"; Flags: unchecked

[Files]
Source: "..\InstallerPayload\VelopackSetup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall
Source: "..\InstallerPayload\PrivilegedService\*"; DestDir: "{commonpf}\Shefo Apps\Raptor\PrivilegedService"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\Raptor"; Filename: "{app}\Raptor.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\VelopackSetup.exe"; Parameters: "--silent --installto ""{app}"""; StatusMsg: "Installing Raptor..."; Flags: runhidden waituntilterminated
Filename: "{app}\Raptor.exe"; Description: "Launch Raptor"; Flags: postinstall nowait skipifsilent
Filename: "{#MyAppURL}"; Description: "Open Raptor on GitHub"; Flags: postinstall shellexec skipifsilent unchecked

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  // Stop an existing service before replacing its protected executable.
  Exec(ExpandConstant('{sys}\sc.exe'), 'stop RaptorPrivilegedService', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Sleep(1800);
  Result := '';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  ServiceExe: String;
begin
  if CurStep = ssPostInstall then
  begin
    ServiceExe := ExpandConstant('{commonpf}\Shefo Apps\Raptor\PrivilegedService\Raptor.PrivilegedService.exe');
    if not Exec(ServiceExe, '--install', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      RaiseException('Could not install the Raptor Privileged Service.');
    if ResultCode <> 0 then
      RaiseException('Raptor Privileged Service installation failed. Exit code: ' + IntToStr(ResultCode));
  end;
end;

[Messages]
WelcomeLabel1=Welcome to [name] Setup
WelcomeLabel2=This installer sets up Raptor and its protected Windows service. Administrator approval is required for system-level operations.
FinishedHeadingLabel=Raptor is ready!
FinishedLabel=Raptor has been installed successfully. Choose an action below, then click Finish.
