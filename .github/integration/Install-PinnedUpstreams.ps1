<#
.SYNOPSIS
    Installs the pinned upstream releases on an Integration test runner, each checked against a
    SHA-256 recorded here, and names them in SNIP_UPSTREAM_* variables for the later steps.

.DESCRIPTION
    $recorded below says which upstreams each kind of runner downloads. To add one to a runner,
    add one line there: its SHA-256 and the name of its release asset.

    Get-UpstreamBinaries.ps1 downloads the asset from the upstream's GitHub release at the version
    UpstreamVersions.json pins. It trusts an asset's SHA-256 on first use (ADR-0015), and a fresh runner
    always is a first use, so this script records each expected SHA-256 first and passes
    -RequireRecordedHash: any other asset, as after a moved pin whose line is not changed here, is not
    downloaded, and one with another SHA-256 is not unpacked.

    Each tool has its own folder, process and time limit, so one that cannot be fetched leaves only
    its own variable unset (its tests end Inconclusive). No downloaded program runs before its hash
    has matched, and a copy of a tool the runner came with is never used.

    Writes one error annotation per tool that is not installed, then the tools the tests compare
    Snip with, and exits 1 when any is missing or when this kind of runner has no line in $recorded.
    A Windows runner gets only GNU diff (diffutils). Needs PowerShell 7.

.PARAMETER Directory
    The folder the downloads and the programs go in. It should not exist yet.

.PARAMETER TimeLimitSeconds
    How long one tool's download may take.

.EXAMPLE
    ./.github/integration/Install-PinnedUpstreams.ps1 -Directory "$env:RUNNER_TEMP/upstream"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Directory,
    [int] $TimeLimitSeconds = 90
)
$ErrorActionPreference = 'Stop'

# By "uname -sm". Each hash is the SHA-256 GitHub's release API gives for the asset. ripgrep, fzf, gdu,
# jq and Miller also publish a checksums file with the release, and eza lists its checksums in the
# release notes; theirs are the same. fd and bat publish none, so theirs rest on GitHub alone.
# Every tool here is a program the workflow downloads and runs: Stewart approves each one (ADR-0015).
# eza-gnu is the glibc build of the pinned eza release, for the created-time comparisons (ADR-0572).
$recorded = @{
    'Linux x86_64' = [ordered]@{
        fd      = '7e2d07fa2b8807642aaec67b7e2972a9fbe4db26fcb340a7372392db42b26694  fd-v10.5.2-x86_64-unknown-linux-musl.tar.gz'
        ripgrep = '54268ab4643c00a290a29b0086066d64b3f56236dd805ec64629a86f9bd29fd0  ripgrep-16.0.0-x86_64-unknown-linux-musl.tar.gz'
        fzf     = '7eb7b8db41cd3d996979cc816e79221613aa841ab895943b4156fca44177d4a5  fzf-0.76.0-linux_amd64.tar.gz'
        gdu     = 'a65ac69f50eba435e3a095e1e83a6749e1c90674773c471887050bee9ea21e66  gdu_linux_amd64.tgz'
        eza     = 'e06eebab74b73d6b7d51a796a353824b001bea82df077706382e100815d28904  eza_x86_64-unknown-linux-musl.tar.gz'
        'eza-gnu' = '35c70c5c43c29108075e58b893234c67ef585f0b53a7eaf8e9e7d4eec9f339b4  eza_x86_64-unknown-linux-gnu.tar.gz'
        bat     = '350b244087c555d316f82c3c2ee45e3273b4dac2530890be892452eb8aa3d22c  bat-v0.27.0-x86_64-unknown-linux-musl.tar.gz'
        jq      = 'b1c22172dd303f3be49e935aa56aa48a8b7a46e0bc838b4997d3bb451495870f  jq-linux-amd64'
        Miller  = '2077af0043ad9e65e9037a86d137779c6b48ee4e199810c7d58ddcf2068cb0d9  miller-6.24.0-linux-amd64.tar.gz'
        diffutils = '681796e743a07d6eac76eb05f0862dc2f7bc5061c7cd46c1e2cb595c8d9cf6c2  diffutils_3.12-1_amd64.deb'
    }
    'Windows' = [ordered]@{
        diffutils = 'e9a9cad9be796c049d2bf709aadb728d85615011675b8e0c67548bda66f30d28  MinGit-2.56.1.2-64-bit.zip'
    }
    'Darwin arm64' = [ordered]@{
        ripgrep = '5a145656d5067144001bfce6648767fd3254599aa736f1ffdb7fb907760b8ca1  ripgrep-16.0.0-aarch64-apple-darwin.tar.gz'
        gdu     = '7c149764a74b7d153a0d192109fa6d35162ccaaa517e5661816949ff1c1b1933  gdu_darwin_arm64.tgz'
        jq      = '2d75340ba57a4b4b4c8708a21c2dc8e958a48aaa8bba13b27f77f6e4c0eca07e  jq-macos-arm64'
    }
}

function Write-NotInstalled {
    param([string] $Tool, [string] $Reason)
    "::error title=$Tool was not installed::$Reason Its differential tests end Inconclusive."
}

$machine = if ($IsLinux -or $IsMacOS) { "$(uname -sm)" } else { 'Windows' }
$sums = $recorded[$machine]
if (-not $sums) {
    "::error title=No upstream was installed::This runner is '$machine', and Install-PinnedUpstreams.ps1 records hashes only for: $(($recorded.Keys | Sort-Object) -join ', '). Every differential test ends Inconclusive."
    exit 1
}

$repository = Split-Path (Split-Path $PSScriptRoot)
$versions = Get-Content -LiteralPath (Join-Path $repository 'UpstreamVersions.json') -Raw | ConvertFrom-Json
$pins = $versions.upstreams
# diffutils is pinned apart, under "oracles", with its own hash (ADR-0590).
$pins | Add-Member -NotePropertyName diffutils -NotePropertyValue $versions.oracles.diffutils
$bin = (New-Item -ItemType Directory -Force (Join-Path $Directory 'bin')).FullName
$downloaded = foreach ($tool in $sums.Keys) {
    $hash, $asset = $sums[$tool] -split '  '
    $folder = Join-Path $Directory "download/$tool"
    $hashes = New-Item -ItemType Directory -Force (Join-Path $folder '.hashes')
    Set-Content -LiteralPath (Join-Path $hashes "$asset.sha256") -Value $hash -NoNewline

    # macOS has no timeout command.
    $start = [Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh'))
    foreach ($argument in '-NoProfile', '-File', (Join-Path $repository 'Get-UpstreamBinaries.ps1'), '-Upstream', $tool, '-Destination', $folder, '-RequireRecordedHash') {
        $start.ArgumentList.Add($argument)
    }
    $download = [Diagnostics.Process]::Start($start)
    if (-not $download.WaitForExit($TimeLimitSeconds * 1000)) {
        $download.Kill($true)
        Write-NotInstalled $tool "Its download took more than $TimeLimitSeconds seconds." | Out-Host
        continue
    }
    if ($download.ExitCode -ne 0) {
        Write-NotInstalled $tool "The release asset for $($pins.($tool -replace '-gnu$', '').version) was not downloaded, or is not $asset with the SHA-256 recorded for it: see the error above." | Out-Host
        continue
    }
    # diff and the libraries it needs come in a folder of their own, which moves as it is.
    Get-ChildItem -LiteralPath $folder | Where-Object Name -NE '.hashes' | Move-Item -Destination $bin
    $tool
}

# Checks each program's version. It also searches PATH, hence the test for our own folder.
. (Join-Path $repository 'Set-DifferentialEnvironment.ps1') -UpstreamDirectory $bin
$installed = @(foreach ($tool in $sums.Keys) {
    $variable = "SNIP_UPSTREAM_$($tool.ToUpperInvariant().Replace('-', '_'))"
    $path = [Environment]::GetEnvironmentVariable($variable)
    if ($path -and $path.StartsWith($bin + [IO.Path]::DirectorySeparatorChar)) {
        if ($env:GITHUB_ENV) { "$variable=$path" | Add-Content -LiteralPath $env:GITHUB_ENV }
        "$tool $($pins.($tool -replace '-gnu$', '').version)"
    }
    elseif ($tool -in $downloaded) {
        Write-NotInstalled $tool "The downloaded program did not run, or is not $($pins.($tool -replace '-gnu$', '').version)." | Out-Host
    }
})

''
"The tests on this runner ($machine) compare Snip with $($installed.Count) of the $($sums.Count) upstreams recorded for it: $(if ($installed) { $installed -join ', ' } else { 'none' })."
exit [int]($installed.Count -ne $sums.Count)
