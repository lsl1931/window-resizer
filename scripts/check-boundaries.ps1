$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

function Read-Code([string]$Path) {
    return [System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8)
}

function Check-Forbidden {
    param(
        [string[]]$Files,
        [string]$Module,
        [string[]]$Patterns
    )

    if (-not $Files -or $Files.Count -eq 0) {
        throw "Boundary check could not find files for $Module."
    }

    $violations = New-Object System.Collections.Generic.List[string]
    foreach ($file in $Files) {
        $code = Read-Code $file
        foreach ($pattern in $Patterns) {
            if ([regex]::IsMatch($code, $pattern)) {
                $relative = $file.Substring($root.Length).TrimStart('\', '/')
                $violations.Add("$relative : $Module must not match /$pattern/")
            }
        }
    }
    return $violations
}

$allViolations = @()
$domainFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Domain') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$applicationFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Application') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$platformUpdateFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Platform\Updates') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$platformSettingsFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Platform\Settings') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$platformWindowsFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Platform\Windows') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$hostFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Host') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })
$presentationFiles = @((Join-Path $root 'src\WindowResizer.cs'))
$presentationFiles += @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Presentation') -Recurse -Filter '*.cs' -File | ForEach-Object { $_.FullName })

$infrastructureForbidden = @(
    '\bSystem\.Windows\.Forms\b',
    '\bSystem\.Net\b',
    '\bSystem\.IO\b',
    '\bSystem\.Diagnostics\b',
    '\bSystem\.Runtime\.InteropServices\b',
    '\bDllImport\b'
)

$allViolations += @(Check-Forbidden -Files $domainFiles -Module 'Domain' -Patterns (
    $infrastructureForbidden + @(
        '\bWindowResizer\.(Application|Platform|Host)\b',
        '\b(MainForm|Palette|UiSnapshot|UiStateLogic|WindowItem)\b'
    )))

$allViolations += @(Check-Forbidden -Files $applicationFiles -Module 'Application' -Patterns (
    $infrastructureForbidden + @(
        '\bWindowResizer\.(Platform|Host)\b',
        '\b(MainForm|Palette|UiSnapshot|UiStateLogic|WindowItem|Win32WindowSystem|ShellIconCache)\b'
    )))

$uiTypeRule = '\b(MainForm|Palette|UiSnapshot|UiStateLogic|WindowItem|ActionButton|SwitchCheck|BufferedListView)\b'
$allViolations += @(Check-Forbidden -Files $platformUpdateFiles -Module 'Platform.Updates' -Patterns @(
    '\bSystem\.Windows\.Forms\b',
    '\bWindowResizer\.Host\b',
    '\busing\s+WindowResizer\s*;',
    $uiTypeRule
))

$allViolations += @(Check-Forbidden -Files $platformSettingsFiles -Module 'Platform.Settings' -Patterns @(
    '\bSystem\.Windows\.Forms\b',
    '\bWindowResizer\.Host\b',
    '\busing\s+WindowResizer\s*;',
    $uiTypeRule
))

$allViolations += @(Check-Forbidden -Files $platformWindowsFiles -Module 'Platform.Windows' -Patterns @(
    '\bWindowResizer\.Host\b',
    '\busing\s+WindowResizer\s*;',
    $uiTypeRule
))

$allViolations += @(Check-Forbidden -Files $presentationFiles -Module 'Presentation' -Patterns @(
    '\bSystem\.Net\b',
    '\bSystem\.IO\b',
    '\bSystem\.Diagnostics\b',
    '\bSystem\.Runtime\.InteropServices\b',
    '\bDllImport\b',
    '\bWindowResizer\.(Platform|Host)\b'
))

if ($allViolations.Count -gt 0) {
    $allViolations | ForEach-Object { Write-Error $_ -ErrorAction Continue }
    throw "Dependency boundary check failed with $($allViolations.Count) violation(s)."
}

if ($hostFiles.Count -eq 0) {
    throw "Boundary check could not find files for Host."
}

Write-Output "Dependency boundaries OK."
