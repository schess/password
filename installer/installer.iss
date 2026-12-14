; Установщик PasswordGen для Windows x64.
; Логика: при каждом запуске проверяем реестр на наличие x64 .NET Desktop Runtime 8.
;   есть    -> в Program Files кладём только программу (~1 МБ, каталог dist)
;   нет     -> разворачиваем portable-сборку вместе со средой .NET (dist-portable)
; Сборка в CI: ISCC.exe /DMyAppVersion=X.Y.Z installer\installer.iss

#define MyAppName "PasswordGen"
#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif

[Setup]
AppId={{C79AA623-6F92-4A0A-95AD-0180FB49197E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=schess
AppPublisherURL=https://github.com/schess/password
AppSupportURL=https://github.com/schess/password/issues
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppName}.exe
OutputDir=..
OutputBaseFilename={#MyAppName}-Setup-win-x64
SetupIconFile=..\src\PasswordGen\app.ico
; во время установки приложение не должно держать файлы (одиночный экземпляр даёт известное имя мьютекса)
AppMutex=PasswordGen.SingleInstance
CloseApplications=yes
RestartApplications=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=no
VersionInfoVersion={#MyAppVersion}
DisableFinishedPage=no

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; полная перезапись каталога: чистое обновление и корректное переключение
; лёгкий <-> portable состав файлов при повторном запуске установщика
Type: filesandordirs; Name: "{app}"

[Files]
; два набора файлов, выбираем на лету функцией проверки
Source: "..\dist\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: UseLightBuild
Source: "..\dist-portable\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: UsePortableBuild

[Icons]
; ярлык прямо в «Пуске» (в корне списка программ), как запрошено
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppName}.exe"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppName}.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppName}.exe"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[Code]
// Локальные const внутри функций Pascal Script не поддерживает — только глобальные.
// Внутри [Code] комментарии — только //, { } или /* */ (точка с запятой
// как комментарий не понимается и ломает разбор секции)
const
  DesktopRuntimeKey = 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App';
var
  DotNet8Present: Boolean;

// Ищем x64 .NET Desktop Runtime 8.x в реестре: машинная (HKLM) и пользовательская (HKCU) установка.
// Ключ sharedfx содержит по подразделу на каждую установленную версию, имена разделов — номера версий.
// HKLM/HKCU дают 64-битное представление, т.к. установщик работает в 64-битном режиме установки
// (ArchitecturesInstallIn64BitMode).
function HasDesktopRuntime8: Boolean;
var
  Root, I, J: Integer;
  Names: TArrayOfString;
  V, Where: String;
begin
  Result := False;
  for I := 0 to 1 do
  begin
    if I = 0 then begin Root := HKLM; Where := 'HKLM' end
    else begin Root := HKCU; Where := 'HKCU' end;
    if RegGetSubkeyNames(Root, DesktopRuntimeKey, Names) then
      for J := 0 to GetArrayLength(Names) - 1 do
      begin
        V := Names[J];
        // нужна стабильная 8.x (без суффиксов -preview / -rc)
        if (Copy(V, 1, 2) = '8.') and (Pos('-', V) = 0) then
        begin
          Log('найден .NET Desktop Runtime ' + V + ' (' + Where + ')');
          Result := True;
          Exit;
        end;
      end;
  end;
end;

function UseLightBuild: Boolean;
begin
  Result := DotNet8Present;
end;

function UsePortableBuild: Boolean;
begin
  Result := not DotNet8Present;
end;

procedure InitializeWizard;
var
  Page: TWizardPage;
  Label_: TNewStaticText;
begin
  DotNet8Present := HasDesktopRuntime8;
  // BoolToStr в Pascal Script Inno Setup нет — логируем явно
  if DotNet8Present then
    Log('DotNet8Present=True')
  else
    Log('DotNet8Present=False');

  Page := CreateCustomPage(wpWelcome,
    'Способ установки',
    'Установщик сам выбирает, что разворачивать в Program Files.');
  Label_ := TNewStaticText.Create(Page.Surface);
  Label_.Parent := Page.Surface;
  Label_.Align := alTop;
  Label_.AutoSize := False;
  Label_.WordWrap := True;
  Label_.Width := Page.SurfaceWidth;
  Label_.Height := ScaleY(48);
  if DotNet8Present then
    Label_.Caption := 'В системе обнаружен .NET Desktop Runtime 8 — программа установится в лёгком варианте ' +
                      'без копирования среды .NET (несколько мегабайт).'
  else
    Label_.Caption := '.NET Desktop Runtime 8 не обнаружен — программа установится вместе со средой ' +
                      'выполнения .NET (около 150 МБ в Program Files). Ничего дополнительно скачивать и ставить не нужно.';
end;
