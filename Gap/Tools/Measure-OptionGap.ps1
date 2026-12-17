<#
.SYNOPSIS
    Builds each upstream's option inventory from its pinned release's documents and
    measures every option on the snip subcommand that ports it against the pinned
    reference binary.

.DESCRIPTION
    Area options. Every subcommand takes its upstream's own options (ADR-0002), so every
    option the pinned release documents is an item.

    Inventory: Gap/Tools/GapUpstreams.json names, per upstream, the documents in the release
    source tree that list its options and the pattern that finds them (fd's doc/fd.1,
    ripgrep's flags/defs.rs, jq's manual.yml, csvkit's docs/scripts/<tool>.rst, ...). One
    item per option per program, keyed options:<upstream>:<option> (csvkit:
    options:csvkit:<tool>:<option>). The inventory is written to
    <InventoryDirectory>/<upstream>/<version>/options.json. A documents pattern finds
    everything that looks like an option, prose included; an item that is not an option is
    excluded through Gap/Baselines/exclusions.json, which Measure-GapAreas.ps1 applies.

    Probing: "<program> <option>" and "snip <command> <option>" run through
    Invoke-GapProbe, with empty standard input, in a fresh empty folder. An item is match
    when the exit code and the stderr text (line endings normalised, trailing white space
    trimmed) are equal, and gap otherwise, with both answers in expected and actual. With no
    reference of the pinned version the item falls back to the documents: gap when snip's
    stderr says the option is unknown or the command is not yet ported, match otherwise, and
    the measurement records referenceFallback "docs" and the upstreams that fell back.

    ASCII only; runs under Windows PowerShell 5.1 and PowerShell 7. -InventoryOnly runs no
    binary.
.PARAMETER Upstream
    The upstreams to measure (UpstreamVersions.json keys, comma lists allowed). Default: all.
.PARAMETER UpstreamRoot
    The extracted release folder to read, instead of Get-UpstreamRelease.ps1's; only with
    one -Upstream.
.PARAMETER Version
    The release measured against instead of the pinned one; only with one -Upstream.
.PARAMETER CacheRoot
    Passed to Get-UpstreamRelease.ps1.
.PARAMETER Candidate
    The Snip.Console binary to measure. Default: Get-GapCandidateSnip.
.PARAMETER OutFile
    Where to write the measurement. Default: standard output.
.PARAMETER InventoryOnly
    Write only the inventories and probe nothing.
.PARAMETER ProbeResults
    A JSON file of canned answers used instead of running any binary: { "references":
    { "<upstream>": <version line or null> }, "answers": { "<program> <option>": {
    "reference": { "exitCode", "stderr" }, "candidate": { ... } } } }.
.PARAMETER InventoryDirectory
    The folder the inventories are written under. Default: Gap/Upstream.
.PARAMETER SelfTest
    Runs the inventory and measurement against Gap/Tools/Fixtures/options with canned
    probe results, prints a PASS or FAIL line per check and exits 1 on any FAIL.
.EXAMPLE
    Gap/Tools/Measure-OptionGap.ps1 -Upstream fd -OutFile $env:TEMP\options.json
#>
[CmdletBinding()]
param(
    [string[]] $Upstream,
    [string] $UpstreamRoot,
    [string] $Version,
    [string] $CacheRoot,
    [string] $Candidate,
    [string] $OutFile,
    [switch] $InventoryOnly,
    [string] $ProbeResults,
    [string] $InventoryDirectory,
    [switch] $SelfTest
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:OptionToolsDirectory = $PSScriptRoot
$script:RunSelfTest = $SelfTest.IsPresent
. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')

$script:UnknownOptionPattern = '(?i)not yet ported|unknown (option|argument|flag)|unrecognized (option|argument)|unexpected argument|invalid option|no such option'

function Measure-OptionItem($Item, [string] $ProgramName, [string] $Command, $Answer, [bool] $HasReference) {
    $actual = Format-GapAnswer $Answer.candidate
    if ($HasReference) {
        $expected = Format-GapAnswer $Answer.reference
        $state = if ($expected -ceq $actual) { 'match' } else { 'gap' }
    }
    else {
        $expected = 'docs: a known option'
        $state = if ([string] $Answer.candidate.stderr -match $script:UnknownOptionPattern) { 'gap' } else { 'match' }
    }
    return [pscustomobject] [ordered] @{ key = $Item.key; state = $state; reason = $null; expected = $expected; actual = $actual; evidence = "$ProgramName $($Item.name) / snip $Command $($Item.name)"; introducedIn = $null }
}

function Measure-OptionGap {
    param([object[]] $Upstreams, [hashtable] $Inventories, [string] $CandidatePath, [string] $ProbeResultsPath, [string] $CandidateCommit, [hashtable] $Versions)
    $canned = $null
    if ($ProbeResultsPath) { $canned = Get-Content -LiteralPath $ProbeResultsPath -Raw | ConvertFrom-Json }
    else { $CandidatePath = Get-GapCandidateSnip -Path $CandidatePath }
    $items = New-Object 'System.Collections.Generic.SortedDictionary[string,object]' ([System.StringComparer]::Ordinal)
    $references = [ordered] @{}
    $fellBack = New-Object System.Collections.Generic.List[string]
    $targets = [ordered] @{}
    foreach ($upstream in $Upstreams) {
        $version = if ($Versions.ContainsKey($upstream.Key)) { $Versions[$upstream.Key] } else { $upstream.Version }
        $targets[$upstream.Key] = $version
        foreach ($program in @($upstream.Profile.programs)) {
            $referenceLine = $null
            if ($null -ne $canned) { $referenceLine = $canned.references.($upstream.Key) }
            else {
                $reference = Get-GapReference -Upstream $upstream -Program $program -TargetVersion $version
                if ($null -ne $reference -and $reference.Matches) { $referenceLine = $reference.VersionLine }
            }
            $hasReference = $null -ne $referenceLine
            if ($hasReference) { $references[$upstream.Key] = $referenceLine } elseif (-not $fellBack.Contains($upstream.Key)) { $fellBack.Add($upstream.Key) }
            $command = @($program.candidate) -join ' '
            foreach ($item in @($Inventories[$upstream.Key] | Where-Object { $_.program -ceq $program.name })) {
                if ($null -ne $canned) {
                    $answer = $canned.answers.("$($program.name) $($item.name)")
                    if ($null -eq $answer) { throw "No canned probe result for: $($program.name) $($item.name)" }
                }
                else {
                    $run = Invoke-GapProbe -Upstream $upstream -Program $program -Arguments @($item.name) -CandidatePath $CandidatePath -TargetVersion $version -TimeoutSeconds 10
                    $toAnswer = { param($r) if ($null -eq $r) { $null } else { [pscustomobject] @{ exitCode = $r.ExitCode; stderr = $r.Stderr } } }
                    $answer = [pscustomobject] @{ reference = (& $toAnswer $run.Reference); candidate = (& $toAnswer $run.Candidate) }
                }
                $items[$item.key] = Measure-OptionItem $item $program.name $command $answer $hasReference
            }
        }
    }
    $list = @($items.Values)
    $matched = @($references.Values)
    $measurement = [ordered] @{
        area = 'options'; targets = $targets; targetVersion = ((@($targets.Keys | ForEach-Object { "$_ $($targets[$_])" })) -join ', ')
        candidateCommit = $CandidateCommit; platform = (Get-GapPlatform); references = $references
        reference = $(if ($matched.Count) { $matched -join '; ' } else { $null })
    }
    if ($fellBack.Count) { $measurement.referenceFallback = 'docs'; $measurement.fallbackUpstreams = $fellBack.ToArray() }
    $measurement.measuredAt = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    $measurement.items = $list
    $measurement.counts = Get-GapCounts $list
    return [pscustomobject] $measurement
}

function Invoke-OptionGapSelfTest {
    $fixtures = Join-Path $script:OptionToolsDirectory 'Fixtures/options'
    $lines = New-Object System.Collections.Generic.List[string]
    $report = { param([string] $Name, [bool] $Passed, [string] $Detail) if ($Passed) { $lines.Add("PASS $Name") } else { $lines.Add("FAIL $Name ($Detail)") } }
    $fd = Get-GapUpstream -Name 'fd'
    $inventory = @(Get-GapOptionInventory -Upstream $fd -Root (Join-Path $fixtures 'release-fd'))
    $names = @($inventory | ForEach-Object { $_.key }) -join ','
    & $report 'the inventory holds one item per documented option, keyed options:<upstream>:<option>' ($names -ceq 'options:fd:--hidden,options:fd:--max-depth,options:fd:--no-hidden') $names

    $measured = Measure-OptionGap @($fd) @{ fd = $inventory } 'unused' (Join-Path $fixtures 'probe-results.json') '0000000000000000000000000000000000000000' @{}
    $byKey = @{}; foreach ($i in $measured.items) { $byKey[$i.key] = $i }
    & $report 'equal answers give match' ($byKey['options:fd:--hidden'].state -ceq 'match') $byKey['options:fd:--hidden'].state
    $depth = $byKey['options:fd:--max-depth']
    & $report 'a different exit code gives gap with both answers recorded' ($depth.state -ceq 'gap' -and $depth.expected -like 'exit 2: error: a value is required*' -and $depth.actual -ceq 'exit 0' -and $depth.evidence -ceq 'fd --max-depth / snip find --max-depth') "$($depth.expected) / $($depth.actual) / $($depth.evidence)"
    $hasFallback = @($measured.PSObject.Properties.Name) -contains 'referenceFallback'
    & $report 'a matching reference is recorded per upstream and no referenceFallback is written' ($measured.references.fd -ceq 'fd 9.9.9' -and $measured.reference -ceq 'fd 9.9.9' -and -not $hasFallback -and $measured.targets.fd -ceq $fd.Version) $measured.reference

    $docs = Measure-OptionGap @($fd) @{ fd = $inventory } 'unused' (Join-Path $fixtures 'probe-results-docs.json') '0000000000000000000000000000000000000000' @{}
    $docsByKey = @{}; foreach ($i in $docs.items) { $docsByKey[$i.key] = $i }
    $docsOk = $null -eq $docs.reference -and $docs.referenceFallback -ceq 'docs' -and (@($docs.fallbackUpstreams) -join ',') -ceq 'fd' -and $docsByKey['options:fd:--max-depth'].state -ceq 'gap' -and $docsByKey['options:fd:--hidden'].state -ceq 'match'
    & $report 'the docs fallback marks a not-yet-ported or unknown-option answer as gap' $docsOk ($docs | ConvertTo-Json -Depth 6 -Compress)

    # Live path with an explicit candidate: the stand-in must be the binary that runs.
    $echo = Join-Path $script:OptionToolsDirectory 'Fixtures/probe/Write-ProbeEcho.ps1'
    $savedFd = $env:SNIP_UPSTREAM_FD
    try {
        $env:SNIP_UPSTREAM_FD = $echo
        $live = Measure-OptionGap @($fd) @{ fd = $inventory } $echo $null '0000000000000000000000000000000000000000' @{ fd = 'v0.0.1' }
    } finally { $env:SNIP_UPSTREAM_FD = $savedFd }
    $liveExit = @($live.items | Where-Object { $_.actual -like 'exit 7*' })
    & $report 'an explicit -Candidate and the matching reference both run, and equal exit codes and stderr match' ($liveExit.Count -eq 3 -and @($live.items | Where-Object { $_.state -eq 'match' -and $_.expected -ceq 'exit 7' }).Count -eq 3 -and $live.references.fd -ceq 'probe-echo 0.0.1') (($live.items | Select-Object -First 1 | ConvertTo-Json -Compress -Depth 4))

    $c = $measured.counts
    & $report 'counts.x is match and counts.y is match + gap + unmeasured' ($c.match -eq 1 -and $c.gap -eq 2 -and $c.x -eq 1 -and $c.y -eq 3 -and $c.excluded -eq 0) ($c | ConvertTo-Json -Compress)
    return $lines
}

if ($script:RunSelfTest) {
    $lines = @(Invoke-OptionGapSelfTest)
    $lines | ForEach-Object { Write-Output $_ }
    if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -gt 0) { exit 1 }
    exit 0
}

$selected = @(Select-GapUpstreams -Names $Upstream)
if (($UpstreamRoot -or $Version) -and $selected.Count -ne 1) { throw '-UpstreamRoot and -Version need exactly one -Upstream.' }
if (-not $InventoryDirectory) { $InventoryDirectory = Join-Path (Split-Path $script:OptionToolsDirectory -Parent) 'Upstream' }
$inventories = @{}
$versions = @{}
foreach ($entry in $selected) {
    $entryVersion = if ($Version) { $Version } else { $entry.Version }
    $versions[$entry.Key] = $entryVersion
    $root = if ($UpstreamRoot) { $UpstreamRoot } else { Get-GapRelease -Upstream $entry -Version $entryVersion -CacheRoot $CacheRoot }
    $inventories[$entry.Key] = @(Get-GapOptionInventory -Upstream $entry -Root $root)
    Write-GapJsonFile (Join-Path $InventoryDirectory "$($entry.Key)/$entryVersion/options.json") ([ordered] @{ area = 'options'; upstream = $entry.Key; version = $entryVersion; sources = @($entry.Profile.optionDocuments); items = $inventories[$entry.Key] })
}
if ($InventoryOnly) { exit 0 }
$measurement = Measure-OptionGap $selected $inventories $Candidate $ProbeResults (Get-GapCandidateCommit $Candidate) $versions
if ($OutFile) { Write-GapJsonFile $OutFile $measurement } else { $measurement | ConvertTo-Json -Depth 10 }
