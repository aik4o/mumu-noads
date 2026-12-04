@echo off
setlocal DisableDelayedExpansion
set "PowerShellExe=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if "%~1"=="" goto run_default
"%PowerShellExe%" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0MuMu-NoAds.ps1" %*
exit /b %errorlevel%

:run_default
"%PowerShellExe%" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0MuMu-NoAds.ps1" apply
set "RunResult=%errorlevel%"
pause
exit /b %RunResult%
