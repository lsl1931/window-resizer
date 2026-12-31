function Get-ProjectVersion {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Root
    )

    $path = Join-Path $Root 'version.txt'
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "version.txt was not found at the repository root."
    }

    $lines = @(Get-Content -LiteralPath $path | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
    if ($lines.Count -ne 1) {
        throw "version.txt must contain exactly one non-empty version line."
    }

    $version = $lines[0]
    if ($version -notmatch '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$') {
        throw "Invalid version '$version' in version.txt. Use a numeric X.Y.Z version."
    }
    return $version
}
