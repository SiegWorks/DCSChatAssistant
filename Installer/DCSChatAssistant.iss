#define MyAppName "DCS Chat Assistant"
#define MyAppExeName "DcsChatAssistant.exe"
#define MyAppVersion GetFileVersion("Publish\DcsChatAssistant.exe")
#ifndef MyDisplayVersion
  #define MyDisplayVersion GetStringFileInfo("Publish\DcsChatAssistant.exe", "ProductVersion")
#endif

[Setup]
AppId={{F3D3E5A1-AB17-4A7A-9B8E-EC0C0138D100}
AppName={#MyAppName}
AppVersion={#MyDisplayVersion}
AppPublisher=Sukiyaki
DefaultDirName={autopf}\DCS Chat Assistant
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=Output
OutputBaseFilename=DCSChatAssistant_Setup_{#MyDisplayVersion}
SetupIconFile=..\DcsChatAssistant\Resources\DCSChatAssistant.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
VersionInfoVersion={#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startmenu"; Description: "Create a Start Menu shortcut"; GroupDescription: "Additional shortcuts:"
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "Publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\DcsChatAssistant\Scripts\Hooks\DCSChat_Translator.lua"; DestDir: "{app}\Scripts\Hooks"; Flags: ignoreversion
Source: "..\DcsChatAssistant\Scripts\Hooks\DCSChatAssistant_GUI.lua"; DestDir: "{app}\Scripts\Hooks"; Flags: ignoreversion
Source: "..\DcsChatAssistant\Scripts\DCSChatAssistant\Window.dlg"; DestDir: "{app}\Scripts\DCSChatAssistant"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\DCS Chat Assistant"; Filename: "{app}\{#MyAppExeName}"; Tasks: startmenu
Name: "{commondesktop}\DCS Chat Assistant"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[InstallDelete]
Type: files; Name: "{commonprograms}\DCS Chat Assistant.lnk"; Tasks: not startmenu
Type: files; Name: "{commondesktop}\DCS Chat Assistant.lnk"; Tasks: not desktopicon

[Code]
function HasDesktopRuntime: Boolean;
var
  DotnetPath, Line, Version: String;
  Output: TExecOutput;
  I, J, Separator: Integer;
  ResultCode: Integer;
begin
  Result := False;
  DotnetPath := ExpandConstant('{commonpf64}\dotnet\dotnet.exe');
  Log('Checking x64 desktop runtime using: ' + DotnetPath);
  if not FileExists(DotnetPath) then
  begin
    Log('dotnet.exe not found.');
    Exit;
  end;
  try
    if not ExecAndCaptureOutput(DotnetPath, '--list-runtimes', '', SW_SHOWNORMAL,
      ewWaitUntilTerminated, ResultCode, Output) then
    begin
      Log('Unable to execute dotnet.exe: ' + IntToStr(ResultCode));
      Exit;
    end;
    Log('dotnet --list-runtimes exit code: ' + IntToStr(ResultCode));
    for I := 0 to GetArrayLength(Output.StdErr) - 1 do
      Log('dotnet stderr: ' + Output.StdErr[I]);
    if (ResultCode <> 0) or Output.Error then Exit;
    for I := 0 to GetArrayLength(Output.StdOut) - 1 do
    begin
      Line := Trim(Output.StdOut[I]);
      Log('dotnet stdout: ' + Line);
      if Pos('Microsoft.WindowsDesktop.App 10.0.', Line) = 1 then
      begin
        Version := Copy(Line, Length('Microsoft.WindowsDesktop.App 10.0.') + 1, Length(Line));
        Separator := Pos(' [', Version);
        if Separator > 1 then
        begin
          Version := Copy(Version, 1, Separator - 1);
          J := 1;
          while J <= Length(Version) do
          begin
            if (Version[J] < '0') or (Version[J] > '9') then Break;
            J := J + 1;
          end;
          if J > Length(Version) then Result := True;
        end;
      end;
    end;
    if Result then Log('.NET 10 Desktop Runtime detected.')
    else Log('.NET 10 Desktop Runtime not detected.');
  except
    Log('Runtime detection failed: ' + GetExceptionMessage);
    Result := False;
  end;
end;

function InitializeSetup: Boolean;
var
  ErrorCode: Integer;
begin
  Result := HasDesktopRuntime;
  if Result then Exit;
  if WizardSilent then
  begin
    Log('Microsoft .NET 10 Desktop Runtime (x64) is required.');
    Exit;
  end;
  if MsgBox('Microsoft .NET 10 Desktop Runtime (x64) is required to run DCS Chat Assistant.' + #13#10#13#10 +
    'Please download and install the required runtime before continuing.' + #13#10#13#10 +
    'Would you like to open the official Microsoft download page?', mbConfirmation, MB_YESNO) = IDYES then
    if not ShellExecAsOriginalUser('open', 'https://dotnet.microsoft.com/en-us/download/dotnet/10.0', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode) then
      MsgBox('Unable to open the download page. Please visit https://dotnet.microsoft.com/en-us/download/dotnet/10.0', mbError, MB_OK);
end;
