<#
.SYNOPSIS
    Runs each upstream's behaviour cases through the pinned reference binary and the snip
    subcommand that ports it, and writes the behaviour, exitcodes and environment areas.

.DESCRIPTION
    Areas behaviour, exitcodes and environment, measured from one run of the cases in
    Gap/Cases/<upstream>.json:

        { "upstream": "fd", "cases": [ {
            "name": "hidden-files",            a slug, unique in the file
            "program": "csvcut",               csvkit only: which program; default the first
            "arguments": [ "--hidden" ],       the upstream's arguments
            "files": { "a.txt": "x\n" },       written into a fresh folder the runs start in
            "stdin": "text",                   optional standard input
            "environment": { "NO_COLOR": "1" },  optional variables (null removes one)
            "timeoutSeconds": 20 } ] }         optional

    Each case runs "<program> <arguments>" and "snip <command> <arguments>" through
    Invoke-GapProbe, the fixture written afresh before each run.

    behaviour    one item per case, behaviour:<upstream>:<case> (csvkit:
                 behaviour:csvkit:<tool>:<case>). match when the exit code, the stdout bytes
                 and the stderr text are equal; gap otherwise; unmeasured (no-reference) when
                 there is no reference of the pinned version.
    exitcodes    one item per exit status the upstream documents (GapUpstreams.json
                 exitCodes) and per status any case made the reference exit with,
                 exitcodes:<upstream>:<code>. match when every case the reference exited
                 with that status gave the same status from snip; gap otherwise; unmeasured
                 (no-case) when no case made the reference exit with it.
    environment  one item per variable the release's documents name (Get-GapEnvironmentInventory),
                 environment:<upstream>:<NAME>. match when every case that sets the variable
                 is a behaviour match; gap otherwise; unmeasured (no-case) when no case sets it.

    Each measurement counts its unmeasured reasons in "reasons". Files are written as
    <OutDirectory>/behaviour.json, exitcodes.json and environment.json.

.PARAMETER Upstream
    The upstreams to measure (UpstreamVersions.json keys, comma lists allowed). Default: all.
.PARAMETER Candidate
    The Snip.Console binary. Default: Get-GapCandidateSnip.
.PARAMETER OutDirectory
    Where the three measurements are written. Required unless -SelfTest.
.PARAMETER CasesDirectory
    The folder holding <upstream>.json. Default: Gap/Cases.
.PARAMETER UpstreamRoot
    The extracted release to read the environment inventory from; only with one -Upstream.
.PARAMETER Version
    The release measured against instead of the pinned one; only with one -Upstream.
.PARAMETER CacheRoot
    Passed to Get-UpstreamRelease.ps1.
.PARAMETER ProbeResults
    Canned answers used instead of running any binary: { "references": { "<upstream>":
    <version line or null> }, "runs": { "<item key>": { "reference": { "exitCode",
    "stdout", "stderr" }, "candidate": { ... } } } }.
.PARAMETER SelfTest
    Measures Gap/Tools/Fixtures/behaviour with canned answers and with the probe stand-in,
    prints a PASS or FAIL line per check and exits 1 on any FAIL.
.EXAMPLE
    Gap/Tools/Measure-BehaviourGap.ps1 -Upstream fd,jq -OutDirectory $env:TEMP\gap
#>
[CmdletBinding()]
param(
    [string[]] $Upstream,
    [string] $Candidate,
    [string] $OutDirectory,
    [string] $CasesDirectory,
    [string] $UpstreamRoot,
    [string] $Version,
    [string] $CacheRoot,
    [string] $ProbeResults,
    [switch] $SelfTest
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:BehaviourToolsDirectory = $PSScriptRoot
. (Join-Path $PSScriptRoot 'GapProbeFunctions.ps1')

function Read-GapCases {
    # The cases of one upstream, [] when it has no case file yet.
    param($Entry, [string] $Directory)
    $path = Join-Path $Directory "$($Entry.Key).json"
    if (-not (Test-Path -LiteralPath $path)) { return @() }
    $file = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    $seen = @{}
    foreach ($case in @($file.cases)) {
        if (-not $case.name -or $case.name -notmatch '^[a-z0-9][a-z0-9-]*$') { throw "A case in $path needs a slug name; got '$($case.name)'." }
        if ($seen.ContainsKey($case.name)) { throw "The case name '$($case.name)' appears twice in $path." }
        $seen[$case.name] = $true
    }
    return @($file.cases)
}

function Get-CaseProperty($Case, [string] $Name) {
    if ($Case.PSObject.Properties[$Name]) { return $Case.$Name }
    return $null
}

function Format-RunAnswer($Answer) {
    if ($null -eq $Answer) { return $null }
    $code = if ($null -eq $Answer.exitCode) { 'timeout' } else { [string] $Answer.exitCode }
    $stdout = ([string] $Answer.stdout) -replace "`r", '\r' -replace "`n", '\n'
    if ($stdout.Length -gt 300) { $stdout = $stdout.Substring(0, 300) + "... ($($Answer.stdout.Length) characters)" }
    $stderr = ([string] $Answer.stderr) -replace "`r", '\r' -replace "`n", '\n'
    if ($stderr.Length -gt 300) { $stderr = $stderr.Substring(0, 300) + '...' }
    return "exit $code; stdout [$stdout]; stderr [$stderr]"
}

function Invoke-GapCase {
    param($Entry, $Program, $Case, [string] $CandidatePath, [string] $TargetVersion)
    $folder = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-case-' + [guid]::NewGuid().ToString('N'))
    $files = Get-CaseProperty $Case 'files'
    $write = {
        if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
        New-Item -ItemType Directory -Path $folder | Out-Null
        if ($null -ne $files) {
            foreach ($property in $files.PSObject.Properties) {
                $path = Join-Path $folder $property.Name
                $parent = Split-Path -Parent $path
                if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
                [System.IO.File]::WriteAllText($path, [string] $property.Value, (New-Object System.Text.UTF8Encoding($false)))
            }
        }
    }.GetNewClosure()
    $environment = @{}
    $caseEnvironment = Get-CaseProperty $Case 'environment'
    if ($null -ne $caseEnvironment) { foreach ($property in $caseEnvironment.PSObject.Properties) { $environment[$property.Name] = $property.Value } }
    $stdin = Get-CaseProperty $Case 'stdin'
    $stdinBytes = if ($null -ne $stdin) { [System.Text.Encoding]::UTF8.GetBytes([string] $stdin) } else { $null }
    $timeout = Get-CaseProperty $Case 'timeoutSeconds'
    if (-not $timeout) { $timeout = 20 }
    try {
        & $write
        $run = Invoke-GapProbe -Upstream $Entry -Program $Program -Arguments @(Get-CaseProperty $Case 'arguments') -Environment $environment -WorkingDirectory $folder -StandardInput $stdinBytes -TimeoutSeconds $timeout -CandidatePath $CandidatePath -TargetVersion $TargetVersion -BeforeEachRun $write
    } finally { Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue }
    $toAnswer = { param($r) if ($null -eq $r) { $null } else { [pscustomobject] @{ exitCode = $r.ExitCode; stdout = [System.Text.Encoding]::UTF8.GetString($r.Stdout); stderr = $r.Stderr } } }
    return [pscustomobject] @{ reference = (& $toAnswer $run.Reference); candidate = (& $toAnswer $run.Candidate); referenceLine = $run.ReferenceLine }
}

function New-GapMeasurement([string] $Area, $Targets, [string] $Commit, $References, [System.Collections.Generic.List[string]] $FellBack, [object[]] $Items) {
    $matched = @($References.Values)
    $measurement = [ordered] @{
        area = $Area; targets = $Targets; targetVersion = ((@($Targets.Keys | ForEach-Object { "$_ $($Targets[$_])" })) -join ', ')
        candidateCommit = $Commit; platform = (Get-GapPlatform); references = $References
        reference = $(if ($matched.Count) { $matched -join '; ' } else { $null })
    }
    if ($FellBack.Count) { $measurement.referenceFallback = 'none'; $measurement.fallbackUpstreams = $FellBack.ToArray() }
    $measurement.measuredAt = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    $sorted = New-Object 'System.Collections.Generic.SortedDictionary[string,object]' ([System.StringComparer]::Ordinal)
    foreach ($item in $Items) { $sorted[[string] $item.key] = $item }
    $measurement.items = @($sorted.Values)
    $measurement.counts = Get-GapCounts @($sorted.Values)
    $reasons = New-Object 'System.Collections.Generic.SortedDictionary[string,int]' ([System.StringComparer]::Ordinal)
    foreach ($item in @($sorted.Values | Where-Object { $_.state -eq 'unmeasured' -or $_.state -eq 'excluded' })) {
        $reason = [string] $item.reason
        $reasons[$reason] = 1 + $(if ($reasons.ContainsKey($reason)) { $reasons[$reason] } else { 0 })
    }
    $reasonMap = [ordered] @{}
    foreach ($pair in $reasons.GetEnumerator()) { $reasonMap[$pair.Key] = $pair.Value }
    $measurement.reasons = $reasonMap
    return [pscustomobject] $measurement
}

function New-GapItem([string] $Key, [string] $State, [string] $Reason, $Expected, $Actual, [string] $Evidence) {
    return [pscustomobject] [ordered] @{ key = $Key; state = $State; reason = $(if ($Reason) { $Reason } else { $null }); expected = $Expected; actual = $Actual; evidence = $Evidence; introducedIn = $null }
}

function Measure-BehaviourGap {
    # Returns @{ behaviour; exitcodes; environment } measurements.
    param([object[]] $Upstreams, [hashtable] $Cases, [hashtable] $EnvironmentInventories, [string] $CandidatePath, [string] $ProbeResultsPath, [string] $Commit, [hashtable] $Versions)
    $canned = $null
    if ($ProbeResultsPath) { $canned = Get-Content -LiteralPath $ProbeResultsPath -Raw | ConvertFrom-Json }
    else { $CandidatePath = Get-GapCandidateSnip -Path $CandidatePath }
    $behaviour = New-Object System.Collections.Generic.List[object]
    $exitCodes = New-Object System.Collections.Generic.List[object]
    $environment = New-Object System.Collections.Generic.List[object]
    $references = [ordered] @{}
    $fellBack = New-Object System.Collections.Generic.List[string]
    $targets = [ordered] @{}
    foreach ($entry in $Upstreams) {
        $version = if ($Versions.ContainsKey($entry.Key)) { $Versions[$entry.Key] } else { $entry.Version }
        $targets[$entry.Key] = $version
        $results = New-Object System.Collections.Generic.List[object]
        foreach ($case in @($Cases[$entry.Key])) {
            $programName = Get-CaseProperty $case 'program'
            $program = @($entry.Profile.programs)[0]
            if ($programName) {
                $program = @($entry.Profile.programs | Where-Object { $_.name -ceq $programName })[0]
                if ($null -eq $program) { throw "Case '$($case.name)' of $($entry.Key) names no program of it: '$programName'." }
            }
            $key = "behaviour:$(Get-GapItemPrefix -Upstream $entry -Program $program):$($case.name)"
            if ($null -ne $canned) {
                $answer = $canned.runs.$key
                if ($null -eq $answer) { throw "No canned run for $key." }
                $line = $canned.references.($entry.Key)
                if ($null -eq $line) { $answer = [pscustomobject] @{ reference = $null; candidate = $answer.candidate; referenceLine = $null } }
                else { $answer = [pscustomobject] @{ reference = $answer.reference; candidate = $answer.candidate; referenceLine = $line } }
            }
            else { $answer = Invoke-GapCase -Entry $entry -Program $program -Case $case -CandidatePath $CandidatePath -TargetVersion $version }
            if ($null -ne $answer.referenceLine) { $references[$entry.Key] = $answer.referenceLine }
            elseif (-not $fellBack.Contains($entry.Key)) { $fellBack.Add($entry.Key) }
            $evidence = "$($program.name) $(@(Get-CaseProperty $case 'arguments') -join ' ') / snip $(@($program.candidate) -join ' ') $(@(Get-CaseProperty $case 'arguments') -join ' ')"
            $actual = Format-RunAnswer $answer.candidate
            if ($null -eq $answer.reference) { $item = New-GapItem $key 'unmeasured' 'no-reference' $null $actual $evidence }
            else {
                $same = $answer.reference.exitCode -eq $answer.candidate.exitCode -and ([string] $answer.reference.stdout) -ceq ([string] $answer.candidate.stdout) -and ([string] $answer.reference.stderr) -ceq ([string] $answer.candidate.stderr)
                $item = New-GapItem $key $(if ($same) { 'match' } else { 'gap' }) $null (Format-RunAnswer $answer.reference) $actual $evidence
            }
            $behaviour.Add($item)
            $results.Add([pscustomobject] @{ Case = $case; Item = $item; Answer = $answer })
        }

        # Exit codes: the documented ones and any the reference gave.
        $codes = New-Object 'System.Collections.Generic.SortedSet[int]'
        foreach ($code in @($entry.Profile.exitCodes)) { [void] $codes.Add([int] $code) }
        foreach ($result in $results) { if ($null -ne $result.Answer.reference -and $null -ne $result.Answer.reference.exitCode) { [void] $codes.Add([int] $result.Answer.reference.exitCode) } }
        $hasReference = $references.Contains($entry.Key)
        foreach ($code in $codes) {
            $key = "exitcodes:$($entry.Key):$code"
            if (-not $hasReference) { $exitCodes.Add((New-GapItem $key 'unmeasured' 'no-reference' "exit $code" $null "no reference of $($entry.Key) $version")); continue }
            $reached = @($results | Where-Object { $null -ne $_.Answer.reference -and $_.Answer.reference.exitCode -eq $code })
            if ($reached.Count -eq 0) { $exitCodes.Add((New-GapItem $key 'unmeasured' 'no-case' "exit $code" $null "no case in Gap/Cases/$($entry.Key).json makes the reference exit $code")); continue }
            $wrong = @($reached | Where-Object { $_.Answer.candidate.exitCode -ne $code })
            $actual = (@($reached | ForEach-Object { "$($_.Case.name): exit $(if ($null -eq $_.Answer.candidate.exitCode) { 'timeout' } else { $_.Answer.candidate.exitCode })" })) -join '; '
            $exitCodes.Add((New-GapItem $key $(if ($wrong.Count) { 'gap' } else { 'match' }) $null "exit $code" $actual ("cases: " + (@($reached | ForEach-Object { $_.Case.name }) -join ', '))))
        }

        # Environment: each documented variable, measured by the cases that set it.
        foreach ($variable in @($EnvironmentInventories[$entry.Key])) {
            $setting = @($results | Where-Object { $caseEnvironment = Get-CaseProperty $_.Case 'environment'; $null -ne $caseEnvironment -and $null -ne $caseEnvironment.PSObject.Properties[$variable.name] })
            if ($setting.Count -eq 0) { $environment.Add((New-GapItem $variable.key 'unmeasured' 'no-case' $null $null "no case in Gap/Cases/$($entry.Key).json sets $($variable.name)")); continue }
            $states = @($setting | ForEach-Object { $_.Item.state })
            $state = if ($states -contains 'gap') { 'gap' } elseif ($states -contains 'unmeasured') { 'unmeasured' } else { 'match' }
            $reason = if ($state -eq 'unmeasured') { 'no-reference' } else { $null }
            $environment.Add((New-GapItem $variable.key $state $reason 'every case setting it matches' ((@($setting | ForEach-Object { "$($_.Case.name): $($_.Item.state)" })) -join '; ') ("cases: " + (@($setting | ForEach-Object { $_.Case.name }) -join ', '))))
        }
    }
    return @{
        behaviour   = New-GapMeasurement 'behaviour' $targets $Commit $references $fellBack $behaviour.ToArray()
        exitcodes   = New-GapMeasurement 'exitcodes' $targets $Commit $references $fellBack $exitCodes.ToArray()
        environment = New-GapMeasurement 'environment' $targets $Commit $references $fellBack $environment.ToArray()
    }
}

function Invoke-BehaviourGapSelfTest {
    $fixtures = Join-Path $script:BehaviourToolsDirectory 'Fixtures/behaviour'
    $lines = New-Object System.Collections.Generic.List[string]
    $report = { param([string] $Name, [bool] $Passed, [string] $Detail) if ($Passed) { $lines.Add("PASS $Name") } else { $lines.Add("FAIL $Name ($Detail)") } }
    $fd = Get-GapUpstream -Name 'fd'
    $cases = @(Read-GapCases -Entry $fd -Directory (Join-Path $fixtures 'cases'))
    $variables = @(Get-GapEnvironmentInventory -Upstream $fd -Root (Join-Path $fixtures 'release-fd'))
    $result = Measure-BehaviourGap @($fd) @{ fd = $cases } @{ fd = $variables } 'unused' (Join-Path $fixtures 'probe-results.json') '0000000000000000000000000000000000000000' @{}
    $by = @{}; foreach ($area in 'behaviour', 'exitcodes', 'environment') { foreach ($item in $result[$area].items) { $by[$item.key] = $item } }
    & $report 'a case with equal exit code, stdout and stderr is a behaviour match' ($by['behaviour:fd:lists-visible-files'].state -ceq 'match') ''
    & $report 'a case whose stdout differs is a behaviour gap with both answers' ($by['behaviour:fd:hidden-files'].state -ceq 'gap' -and $by['behaviour:fd:hidden-files'].expected -like 'exit 0; stdout `[.hidden\na.txt\n`]*' -and $by['behaviour:fd:hidden-files'].evidence -ceq 'fd --hidden / snip find --hidden') "$($by['behaviour:fd:hidden-files'].expected) / $($by['behaviour:fd:hidden-files'].evidence)"
    & $report 'an exit code the reference gave and snip did not is a gap; one no case reaches is unmeasured' ($by['exitcodes:fd:0'].state -ceq 'gap' -and $by['exitcodes:fd:1'].state -ceq 'match' -and $by['exitcodes:fd:1'].evidence -ceq 'cases: bad-regex') ''
    $documentedOnly = Measure-BehaviourGap @($fd) @{ fd = @($cases | Where-Object { $_.name -ne 'bad-regex' }) } @{ fd = $variables } 'unused' (Join-Path $fixtures 'probe-results.json') '0' @{}
    & $report 'a documented exit code no case reaches is unmeasured with reason no-case' (@($documentedOnly.exitcodes.items | Where-Object { $_.key -ceq 'exitcodes:fd:1' -and $_.state -ceq 'unmeasured' -and $_.reason -ceq 'no-case' }).Count -eq 1 -and $documentedOnly.exitcodes.reasons.'no-case' -eq 1) ''
    & $report 'a documented variable a matching case sets is a match; one no case sets is unmeasured' ($by['environment:fd:NO_COLOR'].state -ceq 'match' -and $by['environment:fd:LS_COLORS'].state -ceq 'unmeasured' -and $by['environment:fd:LS_COLORS'].reason -ceq 'no-case') ''
    $b = $result.behaviour.counts
    & $report 'counts follow X = match and Y = match + gap + unmeasured, and the reference is recorded' ($b.match -eq 2 -and $b.gap -eq 1 -and $b.x -eq 2 -and $b.y -eq 3 -and $result.behaviour.references.fd -ceq 'fd 9.9.9' -and $result.exitcodes.targets.fd -ceq $fd.Version) ($b | ConvertTo-Json -Compress)
    $noReference = Measure-BehaviourGap @($fd) @{ fd = $cases } @{ fd = $variables } 'unused' (Join-Path $fixtures 'probe-results-none.json') '0' @{}
    & $report 'with no reference every behaviour item is unmeasured with reason no-reference' (@($noReference.behaviour.items | Where-Object { $_.state -ne 'unmeasured' -or $_.reason -ne 'no-reference' }).Count -eq 0 -and (@($noReference.behaviour.fallbackUpstreams) -join ',') -ceq 'fd') ''

    # Live: the stand-in plays both binaries; the fixture files are written into the folder both start in.
    $echo = Join-Path $script:BehaviourToolsDirectory 'Fixtures/probe/Write-ProbeEcho.ps1'
    $savedFd = $env:SNIP_UPSTREAM_FD
    try {
        $env:SNIP_UPSTREAM_FD = $echo
        $live = Measure-BehaviourGap @($fd) @{ fd = @($cases | Select-Object -First 1) } @{ fd = @() } $echo $null '0' @{ fd = 'v0.0.1' }
    } finally { $env:SNIP_UPSTREAM_FD = $savedFd }
    $liveItem = @($live.behaviour.items)[0]
    & $report 'a live case runs both binaries, and the subcommand makes the echoed arguments differ' ($liveItem.state -ceq 'gap' -and $liveItem.actual -like '*find*' -and $liveItem.expected -like 'exit 7*' -and $live.behaviour.references.fd -ceq 'probe-echo 0.0.1') ($liveItem | ConvertTo-Json -Compress)

    $threw = $false
    $bad = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-cases-' + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path $bad | Out-Null
        [System.IO.File]::WriteAllText((Join-Path $bad 'fd.json'), '{ "upstream": "fd", "cases": [ { "name": "a", "arguments": [] }, { "name": "a", "arguments": [] } ] }')
        try { Read-GapCases -Entry $fd -Directory $bad | Out-Null } catch { $threw = $true }
    } finally { Remove-Item -LiteralPath $bad -Recurse -Force -ErrorAction SilentlyContinue }
    & $report 'a case file with a repeated case name is refused' $threw ''
    return $lines
}

if ($SelfTest) {
    $lines = @(Invoke-BehaviourGapSelfTest)
    $lines | ForEach-Object { Write-Output $_ }
    if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -gt 0) { exit 1 }
    exit 0
}
if (-not $OutDirectory) { throw 'Pass -OutDirectory, or -SelfTest.' }
if (-not $CasesDirectory) { $CasesDirectory = Join-Path (Split-Path $script:BehaviourToolsDirectory -Parent) 'Cases' }
$selected = @(Select-GapUpstreams -Names $Upstream)
if (($UpstreamRoot -or $Version) -and $selected.Count -ne 1) { throw '-UpstreamRoot and -Version need exactly one -Upstream.' }
$allCases = @{}; $inventories = @{}; $versions = @{}
foreach ($entry in $selected) {
    $entryVersion = if ($Version) { $Version } else { $entry.Version }
    $versions[$entry.Key] = $entryVersion
    $allCases[$entry.Key] = @(Read-GapCases -Entry $entry -Directory $CasesDirectory)
    $root = if ($UpstreamRoot) { $UpstreamRoot } else { Get-GapRelease -Upstream $entry -Version $entryVersion -CacheRoot $CacheRoot }
    $inventories[$entry.Key] = @(Get-GapEnvironmentInventory -Upstream $entry -Root $root)
}
$measured = Measure-BehaviourGap $selected $allCases $inventories $Candidate $ProbeResults (Get-GapCandidateCommit $Candidate) $versions
foreach ($area in 'behaviour', 'exitcodes', 'environment') { Write-GapJsonFile (Join-Path $OutDirectory "$area.json") $measured[$area] }
