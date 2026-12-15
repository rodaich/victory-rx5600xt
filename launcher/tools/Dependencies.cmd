@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\Check-Dependencies.ps1" -OpenMissing
echo.
pause
