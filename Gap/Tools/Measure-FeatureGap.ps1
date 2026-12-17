<#
.SYNOPSIS
    Measures each upstream's feature coverage: jq's builtins, Miller's verbs and functions,
    bat's languages and themes, ripgrep's file types and csvkit's tools.

.DESCRIPTION
    Area features. GapUpstreams.json gives each upstream its featureListings:

      * A listing: arguments that make the pinned reference print its features one per line
        (jq -n -r 'builtins[]', mlr help list-verbs, bat --list-languages, rg --type-list),
        and a pattern whose group 1 is the feature on a line. The reference's listing is the
        inventory: one item per feature, features:<upstream>:<listing>:<feature>. The same
        arguments run on the snip subcommand; an item is match when snip's listing names
        the feature too, and gap otherwise.
      * programs: true: the upstream's programs are its features (csvkit's tools),
        features:<upstream>:programs:<program>. "<program> --help" runs on both; match when
        the exit codes are equal.

    With no reference of the pinned version there is no inventory to read: a listing is one
    item, features:<upstream>:<listing>, unmeasured with reason no-reference; a program is
    measured from snip alone, gap when it answers not yet ported or exits non-zero.

    Upstreams with no listing (fd, fzf, duff, gdu, eza) contribute no item; their features
    are their options, measured by Measure-OptionGap.ps1.

.PARAMETER Upstream
    The upstreams to measure (UpstreamVersions.json keys, comma lists allowed). Default: all.
.PARAMETER Candidate
    The Snip.Console binary. Default: Get-GapCandidateSnip.
.PARAMETER OutFile
    Where to write the measurement. Default: standard output.
.PARAMETER Version
    The release measured against instead of the pinned one; only with one -Upstream.
.PARAMETER ProbeResults
    Canned answers used instead of running any binary: { "references": { "<upstream>":
    <version line or null> }, "runs": { "<upstream>:<listing>[:<program>]": { "reference":
    { "exitCode", "stdout" }, "candidate": { ... } } } }.
.PARAMETER SelfTest
    Measures canned answers in Gap/Tools/Fixtures/features, prints a PASS or FAIL line per
    check and exits 1 on any FAIL.
.EXAMPLE
    Gap/Tools/Measure-FeatureGap.ps1 -Upstream jq,Miller -OutFile $env:TEMP\features.json
#>
[CmdletBinding()]
param(
    [string[]] $Upstream,
    [string] $Candidate,
    [string] $OutFile,
    [string] $Version,
    [string] $ProbeResults,
    [switch] $SelfTest
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:FeatureToolsDirectory = $PSScriptRoot
. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')

function Get-ListedFeatures([string] $Text, [string] $Pattern) {
    $set = New-Object 'System.Collections.Generic.SortedSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($line in ([string] $Text -split "`r?`n")) {
        $match = [regex]::Match($line, $Pattern)
        if ($match.Success -and $match.Groups[1].Value.Trim()) { [void] $set.Add($match.Groups[1].Value.Trim()) }
    }
    return @($set)
}

function New-FeatureItem([string] $Key, [string] $State, [string] $Reason, $Expected, $Actual, [string] $Evidence) {
    return [pscustomobject] [ordered] @{ key = $Key; state = $State; reason = $(if ($Reason) { $Reason } else { $null }); expected = $Expected; actual = $Actual; evidence = $Evidence; introducedIn = $null }
}

function Measure-FeatureGap {
    param([object[]] $Upstreams, [string] $CandidatePath, [string] $ProbeResultsPath, [string] $Commit, [hashtable] $Versions)
    $canned = $null
    if ($ProbeResultsPath) { $canned = Get-Content -LiteralPath $ProbeResultsPath -Raw | ConvertFrom-Json }
    else { $CandidatePath = Get-GapCandidateSnip -Path $CandidatePath }
    $items = New-Object 'System.Collections.Generic.SortedDictionary[string,object]' ([System.StringComparer]::Ordinal)
    $references = [ordered] @{}
    $fellBack = New-Object System.Collections.Generic.List[string]
    $targets = [ordered] @{}
    $toAnswer = { param($r) if ($null -eq $r) { $null } else { [pscustomobject] @{ exitCode = $r.ExitCode; stdout = [System.Text.Encoding]::UTF8.GetString($r.Stdout) } } }
    foreach ($entry in $Upstreams) {
        $version = if ($Versions.ContainsKey($entry.Key)) { $Versions[$entry.Key] } else { $entry.Version }
        $targets[$entry.Key] = $version
        foreach ($listing in @($entry.Profile.featureListings)) {
            $isPrograms = $listing.PSObject.Properties['programs'] -and $listing.programs
            $programs = if ($isPrograms) { @($entry.Profile.programs) } else { @(@($entry.Profile.programs)[0]) }
            foreach ($program in $programs) {
                $arguments = if ($isPrograms) { @('--help') } else { @($listing.arguments) }
                $runKey = if ($isPrograms) { "$($entry.Key):$($listing.name):$($program.name)" } else { "$($entry.Key):$($listing.name)" }
                if ($null -ne $canned) {
                    $answer = $canned.runs.$runKey
                    if ($null -eq $answer) { throw "No canned run for $runKey." }
                    $line = $canned.references.($entry.Key)
                    $run = [pscustomobject] @{ Reference = $(if ($null -eq $line) { $null } else { $answer.reference }); Candidate = $answer.candidate; ReferenceLine = $line }
                }
                else {
                    $probe = Invoke-GapProbe -Upstream $entry -Program $program -Arguments $arguments -CandidatePath $CandidatePath -TargetVersion $version -TimeoutSeconds 20
                    $run = [pscustomobject] @{ Reference = (& $toAnswer $probe.Reference); Candidate = (& $toAnswer $probe.Candidate); ReferenceLine = $probe.ReferenceLine }
                }
                if ($null -ne $run.ReferenceLine) { $references[$entry.Key] = $run.ReferenceLine } elseif (-not $fellBack.Contains($entry.Key)) { $fellBack.Add($entry.Key) }
                $evidence = "$($program.name) $($arguments -join ' ') / snip $(@($program.candidate) -join ' ') $($arguments -join ' ')"
                $candidateCode = if ($null -eq $run.Candidate.exitCode) { 'timeout' } else { [string] $run.Candidate.exitCode }
                if ($isPrograms) {
                    $key = "features:$($entry.Key):$($listing.name):$($program.name)"
                    if ($null -ne $run.Reference) {
                        $state = if ($run.Reference.exitCode -eq $run.Candidate.exitCode) { 'match' } else { 'gap' }
                        $items[$key] = New-FeatureItem $key $state $null "exit $($run.Reference.exitCode)" "exit $candidateCode" $evidence
                    }
                    else {
                        $state = if ($run.Candidate.exitCode -eq 0 -and [string] $run.Candidate.stdout -notmatch '(?i)not yet ported') { 'match' } else { 'gap' }
                        $items[$key] = New-FeatureItem $key $state $null 'exit 0' "exit $candidateCode" $evidence
                    }
                    continue
                }
                if ($null -eq $run.Reference) {
                    $key = "features:$($entry.Key):$($listing.name)"
                    $items[$key] = New-FeatureItem $key 'unmeasured' 'no-reference' $null $null "no reference of $($entry.Key) $version to list its $($listing.name)"
                    continue
                }
                $offered = @{}
                foreach ($name in Get-ListedFeatures $run.Candidate.stdout $listing.pattern) { $offered[$name] = $true }
                foreach ($name in Get-ListedFeatures $run.Reference.stdout $listing.pattern) {
                    $key = "features:$($entry.Key):$($listing.name):$name"
                    $state = if ($offered.ContainsKey($name)) { 'match' } else { 'gap' }
                    $items[$key] = New-FeatureItem $key $state $null 'listed' $(if ($offered.ContainsKey($name)) { 'listed' } else { "not listed (exit $candidateCode)" }) $evidence
                }
            }
        }
    }
    $list = @($items.Values)
    $matched = @($references.Values)
    $measurement = [ordered] @{
        area = 'features'; targets = $targets; targetVersion = ((@($targets.Keys | ForEach-Object { "$_ $($targets[$_])" })) -join ', ')
        candidateCommit = $Commit; platform = (Get-GapPlatform); references = $references
        reference = $(if ($matched.Count) { $matched -join '; ' } else { $null })
    }
    if ($fellBack.Count) { $measurement.referenceFallback = 'none'; $measurement.fallbackUpstreams = $fellBack.ToArray() }
    $measurement.measuredAt = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    $measurement.items = $list
    $measurement.counts = Get-GapCounts $list
    return [pscustomobject] $measurement
}

function Invoke-FeatureGapSelfTest {
    $fixtures = Join-Path $script:FeatureToolsDirectory 'Fixtures/features'
    $lines = New-Object System.Collections.Generic.List[string]
    $report = { param([string] $Name, [bool] $Passed, [string] $Detail) if ($Passed) { $lines.Add("PASS $Name") } else { $lines.Add("FAIL $Name ($Detail)") } }
    $jq = Get-GapUpstream -Name 'jq'
    $csvkit = Get-GapUpstream -Name 'csvkit'
    $fd = Get-GapUpstream -Name 'fd'
    $measured = Measure-FeatureGap @($jq, $fd) 'unused' (Join-Path $fixtures 'probe-results.json') '0' @{}
    $by = @{}; foreach ($item in $measured.items) { $by[$item.key] = $item }
    & $report 'each feature the reference lists is an item; one snip lists too is a match, one it does not is a gap' ($by['features:jq:builtins:length/0'].state -ceq 'match' -and $by['features:jq:builtins:splits/1'].state -ceq 'gap' -and @($measured.items).Count -eq 2) ((@($measured.items | ForEach-Object { "$($_.key)=$($_.state)" })) -join ', ')
    & $report 'an upstream with no listing contributes no item, and the reference is recorded' (@($measured.items | Where-Object { $_.key -like 'features:fd:*' }).Count -eq 0 -and $measured.references.jq -ceq 'jq-1.8.2') ''
    $none = Measure-FeatureGap @($jq) 'unused' (Join-Path $fixtures 'probe-results-none.json') '0' @{}
    & $report 'with no reference a listing is one unmeasured item' (@($none.items).Count -eq 1 -and @($none.items)[0].key -ceq 'features:jq:builtins' -and @($none.items)[0].reason -ceq 'no-reference') ''
    $programs = Measure-FeatureGap @($csvkit) 'unused' (Join-Path $fixtures 'probe-results.json') '0' @{}
    $p = @{}; foreach ($item in $programs.items) { $p[$item.key] = $item }
    & $report 'a program is a feature: equal --help exit codes match, a different one is a gap' ($p['features:csvkit:programs:csvcut'].state -ceq 'match' -and $p['features:csvkit:programs:csvjoin'].state -ceq 'gap' -and @($programs.items).Count -eq @($csvkit.Profile.programs).Count) ''
    $c = $measured.counts
    & $report 'counts follow X = match and Y = match + gap + unmeasured' ($c.x -eq 1 -and $c.y -eq 2) ($c | ConvertTo-Json -Compress)
    return $lines
}

if ($SelfTest) {
    $lines = @(Invoke-FeatureGapSelfTest)
    $lines | ForEach-Object { Write-Output $_ }
    if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -gt 0) { exit 1 }
    exit 0
}
$selected = @(Select-GapUpstreams -Names $Upstream)
if ($Version -and $selected.Count -ne 1) { throw '-Version needs exactly one -Upstream.' }
$versions = @{}
if ($Version) { $versions[$selected[0].Key] = $Version }
$measurement = Measure-FeatureGap $selected $Candidate $ProbeResults (Get-GapCandidateCommit $Candidate) $versions
if ($OutFile) { Write-GapJsonFile $OutFile $measurement } else { $measurement | ConvertTo-Json -Depth 10 }
