@echo off
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Uninstall-WordAddIn.ps1"
set "UNINSTALL_EXIT=%ERRORLEVEL%"
if not "%UNINSTALL_EXIT%"=="0" (
  echo.
  echo PersianProofreader uninstall failed with exit code %UNINSTALL_EXIT%.
  pause
  exit /b %UNINSTALL_EXIT%
)
exit /b 0
