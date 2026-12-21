#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $GameRoot,
    [Parameter(Mandatory)] [string] $SourceRef,
    [Parameter(Mandatory)] [string] $Package,
    [Parameter(Mandatory)] [string] $InputDirectory
)

$ErrorActionPreference = 'Stop'
$bridge = Split-Path -Parent $PSScriptRoot
$inputs = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'inputs.json') -Raw | ConvertFrom-Json -AsHashtable
$packagePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Package)

function Invoke-Native([string] $Command, [string[]] $Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE" }
}

function Get-Commit([string] $Path) {
    (Invoke-Native git @('-C', $Path, 'rev-parse', 'HEAD')).Trim()
}

if ($SourceRef -cnotmatch '^refs/tags/v([0-9]+[.][0-9]+[.][0-9]+)(?:-(?:alpha|beta|rc)[0-9]{2})?$') {
    throw "Invalid Workshop tag: $SourceRef"
}
# TKManager displays only the numeric Bridge version. release.json retains the full tag.
$bridgeVersion = $Matches[1]
$bridgeCommit = Get-Commit $bridge
$verified = & "$PSScriptRoot/Expand-WorkshopInputs.ps1" -InputDirectory $InputDirectory
$sidecar = $verified.Sidecar
foreach ($entry in $inputs.gameInputSha256.GetEnumerator()) {
    $file = Join-Path $GameRoot $entry.Key
    if ((Get-FileHash -LiteralPath $file).Hash -ne $entry.Value) {
        throw "Game input hash mismatch: $($entry.Key)"
    }
}
$installedSdk = (Invoke-Native dotnet @('--version')).Trim()
$expectedSdk = [Version] $inputs.dotnetSdk
$actualSdk = $null
try { $actualSdk = [Version] ($installedSdk -replace '-.*$', '') } catch { }
if ($null -eq $actualSdk -or $actualSdk.Major -ne $expectedSdk.Major -or $actualSdk.Minor -ne $expectedSdk.Minor -or $actualSdk.Build -lt $expectedSdk.Build) {
    throw "Expected .NET SDK $($inputs.dotnetSdk) or a later $($expectedSdk.Major).$($expectedSdk.Minor).x servicing release, got $installedSdk."
}
$uiProject = Join-Path $bridge 'src/Hvtk.Social.UI/Hvtk.Social.UI.csproj'
$hostProject = Join-Path $bridge 'src/Hvtk.Sidecar.Host/Hvtk.Sidecar.Host.csproj'
Invoke-Native dotnet @('test', (Join-Path $bridge 'tests/Hvtk.Bridge.Tests'), "-p:ContractFixtures=$($verified.Fixtures)", '-c', 'Release')
Invoke-Native dotnet @('build', $uiProject, '-c', 'Release', '-p:ContinuousIntegrationBuild=true', "-p:VersionPrefix=$bridgeVersion", "-p:GameRoot=$GameRoot")
Invoke-Native dotnet @('build', $hostProject, '-c', 'Release', '-p:ContinuousIntegrationBuild=true', "-p:VersionPrefix=$bridgeVersion", "-p:GameRoot=$GameRoot")
$files = [ordered]@{}
$uiOutput = Join-Path (Split-Path -Parent $uiProject) 'bin/Release/net6.0'
$hostOutput = Join-Path (Split-Path -Parent $hostProject) 'bin/Release/net6.0'
foreach ($name in @('Hvtk.Bridge.Core.dll', 'Hvtk.Bridge.Plugin.dll', 'Hvtk.Social.UI.dll')) {
    $files["Plugins/$name"] = Join-Path $uiOutput $name
}
$files['Plugins/Hvtk.Sidecar.Host.dll'] = Join-Path $hostOutput 'Hvtk.Sidecar.Host.dll'
# Inspect the attribute BepInEx reads without loading the game's plugin assemblies.
Add-Type -Path (Join-Path $GameRoot 'BepInEx/core/Mono.Cecil.dll')
$ui = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($files['Plugins/Hvtk.Social.UI.dll'])
try {
    $plugin = $ui.MainModule.GetType('Hvtk.Social.UI.Plugin')
    $metadata = @($plugin.CustomAttributes | Where-Object { $_.AttributeType.FullName -eq 'BepInEx.BepInPlugin' })
    if ($metadata.Count -ne 1 -or $metadata[0].ConstructorArguments[2].Value -cne $bridgeVersion) {
        throw "Expected BepInEx plugin version $bridgeVersion."
    }
}
finally { $ui.Dispose() }
$files['ModInfo.json'] = Join-Path $PSScriptRoot 'ModInfo.json'
if ($SourceRef -cmatch '-beta[0-9]{2}$') {
    $modInfo = Get-Content -LiteralPath $files['ModInfo.json'] -Raw | ConvertFrom-Json -NoEnumerate
    $modInfo[0].name += ' [Beta]'
    $files['ModInfo.json'] = Join-Path $InputDirectory 'ModInfo.beta.json'
    ConvertTo-Json -InputObject $modInfo -Depth 8 | Set-Content -LiteralPath $files['ModInfo.json'] -Encoding utf8NoBOM
}
$files['tkplugin.json'] = Join-Path $PSScriptRoot 'tkplugin.json'
$files['sidecar/bin/hero-ai-server.bat'] = Join-Path $sidecar 'bin/hero-ai-server.bat'
$libraries = Get-ChildItem -LiteralPath (Join-Path $sidecar 'lib') -File -Filter '*.jar' | Sort-Object Name
if (!$libraries) { throw 'The sidecar did not produce a JAR distribution.' }
foreach ($jar in $libraries) { $files["sidecar/lib/$($jar.Name)"] = $jar.FullName }
$runtimeRoot = Join-Path $sidecar 'runtime'
if (!(Test-Path -LiteralPath (Join-Path $runtimeRoot 'bin/java.exe')) -or
    !(Test-Path -LiteralPath (Join-Path $runtimeRoot 'legal/java.base/LICENSE'))) {
    throw 'The sidecar distribution is missing its bundled Windows Java runtime or legal notices.'
}
$runtimeFiles = Get-ChildItem -LiteralPath $runtimeRoot -Recurse -File | Sort-Object FullName
foreach ($file in $runtimeFiles) {
    $relative = [IO.Path]::GetRelativePath($runtimeRoot, $file.FullName).Replace('\', '/')
    $files["sidecar/runtime/$relative"] = $file.FullName
}
foreach ($repo in @('game-bridge', 'hero-ai-server', 'hero-ai-contract')) {
    $files["licenses/$repo.txt"] = Join-Path $bridge 'LICENSE'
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
