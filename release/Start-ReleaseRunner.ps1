#Requires -Version 7.2
[CmdletBinding()]
param(
    [string] $Repo = 'hvtk-lab/game-bridge',
    [string] $RunnerDirectory,
    [string] $GameRoot = $env:HVTK_GAME_ROOT,
    [string] $Label = 'hvtk-workshop-release',
    [string] $Name = "hvtk-workshop-release-$(Get-Date -Format 'yyyyMMdd-HHmmss')",
    [switch] $DryRun
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

$scoopShims = Join-Path $env:USERPROFILE 'scoop\shims'
if ((Test-Path -LiteralPath $scoopShims) -and ($env:PATH -notlike "*$scoopShims*")) {
    $env:PATH = "$scoopShims;$env:PATH"
}

if ([string]::IsNullOrWhiteSpace($GameRoot)) {
    $GameRoot = 'C:\Program Files (x86)\Steam\steamapps\common\LegendOfHeros'
}

if ([string]::IsNullOrWhiteSpace($RunnerDirectory)) {
    $objDir = Join-Path $repoRoot 'obj'
    if (Test-Path -LiteralPath $objDir) {
        $candidate = Get-ChildItem -LiteralPath $objDir -Directory -Filter 'hvtk-*-runner*' -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTimeUtc -Descending |
            ForEach-Object { Join-Path $_.FullName 'runner' } |
            Where-Object { Test-Path -LiteralPath $_ } |
            Select-Object -First 1
        if ($candidate) { $RunnerDirectory = $candidate }
    }
}

if ([string]::IsNullOrWhiteSpace($RunnerDirectory) -or -not (Test-Path -LiteralPath $RunnerDirectory)) {
    throw "Runner directory not found. Pass -RunnerDirectory or place actions-runner under obj/hvtk-*-runner*/runner."
}

$resolvedRunnerDir = (Resolve-Path -LiteralPath $RunnerDirectory).Path
$configCmd = Join-Path $resolvedRunnerDir 'config.cmd'
$runCmd = Join-Path $resolvedRunnerDir 'run.cmd'

foreach ($requiredPath in @($GameRoot, $configCmd, $runCmd)) {
    if (-not (Test-Path -LiteralPath $requiredPath)) {
        throw "Required path not found: $requiredPath"
    }
}

foreach ($tool in @('gh', 'dotnet')) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "Required tool '$tool' was not found on PATH."
    }
}

if ($DryRun) {
    Write-Host "Repo:            $Repo"
    Write-Host "RunnerDirectory: $resolvedRunnerDir"
    Write-Host "GameRoot:        $GameRoot"
    Write-Host "Label:           $Label"
    Write-Host "Name:            $Name"
    exit 0
}

$token = $null
try {
    $token = (gh api -X POST "repos/$Repo/actions/runners/registration-token" --jq .token).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($token)) {
        throw "Failed to fetch runner registration token for $Repo."
    }

    Push-Location $resolvedRunnerDir
    try {
        & $configCmd --url "https://github.com/$Repo" --token $token --labels $Label --name $Name --work _work --ephemeral --unattended --replace
        $cfgExit = $LASTEXITCODE
        $token = $null
        if ($cfgExit -ne 0) {
            throw "Runner registration failed with exit code $cfgExit."
        }

        $env:HVTK_GAME_ROOT = $GameRoot
        & $runCmd
        if ($LASTEXITCODE -ne 0) {
            throw "Runner exited with code $LASTEXITCODE."
        }
    }
    finally {
        Pop-Location
    }
}
finally {
    $token = $null
}
