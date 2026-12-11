#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $GameRoot,
    [Parameter(Mandatory)] [string] $SourceRef,
    [Parameter(Mandatory)] [string] $Package,
    [switch] $Offline
)

$ErrorActionPreference = 'Stop'
$bridge = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $bridge
$server = Join-Path $workspace 'hero-ai-server'
$contract = Join-Path $workspace 'hero-ai-contract'
$inputs = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'inputs.json') -Raw | ConvertFrom-Json -AsHashtable
$packagePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Package)

function Invoke-Native([string] $Command, [string[]] $Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE" }
}

function Get-Commit([string] $Path) {
    (Invoke-Native git @('-C', $Path, 'rev-parse', 'HEAD')).Trim()
}

$bridgeCommit = Get-Commit $bridge
if ((Get-Commit $server) -ne $inputs.serverCommit -or (Get-Commit $contract) -ne $inputs.contractCommit) {
    throw 'Server and contract checkouts must match release/inputs.json.'
}
foreach ($entry in $inputs.gameInputSha256.GetEnumerator()) {
    $file = Join-Path $GameRoot $entry.Key
    if ((Get-FileHash -LiteralPath $file).Hash -ne $entry.Value) {
        throw "Game input hash mismatch: $($entry.Key)"
    }
}
if ((Invoke-Native dotnet @('--version')).Trim() -ne $inputs.dotnetSdk) {
    throw "Expected .NET SDK $($inputs.dotnetSdk)."
}
if (!$env:JAVA_HOME) { throw 'Set JAVA_HOME to the locked Temurin JDK.' }
$javaRelease = Get-Content -LiteralPath (Join-Path $env:JAVA_HOME 'release') -Raw | ConvertFrom-StringData
if ($javaRelease.IMPLEMENTOR_VERSION.Trim('"') -ne "Temurin-$($inputs.javaVersion)") {
    throw "Expected Temurin $($inputs.javaVersion)."
}

$uiProject = Join-Path $bridge 'src/Hvtk.Social.UI/Hvtk.Social.UI.csproj'
Invoke-Native dotnet @('test', (Join-Path $bridge 'tests/Hvtk.Bridge.Tests'), '-c', 'Release')
Invoke-Native dotnet @('build', $uiProject, '-c', 'Release', '-p:ContinuousIntegrationBuild=true', "-p:GameRoot=$GameRoot")
Push-Location $server
try {
    $gradleArgs = @('--no-daemon', '--no-build-cache', 'clean', 'test', 'installDist')
    if ($Offline) { $gradleArgs += '--offline' }
    Invoke-Native '.\gradlew.bat' $gradleArgs
}
finally { Pop-Location }

$files = [ordered]@{}
$uiOutput = Join-Path (Split-Path -Parent $uiProject) 'bin/Release/net6.0'
foreach ($name in @('Hvtk.Bridge.Core.dll', 'Hvtk.Bridge.Plugin.dll', 'Hvtk.Social.UI.dll')) {
    $files["BepInEx/plugins/$name"] = Join-Path $uiOutput $name
}
$sidecar = Join-Path $server 'build/install/hero-ai-server'
$files['sidecar/bin/hero-ai-server.bat'] = Join-Path $sidecar 'bin/hero-ai-server.bat'
$libraries = Get-ChildItem -LiteralPath (Join-Path $sidecar 'lib') -File -Filter '*.jar' | Sort-Object Name
if (!$libraries) { throw 'The sidecar did not produce a JAR distribution.' }
foreach ($jar in $libraries) { $files["sidecar/lib/$($jar.Name)"] = $jar.FullName }
foreach ($repo in @('game-bridge', 'hero-ai-server', 'hero-ai-contract')) {
    $files["licenses/$repo.txt"] = Join-Path $workspace "$repo/LICENSE"
}
$files['README.txt'] = Join-Path $PSScriptRoot 'Install.txt'

$manifest = [ordered]@{
    sourceRef = $SourceRef
    bridgeCommit = $bridgeCommit
    inputs = $inputs
    files = [ordered]@{}
}
foreach ($entry in $files.GetEnumerator()) {
    $manifest.files[$entry.Key] = (Get-FileHash -LiteralPath $entry.Value).Hash.ToLowerInvariant()
}
[void] [IO.Directory]::CreateDirectory((Split-Path -Parent $packagePath))
$archive = [IO.Compression.ZipFile]::Open($packagePath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $files.GetEnumerator()) {
        [void] [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.Value, $entry.Key)
    }
    $writer = [IO.StreamWriter]::new($archive.CreateEntry('release.json').Open())
    try { $writer.Write(($manifest | ConvertTo-Json -Depth 8)) }
    finally { $writer.Dispose() }
}
finally { $archive.Dispose() }
Write-Output "Built $packagePath"
