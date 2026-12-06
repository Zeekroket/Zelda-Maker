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
Source: "{#PayloadDir}\ZeldaMaker.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\ZeldaMaker.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\installed.flag"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\PACKAGE-README.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Zelda Maker"; Filename: "{app}\ZeldaMaker.exe"

[Code]
function HasRuntime(const Framework: String): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
begin
  Result := False;
  if RegGetValueNames(HKLM64,
      'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\' + Framework,
      Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if (Pos('10.0.', Names[I]) = 1) and
         (StrToIntDef(Copy(Names[I], 6, Length(Names[I])), -1) >= 0) then
        Result := True;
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
  if not (HasRuntime('Microsoft.WindowsDesktop.App') and HasRuntime('Microsoft.NETCore.App')) then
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
