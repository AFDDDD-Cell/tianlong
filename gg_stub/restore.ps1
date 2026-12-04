$ErrorActionPreference = 'Stop'
$dstDir = 'C:\Users\Administrator\Desktop\tl\mud2.0\GateServer\GameGate'
$dst = Join-Path $dstDir 'gg.dll'
$bak = Join-Path $PSScriptRoot 'backup\gg.dll.orig'
if (-not (Test-Path $bak)) { throw "no backup at $bak" }
Copy-Item -LiteralPath $bak -Destination $dst -Force
Write-Host "restored -> $dst"
