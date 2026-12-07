@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo.
echo ====================================
echo    Action Script 태그 확장 설치
echo ====================================
echo.

:: 이 bat 이 있는 폴더 기준이다 — 절대 경로를 적지 않는다.
:: 저장소를 어디에 받아 뒀든, 사용자 이름이 무엇이든 그대로 맞는다.
set "SRC=%~dp0ActionScript\Pipeline\Tools\vscode-actionscript"
set "DEST=%USERPROFILE%\.vscode\extensions\actionscript-tags-0.1.0"
set "VOCAB=%~dp0ActionScript\Pipeline\Vocabulary"

if not exist "%SRC%\package.json" (
    echo [오류] 확장 폴더를 찾을 수 없다:
    echo        %SRC%
    echo        이 bat 은 _DataExporter 폴더 안에 있어야 한다.
    pause
    exit /b 1
)
if not exist "%VOCAB%" (
    echo [경고] 어휘 원장 폴더가 없다: %VOCAB%
    echo        유니티를 한 번 켜면 자동으로 만들어진다. 설치는 계속한다.
    echo.
)

echo    확장 원본 : %SRC%
echo    설치 위치 : %DEST%
echo.

:: 이미 있는 것을 걷어낸다 (복사본이든 링크든)
if exist "%DEST%" (
    fsutil reparsepoint query "%DEST%" >nul 2>nul
    if !errorlevel! equ 0 (
        echo [정리] 예전 링크를 지운다
        rmdir "%DEST%" 2>nul
    ) else (
        echo [정리] 예전 복사본을 지운다
        rmdir /s /q "%DEST%" 2>nul
    )
)

if not exist "%USERPROFILE%\.vscode\extensions" (
    mkdir "%USERPROFILE%\.vscode\extensions" 2>nul
)

:: 1순위 — 링크. 저장소를 고치면 VS Code 를 다시 켜는 것만으로 반영된다
mklink /J "%DEST%" "%SRC%" >nul 2>nul
if %errorlevel% equ 0 (
    echo [완료] 링크로 걸었다 - 저장소를 고치면 그대로 반영된다
    set "MODE=link"
    goto verify
)

:: 2순위 — 복사. 링크가 막힌 환경용. 확장이 바뀌면 이 bat 을 다시 돌린다
echo [알림] 링크를 못 걸어서 복사로 설치한다
xcopy "%SRC%" "%DEST%\" /E /I /Y /Q >nul
if %errorlevel% neq 0 (
    echo [오류] 복사에 실패했다. VS Code 를 닫고 다시 시도한다.
    pause
    exit /b 1
)
echo [완료] 복사로 설치했다 - 확장이 바뀌면 이 bat 을 다시 돌린다
set "MODE=copy"

:verify
if not exist "%DEST%\extension.js" (
    echo [오류] 설치 확인 실패 - extension.js 가 없다
    pause
    exit /b 1
)

echo.
echo ====================================
echo    [성공] 설치 완료 (%MODE%)
echo ====================================
echo.
echo  1. VS Code 를 완전히 닫고 다시 켠다.
echo  2. 이 저장소를 **폴더로** 연다 (파일 하나만 열면 원장을 못 찾는다).
echo  3. ActionScript\Design\ 의 .js 파일을 연다.
echo  4. 대괄호 [ 를 치면 그 자리에 올 수 있는 태그만 뜬다. / 를 누르면 검색창.
echo.
echo  태그 사전은 ActionScript\태그사전.html 을 브라우저로 열면 된다.
echo.
pause
exit /b 0
