#define AppName "WindowResizer"
#define AppDisplayName "窗口分辨率助手"
#define AppPublisher "lsl1931"

#ifndef AppVersion
  #error AppVersion must be supplied by scripts\build-installer.ps1
#endif

[Setup]
AppId={{E9B76FB0-2C13-4A6B-B9E0-2DE6F4BD76C8}
AppName={#AppDisplayName}
AppVersion={#AppVersion}
AppVerName={#AppDisplayName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/lsl1931/window-resizer
AppSupportURL=https://github.com/lsl1931/window-resizer/issues
AppUpdatesURL=https://github.com/lsl1931/window-resizer/releases
DefaultDirName={localappdata}\Programs\WindowResizer
DefaultGroupName={#AppDisplayName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
; 通知 Windows 外壳重新读取图标与快捷方式，避免升级后仍显示旧图标
ChangesAssociations=yes
OutputDir=..\dist\installer
OutputBaseFilename=WindowResizer-Setup-{#AppVersion}
SetupIconFile=..\assets\icon.ico
UninstallDisplayIcon={app}\WindowResizer.exe
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription={#AppDisplayName} 安装程序
VersionInfoCompany={#AppPublisher}
VersionInfoProductName={#AppDisplayName}
VersionInfoProductVersion={#AppVersion}
CloseApplications=yes

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "快捷方式："; Flags: checkedonce

[Files]
Source: "..\dist\WindowResizer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\assets\icon.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppDisplayName}"; Filename: "{app}\WindowResizer.exe"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"
Name: "{autodesktop}\{#AppDisplayName}"; Filename: "{app}\WindowResizer.exe"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\WindowResizer.exe"; Description: "启动 {#AppDisplayName}"; Flags: nowait postinstall skipifsilent
