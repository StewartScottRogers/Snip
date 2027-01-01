<#
.SYNOPSIS
    Downloads one pinned upstream's release source tarball from GitHub, checks it against a
    pinned SHA-256 and caches the extracted source tree for the gap analysis office.

.DESCRIPTION
    The gap analysis office reads each upstream's documents (its option and environment
    inventories) from the source of the release UpstreamVersions.json pins. This script
    fetches https://github.com/<owner>/<repo>/archive/refs/tags/<version>.tar.gz for any of
    the ten pinned upstreams (fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit, jq, Miller) and
    extracts all of it, without its top folder, into <CacheRoot>/<upstream>/<version>/, a
    cache outside the repository. It prints that folder's full path as the last line on
    standard output.

    Hash rule: the tarball's SHA-256 is computed with Get-FileHash. When
    <BaselinesDirectory>/<upstream>-<version>.json exists and its sha256 differs, the script
    throws, names both hashes and leaves the cache untouched. When that manifest does not
    exist, the script writes it (trust on first use). GitHub generates tag archives on
    request; if it ever regenerates one with different bytes, the mismatch is reported
    rather than silently accepted.

    Cache: <CacheRoot>/<upstream>/<version>/.complete is written last and holds the hash, so
    an interrupted extraction is redone. When .complete already holds the pinned hash and no
    -ArchivePath or -SaveArchiveTo is given, the script returns at once without downloading.

    Extraction uses Windows' own System32\tar.exe (a Git Bash GNU tar earlier on PATH reads
    "C:\..." as a remote host), and plain tar off Windows. Runs under Windows PowerShell 5.1,
    PowerShell 7 and pwsh on Linux and macOS. On Windows the archive's symbolic links are left
    out: tar cannot create them without a privilege (ripgrep's HomebrewFormula is one), and the
    inventories are read from the files they point to.

.PARAMETER Upstream
    The UpstreamVersions.json key. When omitted, -Version must equal exactly one upstream's
    pinned version, and that upstream is used.

.PARAMETER Version
    The release tag, for example v10.5.2 or jq-1.8.2. Default: the pinned version.

.PARAMETER CacheRoot
    The folder holding <upstream>/<version> subfolders. Default on Windows:
    $env:LOCALAPPDATA\Snip\gap\upstream. Elsewhere: $env:XDG_CACHE_HOME/snip-gap/upstream,
    or ~/.cache/snip-gap/upstream.

.PARAMETER ArchivePath
    A local tarball to use instead of downloading; for self-tests. It is always hashed and
    checked, even when the cache is already complete.

.PARAMETER SaveArchiveTo
    Also copies the checked tarball to this file, so a caller can build the upstream from
    the very source the office measures against. The tarball is downloaded even when the
    cache is complete.

.PARAMETER BaselinesDirectory
    The folder holding the <upstream>-<version>.json manifests. Default: Gap/Baselines.

.PARAMETER SelfTest
    Builds a tiny tarball in a temporary folder, runs the script against it with temporary
    -CacheRoot and -BaselinesDirectory, prints a PASS or FAIL line per check, and exits 1
    on any FAIL. Downloads nothing.

.EXAMPLE
    Gap/Tools/Get-UpstreamRelease.ps1 -Upstream fd

.EXAMPLE
    Gap/Tools/Get-UpstreamRelease.ps1 -Upstream jq -Version jq-1.8.2 -SaveArchiveTo $env:TEMP\jq.tar.gz
#>
[CmdletBinding()]
param(
    [string] $Upstream,
    [string] $Version,
    [string] $CacheRoot,
    [string] $ArchivePath,
    [string] $BaselinesDirectory,
    [string] $SaveArchiveTo,
    [switch] $SelfTest
)

$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 has no $PSScriptRoot while it binds parameter defaults.
if ([string]::IsNullOrEmpty($BaselinesDirectory)) {
    $BaselinesDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'Baselines'
}
$ProgressPreference = 'SilentlyContinue'

function Test-OnWindows {
    return $env:OS -eq 'Windows_NT'
}

function Get-TarPath {
    if (Test-OnWindows) {
        $systemTar = Join-Path $env:SystemRoot 'System32\tar.exe'
        if (Test-Path -LiteralPath $systemTar) { return $systemTar }
    }
    return 'tar'
}

# The --exclude options that keep Windows tar from failing on the archive's symbolic links.
function Get-LinkExclusions([string] $Tar, [string] $Archive) {
    if (-not (Test-OnWindows)) { return }
    foreach ($line in (& $Tar -tvzf $Archive)) {
        if ($line -match '^l.*?\s(?:\d{1,2}:\d{2}|\d{4})\s(.+?) -> ') {
            '--exclude'
            $Matches[1]
        }
    }
}

function Get-DefaultCacheRoot {
    if (Test-OnWindows) {
        return Join-Path $env:LOCALAPPDATA (Join-Path 'Snip' (Join-Path 'gap' 'upstream'))
    }
    $cacheHome = $env:XDG_CACHE_HOME
    if ([string]::IsNullOrEmpty($cacheHome)) { $cacheHome = Join-Path $HOME '.cache' }
    return Join-Path $cacheHome (Join-Path 'snip-gap' 'upstream')
}

function Write-Utf8File([string] $Path, [string] $Text) {
    [System.IO.File]::WriteAllText($Path, $Text, (New-Object System.Text.UTF8Encoding $false))
}

function Invoke-SelfTest {
    function Report([bool] $Passed, [string] $Check) {
        if ($Passed) { Write-Output "PASS $Check" } else { Write-Output "FAIL $Check"; $script:selfTestFailed = $true }
    }
    $script:selfTestFailed = $false
    $work = Join-Path ([System.IO.Path]::GetTempPath()) ("gap-release-selftest-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path (Join-Path $work 'source/fd-9.9.9/doc') -Force | Out-Null
    try {
        Write-Utf8File (Join-Path $work 'source/fd-9.9.9/doc/fd.1') ".B \-\-hidden`n"
        Write-Utf8File (Join-Path $work 'source/fd-9.9.9/LICENSE-MIT') "MIT`n"
        $tar = Get-TarPath
        $archive = Join-Path $work 'fd-9.9.9.tar.gz'
        & $tar -czf $archive -C (Join-Path $work 'source') 'fd-9.9.9' | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "tar could not build $archive." }
        $cache = Join-Path $work 'cache'
        $baselines = Join-Path $work 'baselines'
        New-Item -ItemType Directory -Path $baselines | Out-Null
        $manifestPath = Join-Path $baselines 'fd-v9.9.9.json'
        $versionFolder = Join-Path $cache (Join-Path 'fd' 'v9.9.9')
        $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()

        $printed = @(& $PSCommandPath -Upstream fd -Version v9.9.9 -ArchivePath $archive -CacheRoot $cache -BaselinesDirectory $baselines)
        $manifest = if (Test-Path -LiteralPath $manifestPath) { Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json } else { $null }
        Report ($null -ne $manifest -and $manifest.sha256 -eq $hash -and $manifest.version -eq 'v9.9.9' -and $manifest.upstream -eq 'fd' -and $manifest.url -like '*sharkdp/fd/archive/refs/tags/v9.9.9.tar.gz') 'first run writes the manifest with the archive''s hash and the GitHub tag archive''s URL'

        $allThere = (Test-Path -LiteralPath (Join-Path $versionFolder 'doc/fd.1')) -and (Test-Path -LiteralPath (Join-Path $versionFolder 'LICENSE-MIT'))
        Report $allThere 'the whole source tree is extracted without its top folder'
        Report ($printed.Count -ge 1 -and $printed[-1] -eq (Resolve-Path -LiteralPath $versionFolder).Path) 'the last printed line is the version''s cache folder'

        $sentinel = Join-Path $versionFolder 'sentinel'
        Write-Utf8File $sentinel 'left by the self-test'
        $printedAgain = @(& $PSCommandPath -Upstream fd -Version v9.9.9 -ArchivePath $archive -CacheRoot $cache -BaselinesDirectory $baselines)
        Report ((Test-Path -LiteralPath $sentinel) -and $printedAgain[-1] -eq $printed[-1]) 'a second run with the same archive returns without re-extracting'

        $saved = Join-Path $work (Join-Path 'saved' 'fd.tar.gz')
        & $PSCommandPath -Upstream fd -Version v9.9.9 -ArchivePath $archive -CacheRoot $cache -BaselinesDirectory $baselines -SaveArchiveTo $saved | Out-Null
        Report ((Test-Path -LiteralPath $saved) -and (Get-FileHash -LiteralPath $saved -Algorithm SHA256).Hash.ToLowerInvariant() -eq $hash) '-SaveArchiveTo copies the checked tarball'

        $otherArchive = Join-Path $work (Join-Path 'other' 'fd-9.9.9.tar.gz')
        New-Item -ItemType Directory -Path (Split-Path $otherArchive -Parent) | Out-Null
        & $tar -czf $otherArchive -C (Join-Path $work 'source') 'fd-9.9.9/LICENSE-MIT' | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "tar could not build $otherArchive." }
        $manifestBefore = Get-Content -LiteralPath $manifestPath -Raw
        $completeBefore = Get-Content -LiteralPath (Join-Path $versionFolder '.complete') -Raw
        $threw = $false
        try { & $PSCommandPath -Upstream fd -Version v9.9.9 -ArchivePath $otherArchive -CacheRoot $cache -BaselinesDirectory $baselines | Out-Null } catch { $threw = $_.Exception.Message -match $hash }
        $unchanged = ((Get-Content -LiteralPath $manifestPath -Raw) -eq $manifestBefore) -and
            ((Get-Content -LiteralPath (Join-Path $versionFolder '.complete') -Raw) -eq $completeBefore) -and
            (Test-Path -LiteralPath $sentinel)
        Report ($threw -and $unchanged) 'an archive whose hash differs from the manifest throws and changes nothing'

        if (Test-OnWindows) {
            # An mtree listing makes an archive with a link without needing the right to create one.
            $spec = Join-Path $work 'link.mtree'
            Write-Utf8File $spec "#mtree`nfd-9.9.9 type=dir`nfd-9.9.9/LICENSE-MIT type=file content=source/fd-9.9.9/LICENSE-MIT`nfd-9.9.9/Formula type=link link=doc`n"
            $linkArchive = Join-Path $work 'link.tar.gz'
            Push-Location $work
            try { & $tar -czf $linkArchive '@link.mtree' | Out-Null } finally { Pop-Location }
            if ($LASTEXITCODE -ne 0) { throw "tar could not build $linkArchive." }
            $linkCache = Join-Path $work 'link-cache'
            & $PSCommandPath -Upstream fd -Version v9.9.9 -ArchivePath $linkArchive -CacheRoot $linkCache -BaselinesDirectory (Join-Path $work 'link-baselines') | Out-Null
            $linkFolder = Join-Path $linkCache (Join-Path 'fd' 'v9.9.9')
            Report ((Test-Path -LiteralPath (Join-Path $linkFolder 'LICENSE-MIT')) -and -not (Test-Path -LiteralPath (Join-Path $linkFolder 'Formula'))) 'on Windows an archive''s symbolic link is left out and its files are extracted'
        }

        $threw = $false
        try { & $PSCommandPath -Version 'v0.0.0-none' -ArchivePath $archive -CacheRoot $cache -BaselinesDirectory $baselines | Out-Null } catch { $threw = $_.Exception.Message -match 'Upstream' }
        Report $threw 'a -Version no upstream pins, without -Upstream, is refused'
        $threw = $false
        try { & $PSCommandPath -Upstream nosuch -ArchivePath $archive -CacheRoot $cache -BaselinesDirectory $baselines | Out-Null } catch { $threw = $true }
        Report $threw 'an upstream UpstreamVersions.json does not pin is refused'
    }
    finally {
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($script:selfTestFailed) { exit 1 }
    exit 0
}

if ($SelfTest) { Invoke-SelfTest }

. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')
Set-StrictMode -Off
$upstreams = @(Get-GapUpstreams)
if ($Upstream) {
    $chosen = Get-GapUpstream -Name $Upstream -Upstreams $upstreams
}
else {
    if (-not $Version) { throw 'Pass -Upstream (fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit, jq or Miller), or a -Version exactly one upstream pins.' }
    $pinnedBy = @($upstreams | Where-Object { $_.Version -ceq $Version })
    if ($pinnedBy.Count -ne 1) { throw "No -Upstream given and $($pinnedBy.Count) upstreams pin '$Version'; pass -Upstream." }
    $chosen = $pinnedBy[0]
}
# The self-test fakes fd's version; a real run takes the pinned one.
if ([string]::IsNullOrEmpty($Version)) { $Version = $chosen.Version }
if ($Version -notmatch '^[A-Za-z0-9._-]+$') { throw "Version '$Version' is not a tag name." }
if ([string]::IsNullOrEmpty($CacheRoot)) { $CacheRoot = Get-DefaultCacheRoot }

$key = $chosen.Key
$manifestPath = Join-Path $BaselinesDirectory "$key-$Version.json"
$versionFolder = Join-Path $CacheRoot (Join-Path $key $Version)
$completePath = Join-Path $versionFolder '.complete'
$url = "https://github.com/$($chosen.Owner)/$($chosen.Name)/archive/refs/tags/$Version.tar.gz"

$pinned = $null
if (Test-Path -LiteralPath $manifestPath) {
    $pinned = (Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json).sha256
}

if ($pinned -and -not $ArchivePath -and -not $SaveArchiveTo -and (Test-Path -LiteralPath $completePath) -and
    (Get-Content -LiteralPath $completePath -Raw).Trim() -eq $pinned) {
    Write-Output (Resolve-Path -LiteralPath $versionFolder).Path
    return
}

$work = Join-Path ([System.IO.Path]::GetTempPath()) ("gap-release-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    if ($ArchivePath) {
        $archive = (Resolve-Path -LiteralPath $ArchivePath).Path
        $source = $archive
    }
    else {
        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor [System.Net.SecurityProtocolType]::Tls12
        $archive = Join-Path $work "$key-$Version.tar.gz"
        try { Invoke-WebRequest -Uri $url -OutFile $archive -UseBasicParsing }
        catch { throw "Could not download ${url}: $($_.Exception.Message)" }
        $source = $url
    }

    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($pinned -and $pinned -ne $hash) {
        throw "SHA-256 mismatch for $key ${Version}: $manifestPath pins $pinned but $source hashes to $hash. The cache is untouched."
    }
    if ($SaveArchiveTo) {
        $savePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($SaveArchiveTo)
        $saveFolder = Split-Path -Parent $savePath
        if (-not (Test-Path -LiteralPath $saveFolder)) { New-Item -ItemType Directory -Path $saveFolder -Force | Out-Null }
        Copy-Item -LiteralPath $archive -Destination $savePath -Force
    }

    if ($pinned -and (Test-Path -LiteralPath $completePath) -and (Get-Content -LiteralPath $completePath -Raw).Trim() -eq $pinned) {
        Write-Output (Resolve-Path -LiteralPath $versionFolder).Path
        return
    }

    if (-not $pinned) {
        if (-not (Test-Path -LiteralPath $BaselinesDirectory)) { New-Item -ItemType Directory -Path $BaselinesDirectory | Out-Null }
        $manifest = "{`n" +
            "  `"upstream`": `"$key`",`n" +
            "  `"version`": `"$Version`",`n" +
            "  `"url`": `"$url`",`n" +
            "  `"sha256`": `"$hash`",`n" +
            "  `"fetched`": `"$((Get-Date).ToString('yyyy-MM-dd'))`"`n" +
            "}`n"
        Write-Utf8File $manifestPath $manifest
    }

    if (Test-Path -LiteralPath $versionFolder) { Remove-Item -LiteralPath $versionFolder -Recurse -Force }
    New-Item -ItemType Directory -Path $versionFolder -Force | Out-Null
    $tar = Get-TarPath
    $exclusions = @(Get-LinkExclusions $tar $archive)
    & $tar -xzf $archive -C $versionFolder --strip-components 1 @exclusions | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "tar could not extract $archive." }
    Write-Utf8File $completePath $hash
    Write-Output (Resolve-Path -LiteralPath $versionFolder).Path
}
finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
