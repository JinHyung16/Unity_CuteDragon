<#
    ============================================================================
     MCP for Unity - 자동 설치 / Claude Code 자동 설정 스크립트
    ============================================================================
     신규 팀원용 원클릭 셋업 스크립트입니다.
     Unity 에디터의 "MCP for Unity" 창에서 [Configure] 버튼을 누르는 것과
     동일한 클라이언트 설정을 커맨드라인에서 자동으로 수행합니다.

     하는 일 (순서대로):
       1) Unity 에디터 실행 확인 (Server/Session 은 에디터가 켜져 있어야 동작)
          -> 안 켜져 있으면 "켜세요" 안내 후 키 입력 대기, 키 누르면 종료(=Unity 켜고 재실행)
       2) MCP for Unity 요구사항 설치 (신규 팀원): Python 3.10+ 확인/설치
       3) uv / uvx (MCP 서버 실행기) 확인, 없으면 자동 설치
       4) Claude Code CLI(claude) 확인, 없으면 자동 설치 (로그인은 최초 1회 수동)
          -> 여기까지 완료되면 "준비되면 아무 키" 대기
       5) 이 Unity 프로젝트에 설치된 MCP for Unity 패키지 버전 자동 감지
       6) 기존 UnityMCP 등록(모든 scope)을 정리한 뒤, stdio 트랜스포트로 재등록
          (= Client Configuration "Configured")
          -> claude mcp add --scope local --transport stdio UnityMCP -- <uvx> --from mcpforunityserver==<ver> mcp-for-unity

     * Unity 패키지 자체(com.coplaydev.unity-mcp)는 Packages/manifest.json 에
       이미 등록되어 있어, 프로젝트를 Unity로 열면 자동으로 설치됩니다.
    ============================================================================
#>

$ErrorActionPreference = 'Stop'

# --- UX 출력 헬퍼 (색상으로 상태를 직관적으로 구분) ---------------------------
#   ==> 진행 단계(Cyan)  /  [OK] 성공(Green)  /  [!] 경고(Yellow)  /  [X] 실패(Red)
#   >> 안내(Gray)  /  사용자 입력 필요 프롬프트(검정 글자 + 노랑 배경 바)
function Write-Step($msg)   { Write-Host ""; Write-Host " ==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)     { Write-Host "     [OK] $msg" -ForegroundColor Green }
function Write-Warn2($msg)  { Write-Host "     [!]  $msg" -ForegroundColor Yellow }
function Write-Err2($msg)   { Write-Host "     [X]  $msg" -ForegroundColor Red }
function Write-Info($msg)   { Write-Host "     $msg"       -ForegroundColor DarkGray }

# 사용자 조작이 필요한 순간을 눈에 확 띄게 (노란 배경 바)
function Write-Prompt($msg) {
    Write-Host ""
    Write-Host "  $msg  " -ForegroundColor Black -BackgroundColor Yellow
}

# 아무 키나 눌릴 때까지 대기 (콘솔 없이 실행되는 경우엔 Read-Host 로 대체)
function Wait-AnyKey($msg) {
    Write-Prompt $msg
    try {
        if (-not [System.Console]::IsInputRedirected) {
            [void]$Host.UI.RawUI.ReadKey('NoEcho,IncludeKeyDown'); return
        }
    } catch {}
    [void](Read-Host)
}

# 이 프로젝트가 Unity 에디터로 열려 있는지 확인 (프로세스 커맨드라인의 프로젝트 경로로 판별)
function Test-UnityRunning($ProjRoot) {
    $procs = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue
    if (-not $procs) { return 'none' }              # Unity 자체가 안 떠 있음
    $needle = ($ProjRoot -replace '\\','/').ToLower()
    foreach ($p in $procs) {
        if ($p.CommandLine) {
            $cl = ($p.CommandLine -replace '\\','/').ToLower()
            if ($cl.Contains($needle)) { return 'match' }   # 이 프로젝트로 열림
        }
    }
    return 'other'                                  # Unity 는 떠 있으나 이 프로젝트인지 불명
}

# 3.10+ Python 이 PATH 에 있으면 @{Exe;Ver} 반환, 없으면 $null
function Get-PythonOk {
    foreach ($exe in @('python','python3','py')) {
        $cmd = Get-Command $exe -ErrorAction SilentlyContinue
        if (-not $cmd) { continue }
        try {
            $ver = & $exe -c "import sys;print('%d.%d'%(sys.version_info[0],sys.version_info[1]))" 2>$null
        } catch { $ver = $null }
        if ($ver -match '^(\d+)\.(\d+)$') {
            $maj = [int]$Matches[1]; $min = [int]$Matches[2]
            if ($maj -gt 3 -or ($maj -eq 3 -and $min -ge 10)) {
                return @{ Exe = $cmd.Source; Ver = "$maj.$min" }
            }
        }
    }
    return $null
}

# ---------------------------------------------------------------------------
# 0) 경로 계산: 이 스크립트는 <ProjectRoot>\초기 세팅\ 안에 있습니다.
# ---------------------------------------------------------------------------
$ScriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = (Resolve-Path (Join-Path $ScriptDir '..')).Path

Write-Host "============================================================" -ForegroundColor White
Write-Host " MCP for Unity - Setup" -ForegroundColor White
Write-Host "============================================================" -ForegroundColor White
Write-Host " Project Root : $ProjectRoot"

if (-not (Test-Path (Join-Path $ProjectRoot 'Assets')) -or -not (Test-Path (Join-Path $ProjectRoot 'Packages'))) {
    Write-Err2 "Unity 프로젝트 루트를 찾지 못했습니다. (Assets / Packages 폴더 없음)"
    Write-Err2 "이 스크립트는 프로젝트 루트의 초기 세팅\ 폴더 안에서 실행되어야 합니다."
    exit 1
}

$UserLocalBin = Join-Path $env:USERPROFILE '.local\bin'

# ---------------------------------------------------------------------------
# 1) Unity 에디터 실행 확인
#    MCP 의 Server(Session Active) 는 Unity 에디터 안에서 도는 브리지라,
#    에디터가 켜져 있어야 실제로 동작한다. 안 켜져 있으면 안내 후 종료한다.
# ---------------------------------------------------------------------------
Write-Step "Unity 에디터 실행 확인"

$unityState = Test-UnityRunning $ProjectRoot
switch ($unityState) {
    'match' { Write-Ok "이 프로젝트가 Unity 에디터로 열려 있습니다." }
    'other' { Write-Warn2 "Unity 는 실행 중이나 이 프로젝트인지 확인하지 못했습니다. 이 프로젝트가 맞는지 확인하세요. (계속 진행)" }
    default {
        Write-Err2 "Unity 에디터가 실행되고 있지 않습니다."
        Write-Err2 "이 프로젝트를 Unity 로 먼저 연 뒤(우측 상단 MCP for Unity 창의 'Session Active' 확인)"
        Write-Err2 "이 스크립트를 다시 실행하세요."
        Wait-AnyKey "   Unity 를 켠 뒤 아무 키나 누르면 종료합니다. (그다음 이 스크립트를 재실행하세요)"
        exit 1
    }
}

# ---------------------------------------------------------------------------
# 2) MCP for Unity 요구사항: Python 3.10+ 확인/설치
#    (MCP for Unity Setup 창의 System Requirements: Python 3.10+, UV)
# ---------------------------------------------------------------------------
Write-Step "Python 3.10+ 확인 (MCP for Unity 요구사항)"

$py = Get-PythonOk
if ($py) {
    Write-Ok "Python $($py.Ver) 발견: $($py.Exe)"
} else {
    Write-Warn2 "Python 3.10+ 가 없습니다. winget 으로 설치를 시도합니다..."
    $winget = Get-Command winget -ErrorAction SilentlyContinue
    if ($winget) {
        try {
            & winget install -e --id Python.Python.3.12 --accept-source-agreements --accept-package-agreements
        } catch {
            Write-Err2 "winget 설치 실패: $($_.Exception.Message)"
        }
    } else {
        Write-Err2 "winget 을 찾지 못했습니다."
    }
    Write-Err2 "Python 설치를 마친 뒤(설치 시 'Add python.exe to PATH' 체크) 새 터미널에서 이 스크립트를 다시 실행하세요."
    Write-Err2 "수동 설치: https://www.python.org/downloads/"
    Wait-AnyKey "   확인했으면 아무 키나 누르면 종료합니다."
    exit 1
}

# ---------------------------------------------------------------------------
# 3) uv / uvx 확인 및 설치
# ---------------------------------------------------------------------------
Write-Step "uv / uvx 확인"

function Resolve-Uvx {
    $cmd = Get-Command uvx -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidate = Join-Path $UserLocalBin 'uvx.exe'
    if (Test-Path $candidate) { return $candidate }
    return $null
}

$Uvx = Resolve-Uvx
if ($Uvx) {
    Write-Ok "uvx 발견: $Uvx"
} else {
    Write-Warn2 "uvx 가 없습니다. Astral 공식 설치 스크립트로 uv 를 설치합니다..."
    try {
        # https://docs.astral.sh/uv/getting-started/installation/
        Invoke-RestMethod https://astral.sh/uv/install.ps1 | Invoke-Expression
    } catch {
        Write-Err2 "uv 자동 설치 실패: $($_.Exception.Message)"
        Write-Err2 "수동 설치: https://docs.astral.sh/uv/getting-started/installation/"
        exit 1
    }
    # 현재 세션 PATH 에 반영
    if (Test-Path $UserLocalBin) { $env:PATH = "$UserLocalBin;$env:PATH" }
    $Uvx = Resolve-Uvx
    if (-not $Uvx) {
        Write-Err2 "uv 설치는 진행됐지만 uvx 를 찾지 못했습니다. 새 터미널을 열고 다시 실행하세요."
        exit 1
    }
    Write-Ok "uv 설치 완료: $Uvx"
}

# ---------------------------------------------------------------------------
# 4) Claude Code CLI 확인
# ---------------------------------------------------------------------------
Write-Step "Claude Code CLI(claude) 확인"

function Resolve-Claude {
    $cmd = Get-Command claude -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($name in @('claude.exe','claude.cmd','claude')) {
        $candidate = Join-Path $UserLocalBin $name
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

$ClaudeDefault = Join-Path $UserLocalBin 'claude.exe'   # 공식 설치 시 기본 경로

$Claude = Resolve-Claude
if ($Claude) {
    Write-Ok "claude 발견: $Claude"
} else {
    Write-Warn2 "Claude Code CLI(claude) 를 PATH 에서 찾지 못했습니다."
    Write-Info "혹시 방금 설치했다면 기본 경로에 있을 수 있습니다 -> $ClaudeDefault"
    Write-Warn2 "공식 설치 스크립트로 자동 설치를 시도합니다..."
    try {
        # https://code.claude.com/docs/en/setup
        Invoke-RestMethod https://claude.ai/install.ps1 | Invoke-Expression
    } catch {
        Write-Err2 "Claude Code 자동 설치 실패: $($_.Exception.Message)"
        Write-Err2 "수동 설치: irm https://claude.ai/install.ps1 | iex   (또는 npm i -g @anthropic-ai/claude-code)"
        Write-Info "설치 후 기본 경로 확인: $ClaudeDefault"
        Write-Err2 "설치 후 새 터미널에서 이 스크립트를 다시 실행하면 자동으로 등록됩니다."
        exit 1
    }
    # 현재 세션 PATH 에 반영
    if (Test-Path $UserLocalBin) { $env:PATH = "$UserLocalBin;$env:PATH" }
    $Claude = Resolve-Claude
    if (-not $Claude) {
        Write-Err2 "Claude 설치는 진행됐지만 claude 를 찾지 못했습니다."
        Write-Info "기본 경로에 설치됐는지 확인하세요 -> $ClaudeDefault"
        Write-Err2 "새 터미널을 열고 이 스크립트를 다시 실행하세요. (새 창이면 PATH 가 갱신됩니다)"
        exit 1
    }
    Write-Ok "Claude Code 설치 완료: $Claude"
    Write-Warn2 "최초 1회 로그인이 필요합니다. 셋업 후 새 터미널에서 'claude' 실행 -> 로그인하세요."
}

# ---------------------------------------------------------------------------
#  필요한 구성요소 설치가 모두 끝났다. 등록(Client Configuration) 전에 대기.
#  Unity 가 MCP for Unity 패키지를 임포트할 시간을 준 뒤 진행하면 버전 감지가 정확해진다.
# ---------------------------------------------------------------------------
Wait-AnyKey "필요한 구성요소 확인 완료. Unity 에서 패키지 임포트가 끝났다면 아무 키나 누르세요. (등록을 진행합니다)"

# ---------------------------------------------------------------------------
# 5) 설치된 MCP for Unity 패키지 버전 감지 -> --from 서버 소스 결정
#    (Unity 의 Configure 버튼과 동일한 규칙)
# ---------------------------------------------------------------------------
Write-Step "MCP for Unity 서버 버전 감지"

$FromValue = 'mcpforunityserver'   # 버전을 못 찾을 때의 fallback (최신)
$version   = $null

$pkgDir = Get-ChildItem -Path (Join-Path $ProjectRoot 'Library\PackageCache') -Directory -Filter 'com.coplaydev.unity-mcp@*' -ErrorAction SilentlyContinue |
          Sort-Object LastWriteTime | Select-Object -Last 1
if ($pkgDir) {
    $pkgJson = Join-Path $pkgDir.FullName 'package.json'
    if (Test-Path $pkgJson) {
        try { $version = (Get-Content $pkgJson -Raw | ConvertFrom-Json).version } catch { $version = $null }
    }
}

if ($version) {
    if ($version -match '-') {
        # semver 프리릴리즈(예: 10.2.0-beta.1) 는 PEP440 핀으로 부적합 -> 프리릴리즈 range 사용
        $FromValue = 'mcpforunityserver>=0.0.0a0'
    } else {
        $FromValue = "mcpforunityserver==$version"
    }
    Write-Ok "패키지 버전: $version  ->  --from $FromValue"
} else {
    Write-Warn2 "패키지 버전을 감지하지 못했습니다. (아직 Unity 로 프로젝트를 연 적이 없을 수 있음)"
    Write-Warn2 "최신 버전($FromValue)으로 등록합니다. Unity 를 열면 정확한 버전으로 자동 보정됩니다."
}

# ---------------------------------------------------------------------------
# 6) 기존 등록 정리 후 재등록 (= Client Configuration "Configured")
# ---------------------------------------------------------------------------
Push-Location $ProjectRoot
try {
    Write-Step "기존 UnityMCP 등록 정리 (충돌 방지)"
    # 등록된 적 없으면 claude 가 stderr 로 "No MCP server named ..." 를 뱉고 non-zero 로 끝난다.
    # PS 5.1 은 네이티브 exe 의 stderr 를 NativeCommandError 로 감싸므로, EAP 를 낮추고
    # stderr 를 합쳐 버린 뒤 종료코드를 리셋해 조용히 무시한다. (지울 게 없는 건 정상 상황)
    $prevEAP = $ErrorActionPreference
    $ErrorActionPreference = 'SilentlyContinue'
    foreach ($scope in @('local','user','project')) {
        foreach ($name in @('UnityMCP','unityMCP')) {
            & $Claude mcp remove --scope $scope $name 2>&1 | Out-Null
        }
    }
    $global:LASTEXITCODE = 0
    $ErrorActionPreference = $prevEAP
    Write-Ok "정리 완료"

    Write-Step "UnityMCP 등록 (stdio transport)"
    $mcpArgs = @(
        'mcp','add','--scope','local','--transport','stdio','UnityMCP','--',
        $Uvx,'--from',$FromValue,'mcp-for-unity'
    )
    Write-Info ("실행: {0} {1}" -f (Split-Path $Claude -Leaf), ($mcpArgs -join ' '))

    & $Claude @mcpArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Err2 "등록 실패 (exit=$LASTEXITCODE). 위 출력을 확인하세요."
        exit 1
    }
    Write-Ok "UnityMCP 등록 완료"

    Write-Step "등록 확인 (claude mcp list)"
    & $Claude mcp list
}
finally {
    Pop-Location
}

Write-Host ""
Write-Host "  ============================================================  " -ForegroundColor Black -BackgroundColor Green
Write-Host "   [SUCCESS] MCP for Unity 셋업 완료!                          " -ForegroundColor Black -BackgroundColor Green
Write-Host "  ============================================================  " -ForegroundColor Black -BackgroundColor Green
Write-Host ""
Write-Host " 다음 확인:" -ForegroundColor Green
Write-Host "   - Unity 의 MCP for Unity 창 > Connect 탭에서 'Configured' (초록불)" -ForegroundColor Green
Write-Host "   - 프로젝트 루트에서 'claude' 실행 후 'claude mcp list' 에 UnityMCP 표시" -ForegroundColor Green
