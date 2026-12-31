param(
    [Parameter(Mandatory = $true)]
    [string]$Tag
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'version.ps1')
$version = Get-ProjectVersion -Root $root
$expected = 'v' + $version

if ($Tag -cne $expected) {
    throw "Release tag '$Tag' does not match version.txt '$version'. Expected '$expected'."
}

Write-Output "Release tag $Tag matches version.txt ($version)."
