@echo off
REM ═══════════════════════════════════════════════════════════════
REM File        : FIRST-PUSH.bat (.bat)
REM Description : Double-click wrapper that publishes this project to github.com/DeZ4p/GtaVPlayApp
REM Author      : DeZ4p | https://t.me/DeZ4p | https://github.com/DeZ4p | babak.inj3ct0r@gmail.com
REM ═══════════════════════════════════════════════════════════════
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-to-github.ps1" %*
echo.
pause
