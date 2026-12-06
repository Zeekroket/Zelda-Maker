#ifndef PayloadDir
  #error PayloadDir must identify a verified staged payload
#endif
#ifndef PackageDir
  #error PackageDir must identify a new owned output directory
#endif

[Setup]
AppId=Zeekroket.ZeldaMaker
AppName=Zelda Maker (development foundation)
AppVersion=0.1.0-dev
VersionInfoVersion=0.1.0.0
DefaultDirName={localappdata}\Programs\Zeekroket\Zelda Maker
DefaultGroupName=Zelda Maker
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
OutputDir={#PackageDir}
OutputBaseFilename=ZeldaMaker-0.1.0-dev-win-x64-setup
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\ZeldaMaker.exe
CloseApplications=no
RestartApplications=no
DisableProgramGroupPage=yes
AllowNoIcons=yes

[Files]
Source: "{#PayloadDir}\ZeldaMaker.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.GameBoy.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\installed.flag"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\PACKAGE-README.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Zelda Maker"; Filename: "{app}\ZeldaMaker.exe"

[Code]
function HasStableFramework(const Root, Framework, RequiredFile: String): Boolean;
var
  Directory, Version: String;
  FindRec: TFindRec;
begin
  Result := False;
  Directory := AddBackslash(Root) + 'shared\' + Framework;
  if FindFirst(AddBackslash(Directory) + '10.0.*', FindRec) then
  begin
    try
      repeat
        Version := FindRec.Name;
        if (Pos('10.0.', Version) = 1) and
           (StrToIntDef(Copy(Version, 6, Length(Version)), -1) >= 0) and
           FileExists(AddBackslash(Directory) + Version + '\' + RequiredFile) then
        begin
          Result := True;
          Break;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

function HasDesktopRuntime: Boolean;
var
  Root: String;
begin
  if not RegQueryStringValue(HKLM64,
      'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Root) then
    Root := ExpandConstant('{pf64}\dotnet');
  Result := (Root <> '') and FileExists(AddBackslash(Root) + 'dotnet.exe') and
    HasStableFramework(Root, 'Microsoft.NETCore.App', 'coreclr.dll') and
    HasStableFramework(Root, 'Microsoft.WindowsDesktop.App', 'PresentationFramework.dll');
end;

function DirectoryIsEmpty(const Directory: String): Boolean;
var
  FindRec: TFindRec;
begin
  Result := True;
  if FindFirst(AddBackslash(Directory) + '*', FindRec) then
  begin
    try
      repeat
        if (FindRec.Name <> '.') and (FindRec.Name <> '..') then
        begin
          Result := False;
          Break;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Target: String;
  Marker: AnsiString;
begin
  Result := '';
  if not HasDesktopRuntime then
  begin
    Result := 'Install the official Microsoft .NET 10 Desktop Runtime (x64) separately, then retry. No runtime is downloaded by Zelda Maker.';
    Exit;
  end;
  Target := ExpandConstant('{app}');
  if FileExists(AddBackslash(Target) + 'portable.flag') then
  begin
    Result := 'Choose a different folder: this contains a portable copy.';
    Exit;
  end;
  if DirExists(Target) and not DirectoryIsEmpty(Target) then
  begin
    if not LoadStringFromFile(AddBackslash(Target) + 'installed.flag', Marker) then
      Result := 'Choose an empty folder or an existing Zelda Maker installation.'
    else if Marker <> 'ZeldaMaker-installed-v1' then
      Result := 'Existing folder ownership marker does not match Zelda Maker.';
  end;
end;
