[Setup]
AppId=DaoTriThuc
AppName=Đảo Tri Thức
AppVersion={#ClientVersion}
DefaultDirName={localappdata}\DaoTriThuc
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
DisableDirPage=yes
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\DaoTriThuc.exe
Compression=lzma2
SolidCompression=yes

[Files]
Source: "{#PlayerDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userdesktop}\Đảo Tri Thức"; Filename: "{app}\DaoTriThuc.exe"; WorkingDir: "{app}"
Name: "{userprograms}\Đảo Tri Thức"; Filename: "{app}\DaoTriThuc.exe"; WorkingDir: "{app}"

[UninstallDelete]
Type: files; Name: "{app}\supabase.json"
