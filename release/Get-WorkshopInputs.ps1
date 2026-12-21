#Requires -Version 7.2
param([Parameter(Mandatory)] [string] $Destination)

$ErrorActionPreference = 'Stop'
$locked = Get-Content "$PSScriptRoot/inputs.json" -Raw | ConvertFrom-Json
New-Item -ItemType Directory -Path $Destination | Out-Null

function Get-VerifiedRelease($Repo, $Asset, $Pin) {
    if ($Pin.version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(alpha|beta|rc)(0[1-9]|[1-9][0-9]))?$' -or $Pin.commit -cnotmatch '^[0-9a-f]{40}$') {
        throw "Invalid release pin for $Repo"
    }
    $tag = "v$($Pin.version)"
    $zip = Join-Path $Destination $Asset
    gh release download $tag --repo $Repo --pattern $Asset --dir $Destination
    if ($LASTEXITCODE) { throw "Download failed for $Repo $tag" }
    gh attestation verify $zip --repo $Repo --signer-workflow "$Repo/.github/workflows/publish.yml" `
        --source-ref "refs/tags/$tag" --source-digest $Pin.commit
    if ($LASTEXITCODE) { throw "Invalid provenance for $Repo $tag" }
    Write-Host "Verified $Repo $tag at $($Pin.commit)"
}

Get-VerifiedRelease 'hvtk-lab/hero-ai-contract' "fixtures-$($locked.contract.version).zip" $locked.contract
Get-VerifiedRelease 'hvtk-lab/hero-ai-server' "hero-ai-server-$($locked.server.version).zip" $locked.server
