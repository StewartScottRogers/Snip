<#
.SYNOPSIS
    Installs snip, Snip's command-line tool, on Windows from its GitHub release.

.DESCRIPTION
    Downloads the native snip.exe archive for this machine's processor (x64 or arm64) from
    the rolling `preview` pre-release (or the release named by -Version), checks it against
    the release's SHA256SUMS, and puts snip.exe in a directory of its own.

    Snip is still being ported: `snip --help` and `snip --version` work, and every
    subcommand answers "not yet ported" and exits 2. See DOWNLOAD.md.

.EXAMPLE
    irm https://raw.githubusercontent.com/StewartScottRogers/Snip/master/install.ps1 | iex
.EXAMPLE
    .\install.ps1 -Version v0.1.0 -AddToPath
#>
[CmdletBinding()]
param(
    # Release tag to install, e.g. v0.1.0. Default: preview, the latest build of master.
    [string]$Version = 'preview',
    # Where snip.exe goes.
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\snip\bin'),
    # Also add InstallDir to the user PATH.
    [switch]$AddToPath
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
# Windows PowerShell 5.1 may default to TLS 1.0, which GitHub refuses.
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

$repo = 'StewartScottRogers/Snip'
$arch = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
switch ($arch) {
    'X64'   { $rid = 'win-x64' }
    'Arm64' { $rid = 'win-arm64' }
    default { throw "install.ps1: unsupported processor $arch; see DOWNLOAD.md" }
}
$package = "snip-$rid.zip"
$base = "https://github.com/$repo/releases/download/$Version"

$tmp = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
New-Item -ItemType Directory -Path $tmp | Out-Null
try {
    Write-Host "Downloading $package ($Version)"
    Invoke-WebRequest -UseBasicParsing -Uri "$base/$package" -OutFile (Join-Path $tmp $package)
    Invoke-WebRequest -UseBasicParsing -Uri "$base/SHA256SUMS" -OutFile (Join-Path $tmp 'SHA256SUMS')

    $line = Get-Content (Join-Path $tmp 'SHA256SUMS') | Where-Object { $_ -match "\s\*?$([regex]::Escape($package))$" }
    if (-not $line) { throw "install.ps1: $package is not listed in SHA256SUMS" }
    $expected = ($line -split '\s+')[0]
    $actual = (Get-FileHash (Join-Path $tmp $package) -Algorithm SHA256).Hash
    if ($expected -ne $actual) { throw "install.ps1: checksum mismatch for $package" }

    Expand-Archive -Path (Join-Path $tmp $package) -DestinationPath (Join-Path $tmp 'x')
    New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    Copy-Item (Join-Path $tmp 'x\snip.exe') (Join-Path $InstallDir 'snip.exe') -Force
} finally {
    Remove-Item -Recurse -Force $tmp
}

Write-Host "Installed $(Join-Path $InstallDir 'snip.exe')"
if ($AddToPath) {
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    if (($userPath -split ';') -notcontains $InstallDir) {
        [Environment]::SetEnvironmentVariable('Path', "$InstallDir;$userPath", 'User')
        Write-Host "Added $InstallDir to the user PATH (open a new terminal to pick it up)."
    }
}
Write-Host 'The subcommands are not yet ported: each answers "not yet ported" and exits 2. Try: snip --help'
