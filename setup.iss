; FreeCut — установщик: ставит FreeCut.exe в Program Files и регистрирует меню «Кадрировать» для всех пользователей (HKLM).
[Setup]
AppName=FreeCut
AppVersion=1.0.0
AppId={{7C3D0E4A-2F5B-4A8E-9D1C-6B8A2E4F0D3A}}
DefaultDirName={autopf}\FreeCut
PrivilegesRequired=admin
OutputDir=Output
OutputBaseFilename=FreeCutSetup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\FreeCut.exe
ChangesAssociations=yes
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
[Files]
Source: "FreeCut.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
[LicenseFile]
LICENSE
[Registry]
; перед установкой снимаем старый per-user пункт (HKCU), чтобы не было дублей
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\image\shell\Кадрировать"; ValueType: string; ValueName: ""; ValueData: "Кадрировать"; Flags: uninsdeletekey; BeforeInstall: RemoveUserMenu
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\image\shell\Кадрировать"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\FreeCut.exe"; Flags: uninsdeletevalue
Root: HKLM; Subkey: "Software\Classes\SystemFileAssociations\image\shell\Кадрировать\command"; ValueType: string; ValueName: ""; ValueData: """{app}\FreeCut.exe"" ""%1"""; Flags: uninsdeletekey
[Code]
procedure RemoveUserMenu();
begin
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\SystemFileAssociations\image\shell\Кадрировать');
end;
