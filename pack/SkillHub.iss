#ifndef Payload
#error Missing Payload
#endif
[Setup]
AppName=Skill Hub
AppVersion=1.9.3
VersionInfoVersion=1.9.3.0
AppVerName=Skill Hub 1.9.3
DefaultGroupName=Skill Hub
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
DisableProgramGroupPage=yes
DisableDirPage=no
SetupIconFile=..\SkillHub.ico
UninstallDisplayIcon={app}\SkillHub.exe
Compression=lzma2/fast
SolidCompression=yes
OutputBaseFilename=SkillHub-Setup
CloseApplications=no
RestartApplications=no
#ifdef Smoke
DefaultDirName={#Smoke}
AppId=SkillHubSandbox
Uninstallable=no
UsePreviousAppDir=no
#else
AppId=SkillHubDesktop
AppMutex=Local\SkillHubDesktop_Running
DefaultDirName={code:InstallDir}
#endif

[Languages]
Name: "zhcn"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

#ifndef Smoke
[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"
Name: "startmenu"; Description: "创建开始菜单快捷方式"

[Icons]
Name: "{userprograms}\Skill Hub"; Filename: "{app}\SkillHub.exe"; WorkingDir: "{app}"; Tasks: startmenu
Name: "{userdesktop}\Skill Hub"; Filename: "{app}\SkillHub.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\SkillHub.exe"; Description: "启动 Skill Hub"; Flags: nowait postinstall skipifsilent

[Code]
const
  OldKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\SkillHubDesktop';
function OldPath(): String;
var D, U: String;
begin
  Result := '';
  if RegQueryStringValue(HKCU, OldKey, 'InstallLocation', D) and
     RegQueryStringValue(HKCU, OldKey, 'UninstallString', U) and
     (CompareText(ExtractFileName(D), 'SkillHub') = 0) and
     (CompareText(U, '"' + D + '\Uninstall.exe"') = 0) and
     FileExists(D + '\SkillHub.exe') and FileExists(D + '\SkillHub.dll') then
     Result := D;
end;
function InstallDir(Param: String): String;
begin
  Result := OldPath();
  if Result = '' then Result := ExpandConstant('{localappdata}\Programs\SkillHub');
end;
function OpenEvent(Access: Cardinal; Inherit: Boolean; Name: String): THandle;
external 'OpenEventW@kernel32.dll stdcall';
function ReleaseHandle(Handle: THandle): Boolean;
external 'CloseHandle@kernel32.dll stdcall';
function IsRunning(): Boolean;
var H: THandle;
begin
  H := OpenEvent($00100000, False, 'Local\SkillHub_show_1');
  Result := H <> 0;
  if Result then ReleaseHandle(H);
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var D: String;
begin
  Result := '';
  D := OldPath();
  if (D <> '') and (CompareText(D,WizardDirValue) <> 0) then
    Result := '检测到旧版，请安装到原位置或先卸载旧版：' + D
  else if CompareText(WizardDirValue,ExpandConstant('{localappdata}\SkillHub')) = 0 then
    Result := '请选择其他目录，避免覆盖个人数据。'
  else if IsRunning() then
    Result := '请先在托盘中退出 Skill Hub，再重试安装。';
end;
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and (CompareText(OldPath(),ExpandConstant('{app}'))=0) then
  begin
    RegDeleteKeyIncludingSubkeys(HKCU,OldKey);
    DeleteFile(ExpandConstant('{app}\Uninstall.exe'));
  end;
end;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var V: String;
begin
  if (CurUninstallStep = usPostUninstall) and RegQueryStringValue(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','SkillHub',V)
    and (CompareText(V,ExpandConstant('"{app}\SkillHub.exe" --tray'))=0) then
    RegDeleteValue(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','SkillHub');
end;
#endif









