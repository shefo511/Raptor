#define MyAppName "Raptor"
#define MyAppVersion GetStringParam("MyAppVersion", "0.1.1")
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
PrivilegesRequired=lowest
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

[Icons]
Name: "{autodesktop}\Raptor"; Filename: "{app}\Raptor.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\VelopackSetup.exe"; Parameters: "--silent --installto ""{app}"""; StatusMsg: "Installing Raptor..."; Flags: runhidden waituntilterminated
Filename: "{app}\Raptor.exe"; Description: "Launch Raptor"; Flags: postinstall nowait skipifsilent
Filename: "{#MyAppURL}"; Description: "Open Raptor on GitHub"; Flags: postinstall shellexec skipifsilent unchecked

[Messages]
WelcomeLabel1=Welcome to [name] Setup
WelcomeLabel2=This wizard will install Raptor on your computer.%n%nChoose whether to create a desktop shortcut, then decide what to open when setup is complete.
FinishedHeadingLabel=Raptor is ready!
FinishedLabel=Raptor has been installed successfully. Choose an action below, then click Finish.
