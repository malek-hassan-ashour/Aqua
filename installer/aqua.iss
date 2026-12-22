; Aqua Browser installer (Inno Setup 6).
; Compile with: ISCC /DMyAppVersion=1.0.0 /DMySourceDir=artifacts\win-x64-selfcontained /DMyOutputDir=artifacts installer\aqua.iss
; Installs the self-contained publish output. It never bundles WebView2: the Evergreen
; Runtime is detected, and the wizard warns with Microsoft's download link if it is missing.

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef MySourceDir
  #define MySourceDir "..\artifacts\win-x64-selfcontained"
#endif
; Paths are resolved relative to this .iss file, so CI passes absolute ones.
#ifndef MyOutputDir
  #define MyOutputDir "..\artifacts"
#endif

#define MyAppName "Aqua Browser"
#define MyAppPublisher "Malek Ashour"
#define MyAppExeName "Aqua.exe"
#define MyAppId "{{8F3C2B71-6A4E-4C3B-9E2A-1D5C7B0A9E64}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/malek-hassan-ashour/Aqua
AppSupportURL=https://github.com/malek-hassan-ashour/Aqua/issues
VersionInfoVersion={#MyAppVersion}
VersionInfoProductName={#MyAppName}
VersionInfoDescription={#MyAppName} installer
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#MyOutputDir}
OutputBaseFilename=Aqua-Setup-{#MyAppVersion}-x64
SetupIconFile=..\src\Aqua.Browser.Desktop\Resources\app-icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
MinVersion=10.0.17763

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#MySourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WebView2RuntimeKey =
    'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

function WebView2Installed(): Boolean;
var
  Value: String;
begin
  Result :=
    RegQueryStringValue(HKLM, WebView2RuntimeKey, 'pv', Value) or
    RegQueryStringValue(HKLM32, WebView2RuntimeKey, 'pv', Value) or
    RegQueryStringValue(HKCU, WebView2RuntimeKey, 'pv', Value);

  { An unpacked runtime inside the install folder also counts. }
  if not Result then
    Result := FileExists(ExpandConstant('{app}\Microsoft.Web.WebView2.Core.dll'));
end;

function InitializeSetup(): Boolean;
var
  Answer: Integer;
begin
  Result := True;
  if not WebView2Installed() then
  begin
    Answer := MsgBox(
      'Aqua needs the Microsoft Edge WebView2 Evergreen Runtime, which is not installed on this computer.' + #13#10 + #13#10 +
      'Download it from https://go.microsoft.com/fwlink/p/?LinkId=2124703 and run this setup again.' + #13#10 + #13#10 +
      'Continue anyway?',
      mbConfirmation, MB_YESNO);
    if Answer = IDNO then
      Result := False;
  end;
end;
