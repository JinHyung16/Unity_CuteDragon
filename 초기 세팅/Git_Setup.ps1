<#
    ============================================================================
     Git for Windows 설치 / PATH 수리  (PC 당 한 번)
    ============================================================================
     Unity 는 git 패키지(com.coplaydev.unity-mcp 등)를 받을 때 PATH 에서
     git.exe 를 찾는다. 설치할 때 "Adjust your PATH environment" 를
     'Use Git from Git Bash only' 로 고르면 Unity 가 git 을 못 찾아
     Package Manager 에 빨간 느낌표가 뜬다. 설치 프로그램을 다시 돌려도
     이전 선택을 재사용하므로 몇 번 깔아도 증상이 같다.

     그래서 이 스크립트는 PATH 옵션(/o:PathOption=Cmd)을 명시해 덮어 설치한다.
     CRLF 옵션도 팀 기준(core.autocrlf=true)으로 못 박는다.
    ============================================================================
#>

# 팀 전체를 특정 버전으로 못 박고 싶을 때만 채운다. 예: '2.53.0'
# 비워 두면 최신을 설치한다. Git 은 클라이언트 버전이 달라도 리포가 깨지지 않으므로
# 보통 비워 두는 게 맞다. 맞춰야 하는 것은 버전이 아니라 PATH 옵션과 CRLF 옵션이다.
$PinVersion = ''

$GitCmdPath = 'C:\Program Files\Git\cmd\git.exe'
$MinVersion = [Version]'2.30'

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "[OK] $msg" -ForegroundColor Green }
function Write-Warn2($msg) { Write-Host "[주의] $msg" -ForegroundColor Yellow }
function Write-Err2($msg) { Write-Host "[실패] $msg" -ForegroundColor Red }
function Write-Info($msg) { Write-Host "     $msg" -ForegroundColor Gray }

function Read-YesNo($question, $defaultYes) {
    if ($defaultYes) { $hint = '[Y/n]' } else { $hint = '[y/N]' }
    $answer = Read-Host "$question $hint"
    $answer = $answer.Trim()
    if ($answer -eq '') { return $defaultYes }
    if ($answer -match '^(y|yes)$') { return $true }
    return $false
}

function Show-Manual {
    Write-Host ''
    Write-Host '============================================================' -ForegroundColor White
    Write-Host ' 수동 설치 안내' -ForegroundColor White
    Write-Host '============================================================' -ForegroundColor White
    Write-Info '1) https://git-scm.com/download/win 접속'
    Write-Info '2) "Git for Windows/x64 Setup" 다운로드 후 실행'
    Write-Info '3) 설치 중 "Adjust your PATH environment" 화면에서'
    Write-Host ''
    Write-Host '      Git from the command line and also from 3rd-party software' -ForegroundColor Yellow
    Write-Host ''
    Write-Info '   를 반드시 고르세요. "Use Git from Git Bash only" 를 고르면'
    Write-Info '   Unity 가 git 을 못 찾아 지금 문제가 그대로 남습니다.'
    Write-Info '4) 나머지는 기본값 그대로 [Next]'
    Write-Info '5) 설치가 끝나면 Unity 와 Unity Hub 를 완전히 종료하고 다시 실행'
    Write-Host ''
    exit 1
}

function Stop-Here($msg) {
    Write-Host ''
    Write-Host $msg -ForegroundColor Yellow
    exit 0
}

Write-Host '============================================================' -ForegroundColor White
Write-Host ' Git for Windows - 설치 / PATH 수리' -ForegroundColor White
Write-Host '============================================================' -ForegroundColor White

$isAdmin = ([Security.Principal.WindowsPrincipal] `
    [Security.Principal.WindowsIdentity]::GetCurrent()
    ).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warn2 '관리자 권한이 아닙니다. 설치 단계에서 UAC 창이 한 번 뜹니다.'
    Write-Info '창이 뜨면 [예] 를 누르세요.'
}

# ---------------------------------------------------------------------------
# 1) 현재 상태
# ---------------------------------------------------------------------------
Write-Step '1/4  현재 Git 상태를 확인합니다.'

$found = @()
try {
    $found = @(& where.exe git 2>$null)
} catch {
    $found = @()
}

$pathOk = $false
foreach ($p in $found) {
    Write-Info "발견: $p"
    if ($p -like '*\Git\cmd\git.exe') { $pathOk = $true }
}

$curVersion = $null
if ($found.Count -eq 0) {
    Write-Info 'PATH 에 git 이 없습니다.'
} else {
    $raw = (& git --version 2>$null) -join ' '
    Write-Info "버전: $raw"
    $m = [regex]::Match($raw, '(\d+)\.(\d+)\.(\d+)')
    if ($m.Success) {
        $curVersion = [Version]::new([int]$m.Groups[1].Value, [int]$m.Groups[2].Value, [int]$m.Groups[3].Value)
    }
}

$versionOk = ($curVersion -ne $null) -and ($curVersion -ge $MinVersion)

if ($found.Count -eq 0) {
    Write-Host ''
    if (-not (Read-YesNo 'Git 을 설치할까요?' $true)) {
        Stop-Here '설치를 안 합니다.'
    }
} elseif (-not $pathOk) {
    Write-Host ''
    Write-Warn2 'git 은 있지만 3rd-party 프로그램용 경로가 아닙니다.'
    Write-Info 'Git\cmd\git.exe 가 PATH 에 없음 = Unity 가 못 찾는 상태입니다.'
    Write-Host ''
    if (-not (Read-YesNo 'PATH 옵션을 고쳐 덮어 설치할까요?' $true)) {
        Stop-Here '설치를 안 합니다.'
    }
} elseif (-not $versionOk) {
    Write-Host ''
    Write-Warn2 "Git 버전이 낮습니다. 최소 $MinVersion 이상이 필요합니다."
    Write-Host ''
    if (-not (Read-YesNo '새 버전을 설치할까요?' $true)) {
        Stop-Here '설치를 안 합니다.'
    }
} else {
    Write-Host ''
    Write-Ok 'Git 이 정상입니다. Unity 도 이 경로를 찾을 수 있습니다.'
    Write-Host ''
    if (-not (Read-YesNo '그래도 다시 설치할까요?' $false)) {
        Stop-Here '재설치를 안 합니다.'
    }
}

# ---------------------------------------------------------------------------
# 2) 설치 방식
# ---------------------------------------------------------------------------
Write-Step '2/4  설치 방식을 고릅니다.'
Write-Info '덮어 설치가 기본이다. 기존 설정을 남기고 PATH 옵션만 바로잡는다.'
Write-Info '완전 제거는 기존 Git 을 지운다. 다른 도구가 이 Git 을 쓰고 있으면'
Write-Info '같이 멈출 수 있으니 필요할 때만 고른다.'

$purge = $false
if ($found.Count -gt 0) {
    Write-Host ''
    $purge = Read-YesNo '기존 Git 을 완전히 제거하고 새로 설치할까요?' $false
}

# ---------------------------------------------------------------------------
# 3) 설치
# ---------------------------------------------------------------------------
Write-Step '3/4  설치를 진행합니다.'

$winget = Get-Command winget -ErrorAction SilentlyContinue
if ($winget -eq $null) {
    Write-Warn2 'winget 이 없습니다. 수동 설치로 안내합니다.'
    Show-Manual
}

if ($purge) {
    Write-Info '기존 Git 제거 중...'
    & winget uninstall --id Git.Git --exact --silent
}

$override = '/VERYSILENT /NORESTART /NOCANCEL /SP- /o:PathOption=Cmd /o:CRLFOption=CRLFAlways /o:BashTerminalOption=ConHost'
$wingetArgs = @('install', '--id', 'Git.Git', '--exact', '--architecture', 'x64',
          '--accept-package-agreements', '--accept-source-agreements',
          '--override', $override)
if ($PinVersion -ne '') {
    $wingetArgs += @('--version', $PinVersion)
    Write-Info "Git for Windows x64 $PinVersion 설치 중... 몇 분 걸립니다."
} else {
    Write-Info 'Git for Windows x64 최신 버전 설치 중... 몇 분 걸립니다.'
}

& winget @wingetArgs
$exit = $LASTEXITCODE

if ($exit -ne 0) {
    Write-Warn2 "winget 설치가 실패했습니다. exit=$exit"
    Show-Manual
}

# ---------------------------------------------------------------------------
# 4) 검증
# ---------------------------------------------------------------------------
Write-Step '4/4  설치 결과를 확인합니다.'

if (-not (Test-Path $GitCmdPath)) {
    Write-Err2 "$GitCmdPath 가 없습니다. 설치가 끝나지 않았거나 다른 위치에 깔렸습니다."
    Show-Manual
}

Write-Info ((& $GitCmdPath --version) -join ' ')
& $GitCmdPath lfs version > $null 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Ok 'git-lfs 포함 확인'
} else {
    Write-Warn2 'git-lfs 가 안 보입니다. Git for Windows 최신 버전으로 다시 설치하세요.'
}

Write-Host ''
Write-Host '============================================================' -ForegroundColor Yellow
Write-Host ' Unity 를 반드시 완전히 껐다 켜세요' -ForegroundColor Yellow
Write-Host '============================================================' -ForegroundColor Yellow
Write-Info 'Unity 와 Unity Hub 는 실행될 때 PATH 를 복사해 들고 있습니다.'
Write-Info '지금 켜져 있는 Unity 는 아직 옛 PATH 라 git 을 못 찾습니다.'
Write-Host ''
Write-Info '1) Unity 종료'
Write-Info '2) Unity Hub 종료. 창만 닫으면 트레이에 남으니'
Write-Info '   트레이 아이콘 우클릭 - 종료까지 하세요.'
Write-Info '3) Hub 다시 실행 - 프로젝트 열기'
Write-Host ''

if (Get-Process -Name 'Unity' -ErrorAction SilentlyContinue) {
    Write-Warn2 'Unity 가 아직 실행 중입니다.'
}
if (Get-Process -Name 'Unity Hub' -ErrorAction SilentlyContinue) {
    Write-Warn2 'Unity Hub 가 아직 실행 중입니다.'
}

Write-Host ''
Write-Info '다음: 같은 폴더의 "1. Git LFS 설정.bat"'
exit 0
