@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Uninstall-WordAddIn.ps1"
if errorlevel 1 pause
