@echo off
REM ==========================================================================
REM  MCP for Unity - one-click setup for new team members (Windows)
REM  Just double-click this file.
REM  The real work is done by Unity_Mcp_Setup.ps1 (PowerShell).
REM ==========================================================================
setlocal
echo.
echo   MCP for Unity Setup starting...
echo.

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Unity_Mcp_Setup.ps1"
set "EXITCODE=%ERRORLEVEL%"

echo.
if "%EXITCODE%"=="0" (
    echo   [SUCCESS] Setup completed.
) else (
    echo   [FAILED] Check the messages above. ^(exit=%EXITCODE%^)
)
echo.
pause
endlocal & exit /b %EXITCODE%
