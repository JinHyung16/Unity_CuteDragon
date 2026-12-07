@echo off
chcp 65001 >nul
setlocal

echo.
echo ====================================
echo    Action Script 태그 문서 생성
echo ====================================
echo.

:: 이 bat 이 있는 폴더 기준이다 — 절대 경로를 적지 않는다.
:: 어휘 원장(Vocabulary)은 유니티가 C# 카탈로그에서 만든다. 이 배치는 그 원장으로 문서를 굽는다.
set "SCRIPT_DIR=%~dp0..\ActionScript\Pipeline"

where node >nul 2>nul
if %errorlevel% neq 0 (
    echo [오류] Node.js 가 없다. https://nodejs.org 에서 설치한다.
    pause
    exit /b 1
)
if not exist "%SCRIPT_DIR%\Vocabulary" (
    echo [오류] 어휘 원장이 없다: %SCRIPT_DIR%\Vocabulary
    echo        유니티를 한 번 켜면 C# 카탈로그에서 자동으로 만들어진다.
    pause
    exit /b 1
)

cd /d "%SCRIPT_DIR%"

node Tools\gen-docs.js
if %errorlevel% neq 0 goto failed

node Tools\gen-reference.js
if %errorlevel% neq 0 goto failed

echo.
echo ====================================
echo    [성공] 문서를 다시 만들었다
echo ====================================
echo.
echo    문법서.md       표 하나로 훑는 것
echo    태그사전.html   검색되는 태그 사전 (브라우저로 연다)
echo.
echo    둘 다 커밋해서 기획에게 올린다.
echo.
pause
exit /b 0

:failed
echo.
echo [오류] 문서 생성에 실패했다. 위 로그를 본다.
pause
exit /b 1
