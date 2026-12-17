<#
.SYNOPSIS
    Diffs the option and environment inventories of two releases of one upstream into a
    release diff.

.DESCRIPTION
    The baseline moves with upstream: when an upstream publishes a release newer than the
    one UpstreamVersions.json pins, the weekly release watch (.github/workflows/
    gap-release-watch.yml) runs this script for it, and Write-GapFindings.ps1 -ReleaseDiff
    turns the diff into scope newest findings.

    Inventories are built by GapProbeFunctions.ps1's Get-GapOptionInventory and
    Get-GapEnvironmentInventory from each release's source tree (Get-UpstreamRelease.ps1),
    and written to <UpstreamDirectory>/<upstream>/<version>/options.json and
    environment.json. Exit codes and behaviour are measured against cases, not documents,
    so a release does not change their inventory.

    Rules.
    1. An item key in To but not in From is added; in From but not in To is removed.
       Inventory items carry nothing but their name, so nothing is ever changed.
    2. The diff, { upstream, fromVersion, toVersion, items }, lists the items sorted by key
       (ordinal), each { key, change, before, after }. The script prints one line per area:
           <area>: added <n>, removed <n>
       then "Wrote <OutFile>".
    3. -From and -To may be the version number alone (10.6.0); the pinned tag's prefix
       (v for fd, jq- for jq) is put in front of it to name the tag.

    JSON is written as UTF-8 without a byte order mark. ASCII only; no Windows-only API: the
    release watch runs it under pwsh on ubuntu-latest.

.PARAMETER Upstream
    The UpstreamVersions.json key. Required unless -SelfTest.

.PARAMETER From
    The older release. Default: the pinned version.

.PARAMETER To
    The newer release. Required unless -SelfTest.

.PARAMETER UpstreamDirectory
    The folder the inventories are written under. Default: Gap/Upstream.

.PARAMETER OutFile
    Where to write the release diff. Default: release-<upstream>-<To>.json in the current folder.

.PARAMETER FromRoot
    An extracted From release to read instead of fetching one. For self-tests.

.PARAMETER ToRoot
    An extracted To release to read instead of fetching one. For self-tests.

.PARAMETER CacheRoot
    Passed to Get-UpstreamRelease.ps1 -CacheRoot.

.PARAMETER SelfTest
    Diffs two fake fd releases built in a temporary folder, with no network, feeds the diff
    to Write-GapFindings.ps1 -ReleaseDiff in a temporary findings folder, prints a PASS or
    FAIL line per check, and exits 1 on any FAIL.

.EXAMPLE
    pwsh -File Gap/Tools/Compare-UpstreamReleases.ps1 -Upstream fd -To 10.6.0 -OutFile release-fd-10.6.0.json
#>
[CmdletBinding()]
param(
    [string] $Upstream,
    [string] $From,
    [string] $To,
    [string] $UpstreamDirectory,
    [string] $OutFile,
    [string] $FromRoot,
    [string] $ToRoot,
    [string] $CacheRoot,
    [switch] $SelfTest
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')
Set-StrictMode -Off
if ([string]::IsNullOrEmpty($UpstreamDirectory)) { $UpstreamDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'Upstream' }

function ConvertTo-UpstreamTag {
    # 10.6.0 becomes v10.6.0 for fd (pinned v10.5.2) and jq-10.6.0 for jq (pinned jq-1.8.2);
    # a value that already has the pinned prefix, or any prefix, is kept.
    param($Entry, [string] $Version)
    if ($Version -notmatch '^\d') { return $Version }
    $pinned = [string] $Entry.Version
    $number = Get-GapVersionNumber $pinned
    $prefix = $pinned.Substring(0, [Math]::Max(0, $pinned.IndexOf($number)))
    return $prefix + $Version
}

function Compare-Inventory {
    param([object[]] $Older, [object[]] $Newer)
    $before = @{}; foreach ($item in $Older) { $before[$item.key] = $item }
    $after = @{}; foreach ($item in $Newer) { $after[$item.key] = $item }
    $keys = New-Object 'System.Collections.Generic.SortedSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($key in @($before.Keys) + @($after.Keys)) { [void] $keys.Add($key) }
    $changes = New-Object System.Collections.Generic.List[object]
    foreach ($key in $keys) {
        if (-not $before.ContainsKey($key)) { $changes.Add([ordered] @{ key = $key; change = 'added'; before = $null; after = $after[$key] }) }
        elseif (-not $after.ContainsKey($key)) { $changes.Add([ordered] @{ key = $key; change = 'removed'; before = $before[$key]; after = $null }) }
    }
    return $changes.ToArray()
}

function Invoke-CompareUpstreamReleases {
    if (-not $Upstream -or -not $To) { throw 'Pass -Upstream and -To, or -SelfTest.' }
    $entry = Get-GapUpstream -Name $Upstream
    $fromTag = if ($From) { ConvertTo-UpstreamTag $entry $From } else { $entry.Version }
    $toTag = ConvertTo-UpstreamTag $entry $To
    $olderRoot = if ($FromRoot) { $FromRoot } else { Get-GapRelease -Upstream $entry -Version $fromTag -CacheRoot $CacheRoot }
    $newerRoot = if ($ToRoot) { $ToRoot } else { Get-GapRelease -Upstream $entry -Version $toTag -CacheRoot $CacheRoot }
    $all = New-Object System.Collections.Generic.List[object]
    foreach ($area in 'options', 'environment') {
        $read = if ($area -eq 'options') { 'Get-GapOptionInventory' } else { 'Get-GapEnvironmentInventory' }
        $older = @(& $read -Upstream $entry -Root $olderRoot)
        $newer = @(& $read -Upstream $entry -Root $newerRoot)
        foreach ($pair in @(@($fromTag, $older), @($toTag, $newer))) {
            Write-GapJsonFile (Join-Path $UpstreamDirectory "$($entry.Key)/$($pair[0])/$area.json") ([ordered] @{ area = $area; upstream = $entry.Key; version = $pair[0]; items = @($pair[1]) })
        }
        $changes = @(Compare-Inventory $older $newer)
        Write-Output ("{0}: added {1}, removed {2}" -f $area, @($changes | Where-Object { $_.change -eq 'added' }).Count, @($changes | Where-Object { $_.change -eq 'removed' }).Count)
        foreach ($change in $changes) { $all.Add($change) }
    }
    $out = $OutFile
    if ([string]::IsNullOrEmpty($out)) { $out = "release-$($entry.Key)-$To.json" }
    $byKey = New-Object 'System.Collections.Generic.SortedDictionary[string,object]' ([System.StringComparer]::Ordinal)
    foreach ($change in $all) { $byKey[[string] $change.key] = $change }
    $sorted = @($byKey.Values)
    Write-GapJsonFile $out ([ordered] @{ upstream = $entry.Key; fromVersion = $fromTag; toVersion = $toTag; items = $sorted })
    Write-Output "Wrote $out"
}

function Invoke-SelfTest {
    $failed = $false
    $report = { param([string] $Name, [bool] $Passed, [string] $Detail) if ($Passed) { Write-Output "PASS $Name" } else { Write-Output "FAIL $Name - $Detail"; $script:SelfTestFailed = $true } }
    $script:SelfTestFailed = $false
    $work = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-compare-selftest-' + [guid]::NewGuid().ToString('N'))
    try {
        foreach ($release in @(@('old', ".B \-\-hidden`n.B \-\-max\-depth`n.B NO_COLOR`n"), @('new', ".B \-\-hidden`n.B \-\-format`n.B NO_COLOR and LS_COLORS`n"))) {
            New-Item -ItemType Directory -Force -Path (Join-Path $work "$($release[0])/doc") | Out-Null
            [System.IO.File]::WriteAllText((Join-Path $work "$($release[0])/doc/fd.1"), $release[1])
        }
        $fd = Get-GapUpstream -Name 'fd'
        $diffPath = Join-Path $work 'release-fd-10.99.0.json'
        $printed = @(& $PSCommandPath -Upstream fd -To 10.99.0 -FromRoot (Join-Path $work 'old') -ToRoot (Join-Path $work 'new') -UpstreamDirectory (Join-Path $work 'upstream') -OutFile $diffPath)
        $diff = Get-Content -LiteralPath $diffPath -Raw | ConvertFrom-Json
        $byKey = @{}; foreach ($item in $diff.items) { $byKey[$item.key] = $item }
        & $report 'the To number takes the pinned tag''s prefix, and From defaults to the pinned tag' ($diff.toVersion -ceq 'v10.99.0' -and $diff.fromVersion -ceq $fd.Version -and $diff.upstream -ceq 'fd') "$($diff.fromVersion) -> $($diff.toVersion)"
        & $report 'an option only in the newer release is added, with before null' ($byKey['options:fd:--format'].change -ceq 'added' -and $null -eq $byKey['options:fd:--format'].before) ''
        & $report 'an option only in the older release is removed, with after null' ($byKey['options:fd:--max-depth'].change -ceq 'removed' -and $null -eq $byKey['options:fd:--max-depth'].after) ''
        & $report 'an environment variable only in the newer release is added' ($byKey['environment:fd:LS_COLORS'].change -ceq 'added' -and -not $byKey.ContainsKey('options:fd:--hidden') -and -not $byKey.ContainsKey('environment:fd:NO_COLOR')) ''
        & $report 'items are sorted by key and the summary lines name each area' ((@($diff.items | ForEach-Object { $_.key }) -join ',') -ceq 'environment:fd:LS_COLORS,options:fd:--format,options:fd:--max-depth' -and $printed[0] -ceq 'options: added 1, removed 1' -and $printed[1] -ceq 'environment: added 1, removed 0') ($printed -join ' | ')
        & $report 'both releases'' inventories are written under <upstream>/<version>' ((Test-Path (Join-Path $work 'upstream/fd/v10.99.0/options.json')) -and (Test-Path (Join-Path $work "upstream/fd/$($fd.Version)/environment.json"))) ''

        $findings = Join-Path $work 'findings'
        $run = Join-Path $work 'run'
        New-Item -ItemType Directory -Force -Path $findings, $run | Out-Null
        & (Join-Path $PSScriptRoot 'Write-GapFindings.ps1') -RunDirectory $run -Stamp '2026-12-16_1200' -FindingsDirectory $findings -ReleaseDiff $diffPath | Out-Null
        $filed = @(Get-ChildItem -LiteralPath $findings -Filter 'GF-*.md' | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) })
        $options = @($filed | Where-Object { $_ -match '(?m)^key: options:fd:newest$' })
        & $report 'Write-GapFindings files one scope newest finding per area of the upstream, introduced in "<upstream> <tag>"' ($filed.Count -eq 2 -and $options.Count -eq 1 -and $options[0] -match '(?m)^introduced-in: fd v10\.99\.0$' -and $options[0] -match '(?m)^severity: High$') ($filed -join "`n----`n")
    }
    finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
    if ($script:SelfTestFailed) { exit 1 }
    exit 0
}

if ($SelfTest) { Invoke-SelfTest }
Invoke-CompareUpstreamReleases
