<#
.SYNOPSIS
    Runs one command line through an upstream's pinned reference binary and through the
    snip subcommand that ports it, each in a controlled environment, and returns both exit
    codes, stdout bytes and stderr text.

.DESCRIPTION
    The gap analysis office's measurement tools compare each port with its pinned upstream
    release (UpstreamVersions.json, the oracle in CLAUDE.md "Ports"). The reference binary
    is found through SNIP_UPSTREAM_<KEY> (Set-DifferentialEnvironment sets these) or on
    PATH, and is used only when its version line names the pinned version; otherwise
    Reference is $null and the caller falls back to the release's documents. Nothing is
    ever downloaded.

    "-Upstream fd -Arguments --hidden" runs "fd --hidden" and "snip find --hidden".

    Dot-source GapProbeFunctions.ps1 for the functions; run this script to probe one
    command line, or with -SelfTest. ASCII only; runs under Windows PowerShell 5.1 and
    PowerShell 7.

.PARAMETER Upstream
    The UpstreamVersions.json key: fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit, jq or Miller.

.PARAMETER Program
    For an upstream that ships several programs (csvkit), the program: csvcut, csvgrep, ...
    Default: the upstream's first program.

.PARAMETER Arguments
    The command line's arguments, without the program name.

.PARAMETER Environment
    Variables to add or override; a $null value removes the variable.

.PARAMETER WorkingDirectory
    The folder both runs start in. Default: a fresh empty folder, deleted after each run.

.PARAMETER StandardInput
    Bytes written to each run's standard input, which is then closed.

.PARAMETER TimeoutSeconds
    Each run is killed after this many seconds and reported with ExitCode $null and
    TimedOut $true. Default: 20.

.PARAMETER CandidatePath
    The Snip.Console binary (or a .ps1 stand-in). Default: Get-GapCandidateSnip.

.PARAMETER ReferencePath
    The reference binary (or a .ps1 stand-in). Default: Get-GapReferencePath's lookup.

.PARAMETER TargetVersion
    The version the reference must name. Default: the pinned version.

.PARAMETER SelfTest
    Checks the upstream table, the quoting, the environment control, the timeout, the
    version match, the reference lookup and the inventories against stand-in fixtures,
    prints a PASS or FAIL line per check, and exits 1 on any FAIL. Needs no upstream binary.

.EXAMPLE
    Gap/Tools/Invoke-GapProbe.ps1 -Upstream jq -Arguments '--version'
#>
[CmdletBinding()]
param(
    [string] $Upstream,
    [string] $Program,
    [AllowEmptyString()] [string[]] $Arguments = @(),
    [hashtable] $Environment = @{},
    [string] $WorkingDirectory,
    [byte[]] $StandardInput,
    [int] $TimeoutSeconds = 20,
    [string] $CandidatePath,
    [string] $ReferencePath,
    [string] $TargetVersion,
    [switch] $SelfTest
)

. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')

if ($MyInvocation.InvocationName -ne '.') {
    if ($SelfTest) {
        $lines = @(Invoke-GapProbeSelfTest)
        $lines | ForEach-Object { Write-Output $_ }
        if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -gt 0) { exit 1 }
        exit 0
    }
    if (-not $Upstream) { throw 'Pass -Upstream, or -SelfTest.' }
    $chosen = Get-GapUpstream -Name $Upstream
    $chosenProgram = @($chosen.Profile.programs)[0]
    if ($Program) {
        $chosenProgram = @($chosen.Profile.programs | Where-Object { $_.name -ieq $Program })[0]
        if ($null -eq $chosenProgram) { throw "$($chosen.Key) ships no program '$Program'." }
    }
    $probeParameters = @{ Upstream = $chosen; Program = $chosenProgram; Arguments = $Arguments; Environment = $Environment; WorkingDirectory = $WorkingDirectory; StandardInput = $StandardInput; TimeoutSeconds = $TimeoutSeconds; CandidatePath = $CandidatePath; ReferencePath = $ReferencePath; TargetVersion = $TargetVersion }
    Invoke-GapProbe @probeParameters
}
