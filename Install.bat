@echo off
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Install-WordAddIn.ps1"
set "INSTALL_EXIT=%ERRORLEVEL%"
if not "%INSTALL_EXIT%"=="0" (
  echo.
  echo PersianProofreader installation failed with exit code %INSTALL_EXIT%.
  pause
  exit /b %INSTALL_EXIT%
)
exit /b 0
