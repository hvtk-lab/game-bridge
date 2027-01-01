$script:ExpectedSidecarProtocolVersion = 3

function Test-SidecarReadyIdentity {
    param(
        [Parameter(Mandatory)] [AllowNull()] [object] $Ready,
        [Parameter(Mandatory)] [string] $ExpectedVersion,
        [int] $ExpectedProtocol = $script:ExpectedSidecarProtocolVersion
    )

    if ($null -eq $Ready) { return $false }
    if ($Ready.application -cne 'hero-ai-server') { return $false }
    if ($Ready.version -cne $ExpectedVersion) { return $false }
    if ($null -eq $Ready.protocolVersion -or ($Ready.protocolVersion -isnot [int] -and $Ready.protocolVersion -isnot [long]) -or $Ready.protocolVersion -ne $ExpectedProtocol) {
        return $false
    }
    if ($Ready.status -cne 'ready') { return $false }
    return $true
}
