$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /platform:x86 `
    /out:"$here\harness.exe" "$here\harness.cs"
if ($LASTEXITCODE -ne 0) { throw "csc failed: $LASTEXITCODE" }
Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $here) 'gg.dll') `
          -Destination (Join-Path $here 'gg.dll') -Force
& "$here\harness.exe"
if ($LASTEXITCODE -ne 0) { throw "harness failed: $LASTEXITCODE" }
