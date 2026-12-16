#ifndef SetupVersion
  #define SetupVersion "0.0.0"
#endif

[Setup]
AppId={{A1B2C3D4-E5F6-47A8-9012-3456789ABCDE}
AppName=مدیریت ویراستار فارسی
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
WizardResizable=yes
RightToLeft=yes
RightToLeftLayout=yes
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Files]
Source: "..\dist\PersianProofreader-Word-Test-Bundle\*"; DestDir: "{tmp}\PersianProofreader-{#SetupVersion}"; Flags: recursesubdirs createallsubdirs

[Code]
var
  ActionPage: TWizardPage;
  InstallRadio: TNewRadioButton;
  ModifyRadio: TNewRadioButton;
  RepairRadio: TNewRadioButton;
  RemoveRadio: TNewRadioButton;
  VersionLabel: TNewStaticText;
  InfoLabel: TNewStaticText;

const
  ActionInstall = 0;
  ActionModify = 1;
  ActionRepair = 2;
  ActionRemove = 3;

function SelectedAction: Integer;
begin
  if InstallRadio.Checked then Result := ActionInstall
  else if ModifyRadio.Checked then Result := ActionModify
  else if RepairRadio.Checked then Result := ActionRepair
  else Result := ActionRemove;
end;

procedure AddActionRadio(var Radio: TNewRadioButton; Top: Integer; CaptionText: String; IsChecked: Boolean);
begin
  Radio := TNewRadioButton.Create(WizardForm);
  Radio.Parent := ActionPage.Surface;
  Radio.Left := ScaleX(18);
  Radio.Top := ScaleY(Top);
  Radio.Width := ActionPage.SurfaceWidth - ScaleX(36);
  Radio.Height := ScaleY(46);
  Radio.Caption := CaptionText;
  Radio.Checked := IsChecked;
  Radio.Font.Size := 11;
  Radio.Font.Style := [fsBold];
end;

procedure InitializeWizard;
var
  IntroLabel: TNewStaticText;
begin
  ActionPage := CreateCustomPage(wpWelcome,
    'مدیریت ویراستار فارسی',
    'عملیات موردنظر را انتخاب کنید.');

  IntroLabel := TNewStaticText.Create(WizardForm);
  IntroLabel.Parent := ActionPage.Surface;
  IntroLabel.Left := ScaleX(18);
  IntroLabel.Top := ScaleY(8);
  IntroLabel.Width := ActionPage.SurfaceWidth - ScaleX(36);
  IntroLabel.Height := ScaleY(42);
  IntroLabel.Caption := 'نصب، به‌روزرسانی، تعمیر یا حذف افزونه Microsoft Word';
  IntroLabel.Font.Size := 12;
  IntroLabel.Font.Style := [fsBold];

  AddActionRadio(InstallRadio, 66, 'نصب یا به‌روزرسانی ویراستار فارسی', True);
  AddActionRadio(ModifyRadio, 122, 'مدیریت واژه‌نامه و تنظیمات کاربر', False);
  AddActionRadio(RepairRadio, 178, 'تعمیر نصب و بازیابی فایل‌های افزونه', False);
  AddActionRadio(RemoveRadio, 234, 'حذف ویراستار فارسی از رایانه', False);

  InfoLabel := TNewStaticText.Create(WizardForm);
  InfoLabel.Parent := ActionPage.Surface;
  InfoLabel.Left := ScaleX(18);
  InfoLabel.Top := ScaleY(292);
  InfoLabel.Width := ActionPage.SurfaceWidth - ScaleX(36);
  InfoLabel.Height := ScaleY(42);
  InfoLabel.Caption := 'پیش از ادامه، تمام پنجره‌های Microsoft Word را ببندید.';
  InfoLabel.Font.Size := 9;

  VersionLabel := TNewStaticText.Create(WizardForm);
  VersionLabel.Parent := ActionPage.Surface;
  VersionLabel.Left := ScaleX(18);
  VersionLabel.Top := ScaleY(338);
  VersionLabel.Width := ActionPage.SurfaceWidth - ScaleX(36);
  VersionLabel.Height := ScaleY(24);
  VersionLabel.Caption := 'نسخه بسته: {#SetupVersion}';
  VersionLabel.Font.Size := 9;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = ActionPage.ID then
  begin
    if (SelectedAction <> ActionRemove) and
       (SelectedAction <> ActionModify) and
       (GetSystemMetrics(0) = 0) then
    begin
      Result := False;
    end;
  end;
end;

procedure RunBundledCommand(const BatchName: String; const PackageRoot: String);
var
  ResultCode: Integer;
  CommandLine: String;
begin
  CommandLine := '/D /C ""' + PackageRoot + '\' + BatchName + '""';
  if not Exec(ExpandConstant('{sys}\cmd.exe'), CommandLine, PackageRoot,
       SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    RaiseException('اجرای عملیات انتخاب‌شده آغاز نشد.');
  if ResultCode <> 0 then
    RaiseException(Format('عملیات ناموفق بود (کد %d). Word را ببندید و دوباره تلاش کنید.', [ResultCode]));
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  PackageRoot: String;
  InstallDirectory: String;
  DataDirectory: String;
  RegistryPath: String;
begin
  if CurStep <> ssPostInstall then Exit;

  PackageRoot := ExpandConstant('{tmp}\PersianProofreader-{#SetupVersion}');
  InstallDirectory := ExpandConstant('{localappdata}\Programs\PersianProofreader');
  DataDirectory := ExpandConstant('{localappdata}\PersianProofreader');
  RegistryPath := 'HKCU\Software\Microsoft\Office\Word\Addins\PersianProofreader.AddIn';

  case SelectedAction of
    ActionInstall:
      begin
        if DirExists(InstallDirectory) or RegKeyExists(HKEY_CURRENT_USER, RegistryPath) then
          RunBundledCommand('ApplyUpdate.bat', PackageRoot)
        else
          RunBundledCommand('Install.bat', PackageRoot);
      end;
    ActionModify:
      begin
        if not DirExists(InstallDirectory) then
          RaiseException('نصب ویراستار فارسی پیدا نشد.');
        if not DirExists(DataDirectory) then
          ForceDirectories(DataDirectory);
        if not Exec(ExpandConstant('{win}\explorer.exe'), '"' + DataDirectory + '"',
             '', SW_SHOW, ewNoWait, ResultCode) then
          RaiseException('باز کردن پوشه تنظیمات امکان‌پذیر نشد.');
      end;
    ActionRepair:
      RunBundledCommand('ApplyUpdate.bat', PackageRoot);
    ActionRemove:
      RunBundledCommand('Uninstall.bat', PackageRoot);
  end;

  DelTree(PackageRoot, True, True, True);
end;
