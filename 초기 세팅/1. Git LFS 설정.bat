@echo off
chcp 65001 >nul
setlocal

echo ==========================================
echo    Git LFS Setup (run once per machine)
echo ==========================================
echo.

:: 이 배치는 <repo 루트>\초기 세팅\ 안에 있다
cd /d "%~dp0.."

:: 1) git 확인
where git >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] Git이 설치되어 있지 않습니다.
    echo    같은 폴더의 "0. Git 설치.bat" 을 먼저 실행하세요.
    echo     pause
    exit /b 1
)

:: 2) git-lfs 확인
git lfs version >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] git-lfs를 찾을 수 없습니다.
    echo    https://git-lfs.com  에서 설치하거나 최신 Git for Windows로 갱신하세요.
    pause
    exit /b 1
)

echo [1/2] git-lfs 활성화...
git lfs install
if %errorlevel% neq 0 (
    echo [ERROR] git lfs install 실패.
    pause
    exit /b 1
)

echo.
echo [2/2] LFS 파일(엑셀 등) 내려받기...
git lfs pull
if %errorlevel% neq 0 (
    echo [WARN] git lfs pull 실패(원격 미설정/네트워크 확인). 활성화 자체는 완료됨.
)

echo.
echo [DONE] Git LFS 준비 완료! 이제 .xlsx 등이 정상적으로 커밋/체크아웃됩니다.
echo.
pause
exit /b 0
