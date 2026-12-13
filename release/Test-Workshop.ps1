#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Package,
    [Parameter(Mandatory)] [string] $SourceRef,
    [Parameter(Mandatory)] [ValidatePattern('^[0-9a-f]{40}$')] [string] $SourceCommit,
    [string] $SteamContentDirectory,
    [switch] $SmokeTest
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
    $required = @('Plugins/Hvtk.Bridge.Core.dll', 'Plugins/Hvtk.Bridge.Plugin.dll',
        'Plugins/Hvtk.Social.UI.dll', 'Plugins/Hvtk.Sidecar.Host.dll',
        'ModInfo.json', 'tkplugin.json',
        'sidecar/bin/hero-ai-server.bat', 'sidecar/runtime/bin/java.exe', 'sidecar/runtime/legal/java.base/LICENSE',
        'README.txt', 'licenses/game-bridge.txt', 'licenses/hero-ai-contract.txt', 'licenses/hero-ai-server.txt',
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
    $tkReader = [IO.StreamReader]::new($entries['tkplugin.json'].Open())
    try { $tkPlugin = $tkReader.ReadToEnd() | ConvertFrom-Json }
    finally { $tkReader.Dispose() }
    if ($tkPlugin.schema -ne 1 -or $tkPlugin.plugins -cne 'Plugins') {
        throw 'Invalid tkplugin.json loader metadata.'
    }
    $modReader = [IO.StreamReader]::new($entries['ModInfo.json'].Open())
    try { $modInfo = @($modReader.ReadToEnd() | ConvertFrom-Json) }
    finally { $modReader.Dispose() }
    if ($modInfo.Count -eq 0 -or [string]::IsNullOrWhiteSpace($modInfo[0].name)) {
        throw 'Invalid ModInfo.json metadata.'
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
if ($SmokeTest) {
    $tempRoot = Join-Path ([IO.Path]::GetTempPath()) ("hvtk-smoke-" + [guid]::NewGuid().ToString('N'))
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    $port = ([System.Net.IPEndPoint]$listener.LocalEndpoint).Port
    $listener.Stop()
    try {
        Expand-Archive -LiteralPath (Resolve-Path -LiteralPath $Package).Path -DestinationPath $tempRoot
        $launcher = Join-Path $tempRoot 'sidecar/bin/hero-ai-server.bat'
        $dbPath = Join-Path $tempRoot 'smoke.db'
        $psi = [System.Diagnostics.ProcessStartInfo]::new()
        $psi.FileName = $launcher
        $psi.Arguments = "--port $port --db `"$dbPath`" --stop-on-stdin-close"
        $psi.WorkingDirectory = Join-Path $tempRoot 'sidecar'
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        $psi.Environment['JAVA_HOME'] = 'missing'
        $psi.Environment['PATH'] = "$env:SystemRoot\System32"
        $process = [System.Diagnostics.Process]::Start($psi)
        if (!$process) { throw 'Failed to start bundled sidecar launcher.' }
        try {
            $process.BeginOutputReadLine()
            $process.BeginErrorReadLine()
            $client = [System.Net.Http.HttpClient]::new([System.Net.Http.SocketsHttpHandler]@{ UseProxy = $false })
            try {
                $client.Timeout = [TimeSpan]::FromSeconds(2)
                $deadline = [DateTimeOffset]::UtcNow.AddSeconds(30)
                $ready = $null
                while ([DateTimeOffset]::UtcNow -lt $deadline) {
                    if ($process.HasExited) { throw "Bundled sidecar exited during startup (code $($process.ExitCode))." }
                    try {
                        $response = $client.GetAsync("http://127.0.0.1:$port/ready").GetAwaiter().GetResult()
                        if ($response.IsSuccessStatusCode) {
                            $ready = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
                            break
                        }
                        throw "Unexpected HTTP $([int]$response.StatusCode) from /ready."
                    }
                    catch [System.Net.Http.HttpRequestException], [System.Threading.Tasks.TaskCanceledException] {
                        Start-Sleep -Milliseconds 300
                    }
                }
                if (!$ready) { throw 'Bundled sidecar did not become ready within 30 seconds.' }
                if ($ready.application -cne 'hero-ai-server' -or $ready.version -cne $locked.server.version -or
                    $ready.protocolVersion -ne 1 -or $ready.status -cne 'ready') {
                    throw "Unexpected /ready identity: $($ready | ConvertTo-Json -Compress)"
                }
                $process.StandardInput.Close()
                if (!$process.WaitForExit(15000)) {
                    $process.Kill($true)
                    throw 'Bundled sidecar failed to exit cleanly on stdin EOF.'
                }
                if ($process.ExitCode -ne 0) {
                    throw "Bundled sidecar exited with code $($process.ExitCode) on stdin EOF."
                }
            }
            finally {
                $client.Dispose()
            }
        }
        finally {
            if (!$process.HasExited) { $process.Kill($true) }
            $process.Dispose()
        }
    }
    finally {
        if (Test-Path -LiteralPath $tempRoot) { Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
    }
    Write-Output "Smoke test passed without global Java (Server $($locked.server.version))"
}
Write-Output "Verified $($manifest.files.Count) payload hashes for $SourceRef at $SourceCommit"
