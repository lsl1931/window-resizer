param([switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'version.ps1')
$version = Get-ProjectVersion -Root $root
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = Join-Path $root 'dist'
$tests = Join-Path $dist 'tests'
$generated = Join-Path $root 'obj\generated'
$versionSource = Join-Path $generated 'VersionInfo.g.cs'
$source = Join-Path $root 'src\WindowResizer.cs'
$testSource = Join-Path $root 'tests\GeometryTests.cs'
New-Item -ItemType Directory -Path $dist,$tests,$generated -Force | Out-Null

$assemblyVersion = "$($version).0"
$versionSourceText = @"
using System.Reflection;

[assembly: AssemblyVersion("$assemblyVersion")]
[assembly: AssemblyFileVersion("$assemblyVersion")]

namespace WindowResizer
{
    internal static class BuildInfo
    {
        public const string CurrentVersion = "$version";
    }
}
"@
Set-Content -LiteralPath $versionSource -Value $versionSourceText -Encoding ASCII

if (-not $SkipTests) {
    $testExe = Join-Path $tests 'WindowResizer.Tests.exe'
    & $csc /nologo /target:exe /platform:x64 /define:TEST /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$testExe $source $versionSource $testSource
    if ($LASTEXITCODE -ne 0) { throw '测试编译失败' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw '测试失败' }
}

$exe = Join-Path $dist 'WindowResizer.exe'
$icon = '/win32icon:' + (Join-Path $root 'assets\icon.ico')
$manifest = '/win32manifest:' + (Join-Path $root 'src\WindowResizer.manifest')
& $csc /nologo /target:winexe /platform:x64 /optimize+ /debug- $icon $manifest /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$exe $source $versionSource
if ($LASTEXITCODE -ne 0) { throw '程序编译失败' }
Get-Item -LiteralPath $exe | Select-Object FullName,Length,LastWriteTime | Format-List
