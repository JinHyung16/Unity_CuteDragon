@echo off
REM ==========================================================================
REM  Git for Windows - install / PATH repair (once per machine)
REM  Just double-click this file.
REM  The real work is done by Git_Setup.ps1 (PowerShell).
REM
REM  Keep this launcher ASCII-only. A long UTF-8 batch file with "chcp 65001"
REM  drifts on block boundaries and cmd starts executing lines mid-way.
REM  Korean text belongs in the .ps1.
REM ==========================================================================
setlocal
echo.
echo   Git setup starting...
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Git_Setup.ps1"
set "EXITCODE=%ERRORLEVEL%"

echo.
if "%EXITCODE%"=="0" (
    echo   [DONE] exit=%EXITCODE%
) else (
    echo   [CHECK] See the messages above. exit=%EXITCODE%
)
echo.
pause
endlocal & exit /b %EXITCODE%
