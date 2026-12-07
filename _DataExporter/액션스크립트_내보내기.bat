@echo off
chcp 65001 >nul
setlocal

:: 액션 스크립트 내보내기 — 기획이 누른다
::   입력 : _DataExporter\ActionScript\Design\**\*.js   (기획이 만지는 원본)
::   출력 : Assets\GameData\ActionScripts\**\*.txt     (게임이 읽는 사본)
::
:: 없는 것은 만들고, 달라진 것은 덮고, 원본에서 지운 것은 사본에서도 지운다.
:: 엑셀과 무관하다. 데이터_내보내기.bat 은 따로 누른다.

set "ROOT=%~dp0.."
set "RUNNER=%~dp0내부\액션스크립트동기화.py"

where python >nul 2>nul
if errorlevel 1 (
    echo [오류] python 이 없다. 설치하고 다시 눌러라.
    pause
    exit /b 1
)

if not exist "%RUNNER%" (
    echo [오류] 스크립트가 없다: %RUNNER%
    pause
    exit /b 1
)

echo.
echo ====================================
echo    액션 스크립트 내보내기
echo ====================================
echo.

set PYTHONIOENCODING=utf-8
python "%RUNNER%"
if errorlevel 1 (
    echo.
    echo [실패] 위 사유를 보고 고친 뒤 다시 눌러라.
    pause
    exit /b 1
)

echo.
echo [성공] 유니티로 돌아가면 자동으로 임포트된다.
echo.
pause
exit /b 0
