<#
.SYNOPSIS
Downloads the pinned upstream release binaries for this machine into a cache outside the repository.

.DESCRIPTION
For each upstream in UpstreamVersions.json that publishes a release binary for this operating system
and processor, downloads that asset from
https://github.com/<owner>/<repo>/releases/download/<version>/<asset> over HTTPS (no gh, no sign-in),
unpacks it and copies the upstream's executable into one folder, -Destination. Point the differential
tests at that folder with:

  . .\Set-DifferentialEnvironment.ps1 -UpstreamDirectory (& .\Get-UpstreamBinaries.ps1 -PrintDestination)

Hash rule (trust on first use): the downloaded asset's SHA-256 is written to
<Destination>/.hashes/<asset>.sha256 the first time. A later download whose SHA-256 differs throws,
names both hashes and leaves the binary in place. An upstream whose executable is already in
-Destination at its pinned version (recorded in <Destination>/.versions/<upstream>) is skipped.

GNU diff (diffutils, under "oracles" in UpstreamVersions.json) has no GitHub release. Its pin gives each
platform its own address and SHA-256 (ADR-0590): Git for Windows' MinGit on Windows, Debian's package on
Linux (unpacked with dpkg-deb, without which it is reported as not installable). A file with another
SHA-256 is refused before it is unpacked, -RequireRecordedHash or not. diff and the libraries it needs go
in the "diffutils" subfolder of -Destination. macOS is "not published".

Not downloadable, by design: duff publishes no release (only a source tag), csvkit is a Python
package installed with pip, and eza publishes no macOS binary. On Linux x86_64 eza is fetched twice:
"eza" is its musl build, and "eza-gnu" the glibc build of the same pinned release, which alone shows
the time a file was made (ADR-0572). Each is reported as "not published"
and the script still exits 0; Set-DifferentialEnvironment.ps1 then reports it missing and its
differential tests end Inconclusive.

Runs under Windows PowerShell 5.1, PowerShell 7 and pwsh on Linux and macOS.

.PARAMETER Upstream
UpstreamVersions.json keys to fetch (fd, ripgrep, fzf, gdu, eza, bat, jq, Miller, diffutils), or eza-gnu.
Default: all, and eza-gnu on Linux x86_64.

.PARAMETER Destination
The folder the executables go in. Default on Windows: $env:LOCALAPPDATA\Snip\upstream\bin.
Elsewhere: $env:XDG_CACHE_HOME/snip/upstream/bin, or ~/.cache/snip/upstream/bin.

.PARAMETER PrintDestination
Print -Destination's full path and exit, downloading nothing.

.PARAMETER RequireRecordedHash
Refuse an asset whose SHA-256 is not already in <Destination>/.hashes, before downloading it, instead of
trusting it on first use. .github/integration/Install-PinnedUpstreams.ps1 records the hashes on a fresh runner.

.PARAMETER SelfTest
Check the asset each upstream is given on each of the six platforms, print a PASS or FAIL line per
check, and exit 1 on any FAIL. Downloads nothing.

.EXAMPLE
.\Get-UpstreamBinaries.ps1 -Upstream fd
#>
[CmdletBinding()]
param(
    [string[]]$Upstream = @(),
    [string]$Destination = '',
    [switch]$PrintDestination,
    [switch]$RequireRecordedHash,
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-DefaultDestination {
    $onWindows = $PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows
    if ($onWindows) { return (Join-Path $env:LOCALAPPDATA 'Snip\upstream\bin') }
    $cache = if ($env:XDG_CACHE_HOME) { $env:XDG_CACHE_HOME } else { Join-Path $HOME '.cache' }
    return (Join-Path $cache 'snip/upstream/bin')
}

function Get-ThisPlatform {
    # windows, linux or macos, then x64 or arm64.
    $onWindows = $PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows
    $os = if ($onWindows) { 'windows' } elseif ($IsMacOS) { 'macos' } else { 'linux' }
    $machine = if ($onWindows) { $env:PROCESSOR_ARCHITECTURE } else { (& uname -m) }
    $arch = if ($machine -match '(?i)^(arm64|aarch64)$') { 'arm64' } else { 'x64' }
    return "$os-$arch"
}

function Get-UpstreamAsset {
    # The release asset an upstream publishes for -Platform, and its executable's name inside it,
    # or $null when that upstream publishes none. -Version is the pinned tag as written.
    param([string]$Name, [string]$Version, [string]$Platform)
    $os, $arch = $Platform -split '-'
    $bare = $Version -replace '^v', ''
    $exe = if ($os -eq 'windows') { '.exe' } else { '' }
    # The Rust target triples fd, ripgrep, bat and eza name their assets with.
    $cpu = @{ x64 = 'x86_64'; arm64 = 'aarch64' }[$arch]
    $triple = @{ windows = "$cpu-pc-windows-msvc"; linux = "$cpu-unknown-linux-musl"; macos = "$cpu-apple-darwin" }[$os]
    $pack = if ($os -eq 'windows') { 'zip' } else { 'tar.gz' }
    # Go's names, as fzf, gdu and Miller use them.
    $goArch = @{ x64 = 'amd64'; arm64 = 'arm64' }[$arch]
    $goOs = @{ windows = 'windows'; linux = 'linux'; macos = 'darwin' }[$os]
    switch ($Name) {
        'fd' { return @{ Asset = "fd-$Version-$triple.$pack"; Exe = "fd$exe" } }
        'ripgrep' { return @{ Asset = "ripgrep-$Version-$triple.$pack"; Exe = "rg$exe" } }
        'bat' { return @{ Asset = "bat-$Version-$triple.$pack"; Exe = "bat$exe" } }
        'fzf' { return @{ Asset = "fzf-$bare-${goOs}_$goArch.$pack"; Exe = "fzf$exe" } }
        'Miller' { return @{ Asset = "miller-$bare-$goOs-$goArch.$pack"; Exe = "mlr$exe" } }
        'gdu' {
            if ($os -eq 'windows') { return @{ Asset = "gdu_windows_$goArch.exe.zip"; Exe = 'gdu.exe'; From = "gdu_windows_$goArch.exe" } }
            return @{ Asset = "gdu_${goOs}_$goArch.tgz"; Exe = 'gdu'; From = "gdu_${goOs}_$goArch" }
        }
        'jq' {
            $jqOs = @{ windows = 'windows'; linux = 'linux'; macos = 'macos' }[$os]
            return @{ Asset = "jq-$jqOs-$goArch$exe"; Exe = "jq$exe"; Raw = $true }
        }
        'eza' {
            if ($os -eq 'macos' -or ($os -eq 'windows' -and $arch -eq 'arm64')) { return $null }
            if ($os -eq 'windows') { return @{ Asset = 'eza.exe_x86_64-pc-windows-gnu.zip'; Exe = 'eza.exe' } }
            $ezaLibc = if ($arch -eq 'x64') { 'musl' } else { 'gnu' }
            return @{ Asset = "eza_$cpu-unknown-linux-$ezaLibc.tar.gz"; Exe = 'eza' }
        }
        'eza-gnu' {
            if ($Platform -ne 'linux-x64') { return $null }
            return @{ Asset = 'eza_x86_64-unknown-linux-gnu.tar.gz'; Exe = 'eza-gnu'; From = 'eza' }
        }
        default { return $null }
    }
}

function Get-Sha256 {
    # Lower-case hex SHA-256 of a file, through .NET: Get-FileHash is missing where its module is not loaded.
    param([string]$Path)
    $sha = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($Path)
    try { return (($sha.ComputeHash($stream) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $stream.Dispose(); $sha.Dispose() }
}

function Get-RepositoryPath {
    param([string]$Url)
    return ($Url -replace '^https://github\.com/', '').TrimEnd('/')
}

function Install-UpstreamBinary {
    # Downloads, checks and unpacks one upstream into -Destination. Returns one report line.
    param([string]$Name, $Pin, [string]$Platform, [string]$Destination, [bool]$RequireRecordedHash)
    $asset = Get-UpstreamAsset -Name $Name -Version $Pin.version -Platform $Platform
    if ($null -eq $asset) { return "not published  $Name $($Pin.version) has no $Platform release binary" }
    $versionFile = Join-Path $Destination ".versions/$Name"
    $target = Join-Path $Destination $asset.Exe
    if ((Test-Path -LiteralPath $target) -and (Test-Path -LiteralPath $versionFile) -and ((Get-Content -LiteralPath $versionFile -Raw).Trim() -eq $Pin.version)) {
        return "cached         $Name $($Pin.version) $target"
    }
    $hashFile = Join-Path $Destination ".hashes/$($asset.Asset).sha256"
    if ($RequireRecordedHash -and -not (Test-Path -LiteralPath $hashFile)) { throw "$($asset.Asset): not downloaded, because no SHA-256 is recorded for it" }
    $url = "https://github.com/$(Get-RepositoryPath $Pin.repository)/releases/download/$($Pin.version)/$($asset.Asset)"
    $work = Join-Path ([IO.Path]::GetTempPath()) ("snip-upstream-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $work | Out-Null
    try {
        $download = Join-Path $work $asset.Asset
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        # Not the error itself: for a missing asset that prints the whole web page.
        try { Invoke-WebRequest -Uri $url -OutFile $download -UseBasicParsing }
        catch { throw "$url was not downloaded: $($_.Exception.Message)" }
        $hash = Get-Sha256 $download
        if (Test-Path -LiteralPath $hashFile) {
            $pinned = (Get-Content -LiteralPath $hashFile -Raw).Trim()
            if ($pinned -ne $hash) { throw "$($asset.Asset): SHA-256 $hash differs from the $pinned first recorded in $hashFile" }
        }
        $found = $download
        if (-not $asset.ContainsKey('Raw')) {
            $unpacked = Join-Path $work 'unpacked'
            New-Item -ItemType Directory -Path $unpacked | Out-Null
            if ($asset.Asset -like '*.zip') { Expand-Archive -LiteralPath $download -DestinationPath $unpacked }
            else {
                $tar = if ($PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows) { Join-Path $env:SystemRoot 'System32\tar.exe' } else { 'tar' }
                & $tar -xzf $download -C $unpacked
                if ($LASTEXITCODE -ne 0) { throw "$($asset.Asset): tar exited $LASTEXITCODE" }
            }
            $inside = if ($asset.ContainsKey('From')) { $asset.From } else { $asset.Exe }
            $found = @(Get-ChildItem -LiteralPath $unpacked -Recurse -File -Filter $inside) | Select-Object -First 1
            if ($null -eq $found) { throw "$($asset.Asset): no $inside inside" }
            $found = $found.FullName
        }
        New-Item -ItemType Directory -Force -Path (Join-Path $Destination '.hashes'), (Join-Path $Destination '.versions') | Out-Null
        Copy-Item -LiteralPath $found -Destination $target -Force
        if (-not ($PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows)) { & chmod +x $target }
        if (-not (Test-Path -LiteralPath $hashFile)) { Set-Content -LiteralPath $hashFile -Value $hash -NoNewline }
        Set-Content -LiteralPath $versionFile -Value $Pin.version -NoNewline
        return "downloaded     $Name $($Pin.version) $target"
    }
    finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}

function Get-OracleBinary {
    # The pin's entry for -Platform (url, sha256 and the files to unpack), or $null when it has none.
    param($Pin, [string]$Platform)
    $entry = $Pin.binaries.PSObject.Properties[$Platform]
    if ($null -eq $entry) { return $null }
    return $entry.Value
}

function Install-OracleBinary {
    # Downloads an oracle's package, checks it against the pinned SHA-256 and copies its files into
    # <Destination>/<Name>. Returns one report line.
    param([string]$Name, $Pin, [string]$Platform, [string]$Destination)
    $binary = Get-OracleBinary -Pin $Pin -Platform $Platform
    if ($null -eq $binary) { return "not published  $Name $($Pin.version) has no $Platform binary" }
    $folder = Join-Path $Destination $Name
    $target = Join-Path $folder (Split-Path -Leaf $binary.files[0])
    $versionFile = Join-Path $Destination ".versions/$Name"
    if ((Test-Path -LiteralPath $target) -and (Test-Path -LiteralPath $versionFile) -and ((Get-Content -LiteralPath $versionFile -Raw).Trim() -eq $Pin.version)) {
        return "cached         $Name $($Pin.version) $target"
    }
    $onWindows = $PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows
    $isDeb = $binary.url -like '*.deb'
    if ($isDeb -and -not (Get-Command dpkg-deb -ErrorAction SilentlyContinue)) { return "not installed  $Name $($Pin.version) needs dpkg-deb to unpack its Debian package" }
    $work = Join-Path ([IO.Path]::GetTempPath()) ("snip-upstream-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $work | Out-Null
    try {
        $download = Join-Path $work $(if ($isDeb) { 'package.deb' } else { 'package.zip' })
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        try { Invoke-WebRequest -Uri $binary.url -OutFile $download -UseBasicParsing }
        catch { throw "$($binary.url) was not downloaded: $($_.Exception.Message)" }
        $hash = Get-Sha256 $download
        if ($hash -ne $binary.sha256) { throw "$($binary.url): SHA-256 $hash differs from the $($binary.sha256) pinned in UpstreamVersions.json" }
        $unpacked = Join-Path $work 'unpacked'
        New-Item -ItemType Directory -Path $unpacked | Out-Null
        if ($isDeb) { & dpkg-deb -x $download $unpacked }
        else {
            $tar = if ($onWindows) { Join-Path $env:SystemRoot 'System32\tar.exe' } else { 'tar' }
            & $tar -xf $download -C $unpacked @($binary.files)
        }
        if ($LASTEXITCODE -ne 0) { throw "$($binary.url): unpacking exited $LASTEXITCODE" }
        New-Item -ItemType Directory -Force -Path $folder, (Join-Path $Destination '.versions') | Out-Null
        foreach ($file in $binary.files) { Copy-Item -LiteralPath (Join-Path $unpacked $file) -Destination $folder -Force }
        if (-not $onWindows) { & chmod +x $target }
        Set-Content -LiteralPath $versionFile -Value $Pin.version -NoNewline
        return "downloaded     $Name $($Pin.version) $target"
    }
    finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}

function Invoke-SelfTest {
    $script:failed = 0
    $check = {
        param([string]$Label, $Expected, $Actual)
        if ("$Expected" -ceq "$Actual") { Write-Output "PASS $Label" }
        else { Write-Output "FAIL $Label`n  expected: $Expected`n  actual:   $Actual"; $script:failed++ }
    }
    $asset = { param($n, $v, $p) $a = Get-UpstreamAsset -Name $n -Version $v -Platform $p; if ($null -eq $a) { '' } else { $a.Asset } }
    & $check 'fd on windows-x64' 'fd-v10.5.2-x86_64-pc-windows-msvc.zip' (& $asset 'fd' 'v10.5.2' 'windows-x64')
    & $check 'fd on macos-arm64' 'fd-v10.5.2-aarch64-apple-darwin.tar.gz' (& $asset 'fd' 'v10.5.2' 'macos-arm64')
    & $check 'ripgrep on linux-x64' 'ripgrep-16.0.0-x86_64-unknown-linux-musl.tar.gz' (& $asset 'ripgrep' '16.0.0' 'linux-x64')
    & $check 'bat on windows-arm64' 'bat-v0.27.0-aarch64-pc-windows-msvc.zip' (& $asset 'bat' 'v0.27.0' 'windows-arm64')
    & $check 'fzf drops the v' 'fzf-0.76.0-darwin_amd64.tar.gz' (& $asset 'fzf' 'v0.76.0' 'macos-x64')
    & $check 'Miller on linux-arm64' 'miller-6.24.0-linux-arm64.tar.gz' (& $asset 'Miller' 'v6.24.0' 'linux-arm64')
    & $check 'gdu on windows-x64' 'gdu_windows_amd64.exe.zip' (& $asset 'gdu' 'v6.0.0' 'windows-x64')
    & $check 'gdu on macos-arm64' 'gdu_darwin_arm64.tgz' (& $asset 'gdu' 'v6.0.0' 'macos-arm64')
    & $check 'jq on windows-x64 is a bare exe' 'jq-windows-amd64.exe' (& $asset 'jq' 'jq-1.8.2' 'windows-x64')
    & $check 'jq on macos-arm64' 'jq-macos-arm64' (& $asset 'jq' 'jq-1.8.2' 'macos-arm64')
    & $check 'eza on windows-x64' 'eza.exe_x86_64-pc-windows-gnu.zip' (& $asset 'eza' 'v0.23.5' 'windows-x64')
    & $check 'eza on linux-arm64 is gnu' 'eza_aarch64-unknown-linux-gnu.tar.gz' (& $asset 'eza' 'v0.23.5' 'linux-arm64')
    & $check 'eza on macos is not published' '' (& $asset 'eza' 'v0.23.5' 'macos-arm64')
    & $check 'eza on linux-x64 is musl' 'eza_x86_64-unknown-linux-musl.tar.gz' (& $asset 'eza' 'v0.23.5' 'linux-x64')
    & $check 'eza-gnu on linux-x64' 'eza_x86_64-unknown-linux-gnu.tar.gz' (& $asset 'eza-gnu' 'v0.23.5' 'linux-x64')
    & $check 'eza-gnu only on linux-x64' '' (& $asset 'eza-gnu' 'v0.23.5' 'windows-x64')
    & $check 'duff is not published' '' (& $asset 'duff' '0.5.2' 'linux-x64')
    & $check 'csvkit is not published' '' (& $asset 'csvkit' '2.2.0' 'windows-x64')
    & $check 'repository path' 'sharkdp/fd' (Get-RepositoryPath 'https://github.com/sharkdp/fd')
    $diffutils = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'UpstreamVersions.json') -Raw | ConvertFrom-Json).oracles.diffutils
    $oracle = { param($p) $b = Get-OracleBinary -Pin $diffutils -Platform $p; if ($null -eq $b) { '' } else { ($b.url -split '/')[-1] } }
    & $check 'diffutils on windows-x64' 'MinGit-2.56.1.2-64-bit.zip' (& $oracle 'windows-x64')
    & $check 'diffutils on windows-arm64' 'MinGit-2.56.1.2-arm64.zip' (& $oracle 'windows-arm64')
    & $check 'diffutils on linux-x64' 'diffutils_3.12-1_amd64.deb' (& $oracle 'linux-x64')
    & $check 'diffutils on linux-arm64' 'diffutils_3.12-1%2Bb1_arm64.deb' (& $oracle 'linux-arm64')
    & $check 'diffutils on macos is not published' '' (& $oracle 'macos-arm64')
    if ($script:failed) { exit 1 }
    exit 0
}

if ($SelfTest) { Invoke-SelfTest }
if (-not $Destination) { $Destination = Get-DefaultDestination }
if ($PrintDestination) { Write-Output $Destination; exit 0 }

$versions = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'UpstreamVersions.json') -Raw | ConvertFrom-Json
$pins = $versions.upstreams
$oracleNames = @($versions.oracles.PSObject.Properties.Name)
$names = if ($Upstream.Count) { $Upstream } else { @($pins.PSObject.Properties.Name) + $oracleNames }
$platform = Get-ThisPlatform
if (-not $Upstream.Count -and $platform -eq 'linux-x64') { $names += 'eza-gnu' }
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
foreach ($name in $names) {
    if ($oracleNames -contains $name) {
        Write-Output (Install-OracleBinary -Name $name -Pin $versions.oracles.$name -Platform $platform -Destination $Destination)
        continue
    }
    $pin = $pins.($name -replace '-gnu$', '')
    if ($null -eq $pin) { throw "$name is not in UpstreamVersions.json" }
    Write-Output (Install-UpstreamBinary -Name $name -Pin $pin -Platform $platform -Destination $Destination -RequireRecordedHash $RequireRecordedHash.IsPresent)
}
