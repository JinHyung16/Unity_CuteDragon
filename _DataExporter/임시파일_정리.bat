@echo off
chcp 65001 >nul
setlocal

:: 임시파일 정리 — 아무나 누른다
::   대상 : %LOCALAPPDATA%\Temp\claude 아래의 스크린샷(png 등)과 태스크 출력(.output)
::   기준 : 2시간보다 오래된 것만 지운다. 돌고 있는 세션의 새 파일은 건드리지 않는다
::   미리보기 : 임시파일_정리.bat dry   (지울 개수와 용량만 보여 준다)

set "RUNNER=%~dp0내부\임시파일정리.py"

where python >nul 2>nul
if errorlevel 1 (
    echo [오류] python 이 없다. 설치하고 다시 눌러라.
    pause
    exit /b 1
)

if /i "%~1"=="dry" (
    python -X utf8 "%RUNNER%" --dry
) else (
    python -X utf8 "%RUNNER%"
)
pause
