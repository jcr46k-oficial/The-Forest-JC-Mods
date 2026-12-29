@echo off
setlocal
set "PSModulePath=%SystemRoot%\System32\WindowsPowerShell\v1.0\Modules"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -NoLogo -File "%~dp0..\JCMods\Gestionar.ps1" -Accion JCQOL -Opcion 1
set "result=%errorlevel%"
echo.
pause
exit /b %result%
