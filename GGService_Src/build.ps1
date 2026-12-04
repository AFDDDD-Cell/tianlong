<#
.SYNOPSIS
    编译 GGService（天龙网关 / GameGate）源码工程。

.DESCRIPTION
    两种产物：

      普通版（默认）  与原始 GGService.exe 行为一致，运行要 gg.dll + 授权
      解锁版 -Unlocked 不需要 gg.dll、不需要授权，管理逻辑自己算（见 UnlockMath.cs）

    编译器按优先级自动选择，输出到 bin\<Configuration>\net40[-unlocked]\：

      1) .NET SDK 8+      -> dotnet build     （NuGet 自动还原 net40 引用程序集）
      2) Visual Studio    -> MSBuild.exe      （VS 2019/2022 自带）
      3) 内置 Roslyn csc  -> 直接调编译器      （.tools\roslyn 里已随工程附带，离线可用）

.PARAMETER Configuration
    Debug 或 Release，默认 Release。

.PARAMETER Unlocked
    编译解锁版（不依赖 gg.dll、不校验授权）。

.PARAMETER RoslynCsc
    指定 Roslyn csc.exe 的完整路径。

.PARAMETER NoDownload
    禁止联网下载 Roslyn 编译器包（工程已内置，一般不需要）。

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File build.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File build.ps1 -Unlocked

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File build.ps1 -Configuration Debug -NoDownload
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$Unlocked,
    [string]$RoslynCsc,
    [switch]$NoDownload
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root 'GGService.csproj'
$sln = Join-Path $root 'GGService.sln'

$tfmDir = if ($Unlocked) { 'net40-unlocked' } else { 'net40' }
$outDir = Join-Path $root (Join-Path 'bin' (Join-Path $Configuration $tfmDir))
$outExe = Join-Path $outDir 'GGService.exe'

if (-not (Test-Path $proj)) { throw "找不到工程文件: $proj" }

Write-Host "== GGService 编译 ==" -ForegroundColor Cyan
Write-Host "工程: $proj"
Write-Host "配置: $Configuration"
Write-Host "模式: $(if ($Unlocked) { '解锁版（不依赖 gg.dll）' } else { '普通版（需要 gg.dll 授权）' })"
Write-Host ""

function Find-DotNetSdk {
    $dn = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dn) { return $null }
    try {
        $sdks = & $dn.Source --list-sdks 2>$null
        if ($LASTEXITCODE -eq 0 -and $sdks) { return $dn.Source }
    } catch { }
    return $null
}

function Find-VsMsBuild {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $p = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' 2>$null |
             Select-Object -First 1
        if ($p -and (Test-Path $p)) { return $p }
    }
    foreach ($guess in @(
        'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe',
        'C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe',
        'C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe',
        'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
    )) {
        if (Test-Path $guess) { return $guess }
    }
    return $null
}

# ---------------------------------------------------------------- 方式 1 / 2
$dotnet = Find-DotNetSdk
if ($dotnet) {
    Write-Host "[1/3] 使用 dotnet SDK 编译 ..." -ForegroundColor Green
    $unlockArg = '-p:Unlocked=' + $(if ($Unlocked) { 'true' } else { 'false' })
    & $dotnet build $sln -c $Configuration -v minimal $unlockArg
    if ($LASTEXITCODE -ne 0) { throw "dotnet build 失败 (exit $LASTEXITCODE)" }
    Write-Host ""
    Write-Host "输出: $outExe" -ForegroundColor Green
    return
}

$msbuild = Find-VsMsBuild
if ($msbuild) {
    Write-Host "[2/3] 使用 Visual Studio MSBuild 编译 ..." -ForegroundColor Green
    Write-Host "      $msbuild"
    $unlockArg = '/p:Unlocked=' + $(if ($Unlocked) { 'true' } else { 'false' })
    & $msbuild $sln /p:Configuration=$Configuration /p:Platform="Any CPU" $unlockArg /v:minimal /nologo
    if ($LASTEXITCODE -ne 0) { throw "MSBuild 失败 (exit $LASTEXITCODE)" }
    Write-Host ""
    Write-Host "输出: $outExe" -ForegroundColor Green
    return
}

# ------------------------------------------------------------------ 方式 3
Write-Host "[3/3] 未发现 dotnet SDK / Visual Studio，改用 Roslyn csc 直接编译 ..." -ForegroundColor Yellow

$toolsDir = Join-Path $root '.tools'
New-Item -ItemType Directory -Force -Path $toolsDir | Out-Null
$roslynRoot = Join-Path $toolsDir 'roslyn'

$csc = $null
if ($RoslynCsc -and (Test-Path $RoslynCsc)) { $csc = $RoslynCsc }
if (-not $csc) {
    $local = Join-Path $roslynRoot 'tasks\net472\csc.exe'
    if (Test-Path $local) { $csc = $local }
}
if (-not $csc) {
    $vsRoslyn = Get-ChildItem 'C:\Program Files\Microsoft Visual Studio' -Recurse -Filter 'csc.exe' -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -like '*Roslyn*' } | Select-Object -First 1
    if ($vsRoslyn) { $csc = $vsRoslyn.FullName }
}
if (-not $csc) {
    if ($NoDownload) { throw "找不到 Roslyn csc.exe，且指定了 -NoDownload。请用 -RoslynCsc 指定路径。" }
    Write-Host "      下载 Roslyn 编译器包 (Microsoft.Net.Compilers.Toolset 4.11.0) ..."
    $ProgressPreference = 'SilentlyContinue'
    $nupkg = Join-Path $toolsDir 'roslyn.nupkg'
    $zip = Join-Path $toolsDir 'roslyn.zip'
    $url = 'https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers.toolset/4.11.0/microsoft.net.compilers.toolset.4.11.0.nupkg'
    $ok = $false
    for ($i = 1; $i -le 3 -and -not $ok; $i++) {
        Remove-Item $nupkg -Force -ErrorAction SilentlyContinue
        try { Invoke-WebRequest -Uri $url -OutFile $nupkg -UseBasicParsing -TimeoutSec 300 } catch { }
        if (-not (Test-Path $nupkg) -or (Get-Item $nupkg).Length -lt 100000) {
            & curl.exe -sSL --max-time 300 -o $nupkg $url 2>$null
        }
        if ((Test-Path $nupkg) -and (Get-Item $nupkg).Length -gt 100000) { $ok = $true }
        else { Write-Host "      第 $i 次下载失败，重试 ..." -ForegroundColor Yellow }
    }
    if (-not $ok) { throw "下载 Roslyn 编译器包失败。可手动放好 .tools\roslyn 后用 -NoDownload。" }
    Copy-Item $nupkg $zip -Force
    if (Test-Path $roslynRoot) { Remove-Item $roslynRoot -Recurse -Force }
    Expand-Archive -Path $zip -DestinationPath $roslynRoot -Force
    $csc = Join-Path $roslynRoot 'tasks\net472\csc.exe'
}
if (-not $csc -or -not (Test-Path $csc)) { throw "找不到可用的 csc.exe。" }
Write-Host "      csc: $csc"

# net40 引用程序集：优先官方 targeting pack，没有就退回 4.x 运行时程序集
$refDir = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.0'
if (-not (Test-Path (Join-Path $refDir 'mscorlib.dll'))) {
    $refDir = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319'
    Write-Host "      注意: 未安装 .NET Framework 4.0 targeting pack，改用 4.x 运行时程序集。" -ForegroundColor Yellow
}
Write-Host "      ref: $refDir"

New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$rsp = Join-Path $toolsDir 'csc.rsp'

$opts = @(
    '/nostdlib+'
    '/target:winexe'
    '/platform:x86'
    '/langversion:latest'
    '/unsafe+'
    '/optimize+'
    '/nowarn:0168,0219,0414,0649,0162'
    ('/out:"' + $outExe + '"')
    ('/lib:"' + $refDir + '"')
)
if ($Unlocked) { $opts += '/define:UNLOCKED' }

$sb = New-Object System.Text.StringBuilder
foreach ($o in $opts) { [void]$sb.AppendLine($o) }
foreach ($r in @('mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll')) {
    [void]$sb.AppendLine('/r:' + $r)
}
foreach ($res in @('bg.png', 'icon.png', 'logo.png')) {
    [void]$sb.AppendLine('/resource:"' + (Join-Path $root $res) + '",' + $res)
}
Get-ChildItem $root -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notlike '*\obj\*' -and $_.FullName -notlike '*\bin\*' -and $_.FullName -notlike '*\dist\*' -and $_.FullName -notlike '*\.tools\*' } |
    ForEach-Object { [void]$sb.AppendLine('"' + $_.FullName + '"') }
[System.IO.File]::WriteAllText($rsp, $sb.ToString(), (New-Object System.Text.UTF8Encoding($true)))

& $csc "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "csc 编译失败 (exit $LASTEXITCODE)" }

Write-Host ""
Write-Host "输出: $outExe" -ForegroundColor Green
if (-not $Unlocked) {
    Write-Host ""
    Write-Host "提示: 普通版运行需要 gg.dll + MirGate.ini + 有效授权。" -ForegroundColor Cyan
    Write-Host "      没有授权的话用 -Unlocked 编解锁版，不需要 gg.dll。" -ForegroundColor Cyan
}
