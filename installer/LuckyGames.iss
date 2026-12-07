#define AppName "LuckyGames"
#define AppVersion "1.0.0"
#define PublishDir "..\artifacts\publish\win-x64"

[Setup]
AppId={{8F3A1C2E-6B47-4E1A-9D55-7C2B0A91E4F6}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Lương Trọng Nghĩa
AppCopyright=Phần mềm miễn phí. Lương Trọng Nghĩa làm và phát hành.
; Điền vị trí tải khi có, ví dụ: AppPublisherURL=https://...
DefaultDirName={localappdata}\Programs\LuckyGames
DefaultGroupName=LuckyGames
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\artifacts
OutputBaseFilename=LuckyGames-Setup
SetupIconFile=..\src\LuckyGames.App\Assets\app.ico
UninstallDisplayIcon={app}\LuckyGames.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "vietnamese"; MessagesFile: "Vietnamese.isl"

[Tasks]
Name: "desktopicon"; Description: "Tạo lối tắt trên màn hình"; GroupDescription: "Lối tắt:"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\LuckyGames"; Filename: "{app}\LuckyGames.exe"
Name: "{autodesktop}\LuckyGames"; Filename: "{app}\LuckyGames.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\LuckyGames.exe"; Description: "Mở LuckyGames"; Flags: nowait postinstall skipifsilent
