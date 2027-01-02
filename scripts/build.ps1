param([switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
# The installer overwrites icon.ico in place; make the shell re-read icons so shortcuts do not keep the old picture.
$installerScript = Get-Content -Raw -LiteralPath (Join-Path $root 'installer\WindowResizer.iss') -Encoding UTF8
if ($installerScript -notmatch '(?m)^[ \t]*ChangesAssociations[ \t]*=[ \t]*yes[ \t]*(?:;.*)?\r?$') {
    throw 'installer\WindowResizer.iss must set ChangesAssociations=yes so Windows refreshes shortcut icons after an update.'
}
. (Join-Path $PSScriptRoot 'version.ps1')
$version = Get-ProjectVersion -Root $root
& (Join-Path $PSScriptRoot 'check-boundaries.ps1')
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = Join-Path $root 'dist'
$tests = Join-Path $dist 'tests'
$generated = Join-Path $root 'obj\generated'
$versionSource = Join-Path $generated 'VersionInfo.g.cs'
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' -File | Sort-Object FullName | ForEach-Object { $_.FullName })
$domainSourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Domain') -Filter '*.cs' -File | Sort-Object FullName | ForEach-Object { $_.FullName })
$applicationSourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Application') -Filter '*.cs' -File -Recurse | Sort-Object FullName | ForEach-Object { $_.FullName })
$testSource = Join-Path $root 'tests\GeometryTests.cs'
$domainTestSource = Join-Path $root 'tests\DomainRulesTests.cs'
$applicationTestSource = Join-Path $root 'tests\WindowApplicationTests.cs'
$updateTestSource = Join-Path $root 'tests\UpdateApplicationTests.cs'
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
    $domainTestExe = Join-Path $tests 'WindowResizer.DomainTests.exe'
    & $csc /nologo /target:exe /platform:x64 /define:TEST /reference:System.Drawing.dll /out:$domainTestExe $domainSourceFiles $domainTestSource
    if ($LASTEXITCODE -ne 0) { throw 'Domain test compilation failed.' }
    & $domainTestExe
    if ($LASTEXITCODE -ne 0) { throw 'Domain test failed.' }

    $applicationTestExe = Join-Path $tests 'WindowResizer.ApplicationTests.exe'
    & $csc /nologo /target:exe /platform:x64 /define:TEST /reference:System.Drawing.dll /out:$applicationTestExe $domainSourceFiles $applicationSourceFiles $applicationTestSource
    if ($LASTEXITCODE -ne 0) { throw 'Application test compilation failed.' }
    & $applicationTestExe
    if ($LASTEXITCODE -ne 0) { throw 'Application test failed.' }

    $updateTestExe = Join-Path $tests 'WindowResizer.UpdateApplicationTests.exe'
    & $csc /nologo /target:exe /platform:x64 /define:TEST /reference:System.Drawing.dll /out:$updateTestExe $domainSourceFiles $applicationSourceFiles $updateTestSource
    if ($LASTEXITCODE -ne 0) { throw 'Update application test compilation failed.' }
    & $updateTestExe
    if ($LASTEXITCODE -ne 0) { throw 'Update application test failed.' }

    $testExe = Join-Path $tests 'WindowResizer.Tests.exe'
    & $csc /nologo /target:exe /platform:x64 /define:TEST /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$testExe $sourceFiles $versionSource $testSource
    if ($LASTEXITCODE -ne 0) { throw '测试编译失败' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw '测试失败' }
}

$exe = Join-Path $dist 'WindowResizer.exe'
$icon = '/win32icon:' + (Join-Path $root 'assets\icon.ico')
$manifest = '/win32manifest:' + (Join-Path $root 'src\WindowResizer.manifest')
& $csc /nologo /target:winexe /platform:x64 /optimize+ /debug- $icon $manifest /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:$exe $sourceFiles $versionSource
if ($LASTEXITCODE -ne 0) { throw '程序编译失败' }
Get-Item -LiteralPath $exe | Select-Object FullName,Length,LastWriteTime | Format-List
