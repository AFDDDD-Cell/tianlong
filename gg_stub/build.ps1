$ErrorActionPreference = 'Stop'
$bin = 'C:\Program Files (x86)\Embarcadero\Studio\23.0\bin'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root
try {
    & "$bin\bcc32c.exe" -c gg_stub.cpp
    if ($LASTEXITCODE -ne 0) { throw "bcc32c failed: $LASTEXITCODE" }
    $ilink = Join-Path $bin 'ilink32.exe'
    $cmd = '"' + $ilink + '" -Tpd c0d32.obj gg_stub.obj, gg.dll, , import32.lib cw32.lib, gg_stub.def'
    cmd /c $cmd
    if ($LASTEXITCODE -ne 0) { throw "ilink32 failed: $LASTEXITCODE" }
    Write-Host "built: $root\gg.dll"
} finally {
    Pop-Location
}
