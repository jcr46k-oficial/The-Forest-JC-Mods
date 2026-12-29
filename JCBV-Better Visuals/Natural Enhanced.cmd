@echo off
setlocal
set "PSModulePath=%SystemRoot%\System32\WindowsPowerShell\v1.0\Modules"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -NoLogo -File "%~dp0Visual.ps1" -Accion Perfil -Perfil NaturalEnhanced
set "result=%errorlevel%"
echo.
pause
exit /b %result%
