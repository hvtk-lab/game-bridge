#Requires -Version 7.2
param([Parameter(Mandatory)] [string] $InputDirectory)

$ErrorActionPreference = 'Stop'
$locked = Get-Content "$PSScriptRoot/inputs.json" -Raw | ConvertFrom-Json
$root = (Resolve-Path -LiteralPath $InputDirectory).Path
$server = "hero-ai-server-$($locked.server.version)"
$fixtures = Join-Path $root "fixtures-$($locked.contract.version).zip"
$distribution = Join-Path $root "$server.zip"
if ((Get-FileHash $fixtures).Hash -ne $locked.contract.sha256 -or
    (Get-FileHash $distribution).Hash -ne $locked.server.sha256) {
    throw 'Release ZIP checksum mismatch.'
}
Expand-Archive -LiteralPath $fixtures -DestinationPath "$root/contract"
Expand-Archive -LiteralPath $distribution -DestinationPath "$root/server"
if (!(Test-Path "$root/contract/fixtures/v1/*.json")) { throw 'Missing v1 fixtures.' }
[pscustomobject]@{
    Fixtures = "$root/contract/fixtures/v1"
    Sidecar = "$root/server/$server"
}
