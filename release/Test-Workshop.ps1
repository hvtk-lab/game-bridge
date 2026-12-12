#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Package,
    [Parameter(Mandatory)] [string] $SourceRef,
    [Parameter(Mandatory)] [ValidatePattern('^[0-9a-f]{40}$')] [string] $SourceCommit,
    [string] $SteamContentDirectory
)

$ErrorActionPreference = 'Stop'
$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
try {
    $entries = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $archive.Entries) {
        if ($entry.FullName -notmatch '^[a-zA-Z0-9._-]+(/[a-zA-Z0-9._-]+)*$' -or
            $entry.FullName.Split('/') -contains '..' -or $entry.FullName.Split('/') -contains '.') {
            throw "Unsafe archive path: $($entry.FullName)"
        }
        $entries.Add($entry.FullName, $entry)
    }
    $reader = [IO.StreamReader]::new($entries['release.json'].Open())
    try { $manifestText = $reader.ReadToEnd() }
    finally { $reader.Dispose() }
    $manifest = ConvertFrom-Json -InputObject $manifestText -AsHashtable
    if ($manifest.sourceRef -cne $SourceRef -or $manifest.bridgeCommit -ne $SourceCommit) {
        throw 'Workshop manifest does not match the expected release ref and commit.'
    }
    $locked = Get-Content "$PSScriptRoot/inputs.json" -Raw | ConvertFrom-Json -AsHashtable
    if (($manifest.inputs | ConvertTo-Json -Depth 8) -cne ($locked | ConvertTo-Json -Depth 8)) {
        throw 'Workshop inputs differ from the tagged lock file.'
    }
    $required = @('BepInEx/plugins/Hvtk.Bridge.Core.dll', 'BepInEx/plugins/Hvtk.Bridge.Plugin.dll',
        'BepInEx/plugins/Hvtk.Social.UI.dll', 'sidecar/bin/hero-ai-server.bat', 'README.txt',
        'licenses/game-bridge.txt', 'licenses/hero-ai-contract.txt', 'licenses/hero-ai-server.txt',
        "sidecar/lib/hero-ai-server-$($locked.server.version).jar")
    foreach ($module in 'common', 'bridge', 'dashboard') {
        $required += "sidecar/lib/$module-jvm-$($locked.contract.version).jar"
    }
    if ($entries.Count -ne ($manifest.files.Count + 1) -or $manifest.files.Contains('release.json')) {
        throw 'Unexpected ZIP inventory.'
    }
    foreach ($path in $required) {
        if (!$manifest.files.Contains($path)) { throw "Missing required package file: $path" }
    }
    foreach ($entry in $manifest.files.GetEnumerator()) {
        $stream = $entries[$entry.Key].Open()
        try { $hash = (Get-FileHash -InputStream $stream).Hash }
        finally { $stream.Dispose() }
        if ($hash -ne $entry.Value) { throw "ZIP hash mismatch: $($entry.Key)" }
        if ($SteamContentDirectory -and
            (Get-FileHash -LiteralPath (Join-Path $SteamContentDirectory $entry.Key)).Hash -ne $hash) {
            throw "Steam content hash mismatch: $($entry.Key)"
        }
    }
    if ($SteamContentDirectory) {
        $steamRoot = (Resolve-Path -LiteralPath $SteamContentDirectory).Path
        $steamFiles = Get-ChildItem -LiteralPath $steamRoot -Recurse -Force -File | ForEach-Object {
            [IO.Path]::GetRelativePath($steamRoot, $_.FullName).Replace('\', '/')
        }
        if (Compare-Object -ReferenceObject @($entries.Keys) -DifferenceObject @($steamFiles) -CaseSensitive) {
            throw 'Steam content inventory differs from the verified ZIP.'
        }
        $manifestPath = Join-Path $SteamContentDirectory 'release.json'
        if ([IO.File]::ReadAllText((Resolve-Path -LiteralPath $manifestPath).Path) -cne $manifestText) {
            throw 'Steam content manifest differs from the verified ZIP.'
        }
    }
}
finally { $archive.Dispose() }
Write-Output "Verified $($manifest.files.Count) payload hashes for $SourceRef at $SourceCommit"
