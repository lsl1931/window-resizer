param([switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'version.ps1')
$version = Get-ProjectVersion -Root $root
$buildScript = Join-Path $PSScriptRoot 'build.ps1'
$buildArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $buildScript)
if ($SkipTests) { $buildArgs += '-SkipTests' }
& powershell $buildArgs
if ($LASTEXITCODE -ne 0) { throw 'Program build failed' }
$candidates = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
)
$iscc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'ISCC.exe not found' }
& $iscc "--define=AppVersion=$version" (Join-Path $root 'installer\WindowResizer.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }
$setup = Join-Path $root "dist\installer\WindowResizer-Setup-$version.exe"
if (-not (Test-Path -LiteralPath $setup)) { throw 'Installer output missing' }
Get-Item -LiteralPath $setup | Select-Object FullName,Length,LastWriteTime | Format-List
