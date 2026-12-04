$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot 'gg.dll'
$dstDir = 'C:\Users\Administrator\Desktop\tl\mud2.0\GateServer\GameGate'
$dst = Join-Path $dstDir 'gg.dll'
$bakDir = Join-Path $PSScriptRoot 'backup'
$bak = Join-Path $bakDir 'gg.dll.orig'

if (-not (Test-Path $src)) { throw "missing $src, run build.ps1 first" }
New-Item -ItemType Directory -Force -Path $bakDir | Out-Null
if (-not (Test-Path $bak)) {
    Copy-Item -LiteralPath $dst -Destination $bak -Force
    Write-Host "backup -> $bak"
}
Copy-Item -LiteralPath $src -Destination $dst -Force
Write-Host "installed -> $dst"
