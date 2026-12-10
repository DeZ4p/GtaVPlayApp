@echo off
setlocal
REM ═══════════════════════════════════════════════════════════════
REM File        : PUSH-ALL.bat (.bat)
REM Description : Push the new banner, social preview, screenshot and README to GitHub.
REM Author      : DeZ4p | https://t.me/DeZ4p | https://github.com/DeZ4p | babak.inj3ct0r@gmail.com
REM Usage       : run this file from the repository root (the folder with GtaVPlayApp.csproj)
REM ═══════════════════════════════════════════════════════════════
cd /d "%~dp0"

if not exist "GtaVPlayApp.csproj" (
    echo.
    echo   ERROR: this script must be inside the project folder.
    echo   Put it next to GtaVPlayApp.csproj and run it again.
    echo.
    pause
    exit /b 1
)

echo.
echo  ==^> staging files
git add -A

echo  ==^> committing
git commit -m "docs: professional banner, social preview, app screenshot and expanded README"

echo  ==^> pushing
git push

echo.
echo  DONE. Open: https://github.com/DeZ4p/GtaVPlayApp
echo.
echo  Optional, on GitHub:
echo    - Settings ^> General ^> Social preview ^> upload docs\social-preview.png
echo    - Releases ^> Draft a new release with tag v1.0.0 and attach the two build files
echo.
pause
