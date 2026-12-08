@echo off
setlocal
set "PLAYER=%~dp0Builds\Windows\Sea2.exe"
if not exist "%PLAYER%" (
  echo Windows player missing: Builds\Windows\Sea2.exe
  pause
  exit /b 1
)
start "Sea2 Port Preview" /D "%~dp0Builds\Windows" "%PLAYER%" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "%~dp0Logs\player-manual.log"
exit /b 0
