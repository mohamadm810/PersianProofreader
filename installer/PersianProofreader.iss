#ifndef SetupVersion
  #define SetupVersion "0.0.0"
#endif

[Setup]
AppId={{A1B2C3D4-E5F6-47A8-9012-3456789ABCDE}
AppName=ویراستار فارسی برای Microsoft Word
AppVersion={#SetupVersion}
AppPublisher=PersianProofreader
DefaultDirName={tmp}\PersianProofreader-{#SetupVersion}
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
Uninstallable=no
CreateAppDir=no
OutputDir=..\dist
OutputBaseFilename=PersianProofreader-Word-Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Files]
Source: "..\dist\PersianProofreader-Word-Test-Bundle\*"; DestDir: "{tmp}\PersianProofreader-{#SetupVersion}"; Flags: recursesubdirs createallsubdirs

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  PackageRoot: String;
  CommandLine: String;
begin
  if CurStep = ssPostInstall then
  begin
    PackageRoot := ExpandConstant('{tmp}\PersianProofreader-{#SetupVersion}');
    CommandLine := '/D /C ""' + PackageRoot + '\Install.bat""';
    if not Exec(ExpandConstant('{sys}\cmd.exe'), CommandLine, PackageRoot, SW_SHOW, ewWaitUntilTerminated, ResultCode) then
      RaiseException('اجرای نصب‌کننده افزونه آغاز نشد. بسته را دوباره دانلود و استخراج کنید.');
    if ResultCode <> 0 then
      RaiseException(Format('نصب افزونه ناموفق بود (کد %d). پنجره نصب را بررسی کنید و در صورت نیاز گزارش خطا را ارسال کنید.', [ResultCode]));
    DelTree(PackageRoot, True, True, True);
  end;
end;
