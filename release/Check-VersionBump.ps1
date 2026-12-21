<#
.SYNOPSIS
  Fails when a PR changes the release lock (release/inputs.json,
  server/contract pins) without bumping the BepInEx plugin version
  (VersionPrefix in src/Hvtk.Social.UI/Hvtk.Social.UI.csproj).
  Changes under src/** alone do not require a bump: the Workshop tag
  drives the shipped version at publish time.

.DESCRIPTION
  The Workshop release derives the plugin display version from the git tag
  (Build-Workshop.ps1 passes -p:VersionPrefix=<tag>), but the in-repo default
  is what local builds show and what reviewers see in a PR. This guard makes
  the bump explicit in the same PR that changes shipped behavior or pins:

    - patch bump for release-pin updates (e.g. 1.2.1 -> 1.2.2)
    - minor bump when stacked bridge changes are substantial (e.g. 1.2.1 -> 1.3.0)

  Src-only, docs-only, test-only, and CI-only changes do not require a bump.

.EXAMPLE
  ./release/Check-VersionBump.ps1 -BaseRef origin/main
#>
[CmdletBinding()]
param(
    [string] $BaseRef = 'origin/main'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$projectPath = 'src/Hvtk.Social.UI/Hvtk.Social.UI.csproj'

function Get-VersionPrefix([string] $Text) {
    if ($Text -match '<VersionPrefix[^>]*>([^<]+)</VersionPrefix>') {
        return $Matches[1].Trim()
    }
    throw "VersionPrefix not found."
}

function ConvertTo-VersionParts([string] $Version) {
    if ($Version -notmatch '^(\d+)\.(\d+)\.(\d+)$') {
        throw "Version '$Version' is not a numeric x.y.z version."
    }
    return ,@([int] $Matches[1], [int] $Matches[2], [int] $Matches[3])
}

function Compare-Version([string] $Left, [string] $Right) {
    $a = ConvertTo-VersionParts $Left
    $b = ConvertTo-VersionParts $Right
    for ($i = 0; $i -lt 3; $i++) {
        if ($a[$i] -ne $b[$i]) { return $a[$i].CompareTo($b[$i]) }
    }
    return 0
}

$headVersion = Get-VersionPrefix (Get-Content -LiteralPath (Join-Path $root $projectPath) -Raw)
$baseText = & git -C $root show "${BaseRef}:$projectPath" 2>$null
if ($LASTEXITCODE -ne 0) { throw "Cannot read $projectPath at $BaseRef." }
$baseVersion = Get-VersionPrefix ($baseText -join "`n")

$changed = & git -C $root diff --name-only "$BaseRef...HEAD"
if ($LASTEXITCODE -ne 0) { throw "Cannot diff $BaseRef...HEAD (full history required)." }
$shipped = @($changed | Where-Object { $_ -eq 'release/inputs.json' })

if ($shipped.Count -eq 0) {
    Write-Host "No release-pin changes since $BaseRef; no plugin version bump required."
    return
}

if ((Compare-Version $headVersion $baseVersion) -le 0) {
    throw ("Release pins changed but plugin version was not bumped " +
        "($baseVersion -> $headVersion). Bump VersionPrefix in $projectPath " +
        "(patch for pin updates, minor for substantial stacked changes). Changed: " +
        ($shipped -join ', '))
}

Write-Host "Plugin version bumped $baseVersion -> $headVersion alongside shipped changes."
