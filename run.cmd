@echo off
setlocal
set "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0avalonia\tools\Dotnet.ps1" run --project src/EveWindowArranger.Desktop %*
exit /b %errorlevel%
