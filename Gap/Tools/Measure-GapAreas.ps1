<#
.SYNOPSIS
    The measurement phase of a gap run on one platform: builds the candidate snip, fetches
    each pinned upstream's release source, finds the reference binaries, runs each selected
    area's Measure-* tool and writes <OutDirectory>/<area>.json and a status file.
    RunGapAnalysis.ps1 runs it on Windows and .github/workflows/gap-platforms.yml on Linux
    and macOS, so every platform is measured by the same code.

.DESCRIPTION
    Steps, each printed with its command and exit code:

    1. Unless -Candidate is given: dotnet build <Tree>/Hosts/Snip/Snip.Console -c Release;
       the candidate is <Tree>/Hosts/Snip/Snip.Console/bin/Release/net10.0/snip (snip.exe on
       Windows). A failed build ends the script with exit 2.
    2. Get-UpstreamRelease.ps1 -Upstream <key> for each selected upstream, so every tool
       then reads its release from the cache. A failure ends with exit 2.
    3. The references: for each selected upstream, Get-GapReference of GapProbeFunctions.ps1
       (SNIP_UPSTREAM_<KEY>, else PATH; nothing is downloaded). Each one's version line, or
       "none" when no reference names the pinned version, goes in the status file.
    4. Each selected area's tool runs in its own process of the PowerShell running this
       script, with -Candidate the candidate and -Upstream the selected upstreams:
         options      Measure-OptionGap.ps1 -OutFile <OutDirectory>/options.json
         features     Measure-FeatureGap.ps1 -OutFile <OutDirectory>/features.json
         exitcodes,
         environment,
         behaviour    Measure-BehaviourGap.ps1 -OutDirectory <OutDirectory> (one run of the
                      cases in Gap/Cases writes all three)
       A tool that fails is reported, its areas are "not measured: <tool> exited <n>", and
       the next tool runs. After a tool succeeds, every item Gap/Baselines/exclusions.json
       lists ({ key, reason }, on every platform) or platform-exclusions.json lists for this
       platform ({ key, platform, reason }) is set excluded with that reason, keeping its
       answers, and the measurement's counts (and reasons) are recounted. Either file may be
       missing.
    5. The status file, JSON: platform (windows, linux or macos), commit (git -C <Tree>
       rev-parse HEAD), target (upstream -> pinned version), references (upstream -> version
       line or "none"), reference (the matched ones joined, or "none"), areas (one property
       per selected area: "X of Y" or "not measured: ...") and failure (null, or why the
       script stopped early).

    Exit code: 0 when every selected area was measured, 1 when any was not, 2 when step 1
    or 2 failed. Runs under Windows PowerShell 5.1 and PowerShell 7 on Windows, Linux and
    macOS; ASCII only.
.PARAMETER Tree
    The Snip tree measured: a checkout of the commit to measure. Required unless -SelfTest.
.PARAMETER OutDirectory
    The folder the area measurements are written to. Created when missing. Required unless
    -SelfTest.
.PARAMETER WorkDirectory
    A folder for the run's scratch files. Default: <OutDirectory>-work.
.PARAMETER StatusFile
    The status file. Default: <WorkDirectory>/status.json.
.PARAMETER Upstream
    The upstreams measured (UpstreamVersions.json keys, comma lists allowed). Default: all.
.PARAMETER Version
    A release to measure against instead of the pinned one; only with one -Upstream.
.PARAMETER Areas
    Any of options, features, exitcodes, environment, behaviour, comma-separated or as an
    array. Default: all five.
.PARAMETER Candidate
    The Snip binary to measure; skips step 1.
.PARAMETER CacheRoot
    Passed to Get-UpstreamRelease.ps1 and the tools.
.PARAMETER ReferencePath
    Optional: a folder holding upstream binaries. Each SNIP_UPSTREAM_<KEY> that is not set
    already is set to it for this script and its tools, so the binaries are found there
    (a folder is searched for each program's names).
.PARAMETER DryRun
    Prints every step's command and runs nothing.
.PARAMETER SelfTest
    Checks the area-to-tool mapping, the "X of Y" status reading, the exclusions, the status
    file and the exit codes against faked tools in a temporary folder. Prints a PASS or FAIL
    line per check and exits 1 on any FAIL.
.EXAMPLE
    pwsh -NoProfile -File Gap/Tools/Measure-GapAreas.ps1 -Tree tree -OutDirectory out/measurements -StatusFile out/status.json
#>
param(
    [string] $Tree,
    [string] $OutDirectory,
    [string] $WorkDirectory,
    [string] $StatusFile,
    [string[]] $Upstream = @(),
    [string] $Version,
    [string[]] $Areas = @(),
    [string] $Candidate,
    [string] $CacheRoot,
    [string] $ReferencePath,
    [switch] $DryRun,
    [switch] $SelfTest
)

$ErrorActionPreference = 'Stop'
$script:AllAreas = @('options', 'features', 'exitcodes', 'environment', 'behaviour')
$script:ToolsDirectory = $PSScriptRoot
$script:Shell = (Get-Process -Id $PID).Path
# pwsh installed as a .NET tool runs as dotnet hosting pwsh.dll.
$script:ShellPrefix = @()
if ([System.IO.Path]::GetFileNameWithoutExtension($script:Shell) -eq 'dotnet') { $script:ShellPrefix = @(Join-Path $PSHOME 'pwsh.dll') }
$script:OnWindows = [System.IO.Path]::DirectorySeparatorChar -eq '\'

function Get-GapAreaPlatform {
    if ($script:OnWindows) { return 'windows' }
    if (Test-Path -LiteralPath '/System/Library/CoreServices') { return 'macos' }
    return 'linux'
}

function Resolve-GapAreaTools {
    # The selected areas in run order, and the tools that measure them, with exitcodes,
    # environment and behaviour folded into one 'cases' tool run. Throws on an unknown area.
    param([string[]] $Requested)
    $names = @($Requested | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
    if ($names.Count -eq 0) { $names = $script:AllAreas }
    foreach ($name in $names) { if ($script:AllAreas -notcontains $name) { throw "Unknown area '$name'; use any of $($script:AllAreas -join ', ')." } }
    $tools = New-Object System.Collections.Generic.List[string]
    foreach ($area in $script:AllAreas) {
        if ($names -notcontains $area) { continue }
        $tool = if ($area -in 'exitcodes', 'environment', 'behaviour') { 'cases' } else { $area }
        if (-not $tools.Contains($tool)) { $tools.Add($tool) }
    }
    return [pscustomobject]@{ Areas = @($script:AllAreas | Where-Object { $names -contains $_ }); Tools = $tools.ToArray() }
}

function Get-GapToolAreas {
    # The areas one tool's run writes.
    param([string] $Tool)
    if ($Tool -eq 'cases') { return @('exitcodes', 'environment', 'behaviour') }
    return @($Tool)
}

function Get-MeasurementCount {
    # "X of Y" from a measurement's counts.
    param([string] $Path)
    try {
        $counts = (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json).counts
        return "$($counts.x) of $($counts.y)"
    } catch { return 'measured (counts unreadable)' }
}

function Get-GapExclusions {
    # The items an exclusions file excludes on -Platform, as key -> reason. Entries without a
    # platform hold everywhere; with -RequirePlatform an entry must name one. No file means
    # no exclusions.
    param([string] $Path, [string] $Platform, [switch] $RequirePlatform)
    $table = @{}
    if (-not $Path -or -not (Test-Path -LiteralPath $Path)) { return $table }
    foreach ($entry in @((Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json).items)) {
        $entryPlatform = if ($entry.PSObject.Properties['platform']) { [string] $entry.platform } else { '' }
        if (-not $entry.key -or -not $entry.reason -or ($RequirePlatform -and -not $entryPlatform)) { throw "An exclusion in $Path needs a key$(if ($RequirePlatform) { ', a platform' }) and a reason." }
        if (-not $entryPlatform -or $entryPlatform -eq $Platform) { $table[[string] $entry.key] = [string] $entry.reason }
    }
    return $table
}

function Set-GapExclusions {
    # Sets each listed item of one measurement file excluded with its reason, keeping its
    # answers, and recounts counts (and reasons). Rewrites the file only when an item
    # changed; returns the number changed.
    param([string] $Path, [hashtable] $Exclusions)
    if ($Exclusions.Count -eq 0) { return 0 }
    $read = @{}
    # PowerShell 7 would turn measuredAt into a DateTime and write it back reformatted.
    if ((Get-Command ConvertFrom-Json).Parameters.ContainsKey('DateKind')) { $read.DateKind = 'String' }
    $measurement = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json @read
    $items = @($measurement.items)
    $changed = 0
    foreach ($item in $items) {
        $key = [string] $item.key
        if (-not $Exclusions.ContainsKey($key) -or ($item.state -eq 'excluded' -and $item.reason -eq $Exclusions[$key])) { continue }
        $item.state = 'excluded'
        if (@($item.PSObject.Properties.Name) -contains 'reason') { $item.reason = $Exclusions[$key] } else { $item | Add-Member -NotePropertyName reason -NotePropertyValue $Exclusions[$key] }
        $changed++
    }
    if ($changed -eq 0) { return 0 }
    foreach ($state in 'match', 'gap', 'unmeasured', 'excluded') { $measurement.counts.$state = @($items | Where-Object { $_.state -eq $state }).Count }
    $measurement.counts.x = $measurement.counts.match
    $measurement.counts.y = $measurement.counts.match + $measurement.counts.gap + $measurement.counts.unmeasured
    if (@($measurement.PSObject.Properties.Name) -contains 'reasons') {
        $sorted = New-Object 'System.Collections.Generic.SortedDictionary[string,int]' ([System.StringComparer]::Ordinal)
        foreach ($item in $items) { if ($item.state -eq 'unmeasured' -or $item.state -eq 'excluded') { $sorted[[string] $item.reason] = 1 + $(if ($sorted.ContainsKey([string] $item.reason)) { $sorted[[string] $item.reason] } else { 0 }) } }
        $reasons = [ordered] @{}
        foreach ($pair in $sorted.GetEnumerator()) { $reasons[$pair.Key] = $pair.Value }
        $measurement.reasons = $reasons
    }
    $write = @{ Depth = 32 }
    if ((Get-Command ConvertTo-Json).Parameters.ContainsKey('EscapeHandling')) { $write.EscapeHandling = 'EscapeNonAscii' }
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($Path), ($measurement | ConvertTo-Json @write), (New-Object System.Text.UTF8Encoding $false))
    return $changed
}

function Format-GapCommand {
    param([string] $Exe, [string[]] $Arguments)
    $quoted = @($Arguments | ForEach-Object { if ($_ -match '\s' -or $_ -eq '') { '"' + $_ + '"' } else { $_ } })
    return (@($Exe) + $quoted) -join ' '
}

function Invoke-GapMeasureStep {
    # Runs one step, echoing its command, output and exit code; returns the exit code (0 in
    # -DryRun, where it only prints the command).
    param([string] $Name, [string] $Exe, [string[]] $Arguments, [string] $WorkingDirectory)
    Write-Host "[$Name] $(Format-GapCommand $Exe $Arguments)"
    $script:LastOutput = @()
    if ($DryRun) { return 0 }
    $previous = Get-Location
    if ($WorkingDirectory) { Set-Location -LiteralPath $WorkingDirectory }
    $ErrorActionPreference = 'Continue'
    $global:LASTEXITCODE = 0
    try {
        & $Exe @Arguments 2>&1 | ForEach-Object { $line = [string]$_; $script:LastOutput += $line; Write-Host $line }
        $code = $global:LASTEXITCODE
    }
    catch { Write-Host ([string]$_); $code = 1 }
    finally { Set-Location $previous }
    if ($null -eq $code) { $code = 0 }
    Write-Host "[$Name] exit $code"
    return $code
}

function Invoke-GapMeasureTool {
    # Runs a Gap/Tools PowerShell script beside this one in its own process. -Command, not
    # -File, so an argument written as @('a','b') reaches a [string[]] parameter as an array.
    param([string] $Name, [string] $Tool, [string[]] $Arguments)
    $quoted = @($Arguments | ForEach-Object { if ($_ -match '^-[A-Za-z]' -or $_ -like '@(*') { $_ } else { "'" + $_.Replace("'", "''") + "'" } })
    $command = "& '" + (Join-Path $script:ToolsDirectory $Tool).Replace("'", "''") + "' " + ($quoted -join ' ') + '; exit $LASTEXITCODE'
    return Invoke-GapMeasureStep $Name $script:Shell ($script:ShellPrefix + @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $command))
}

function Write-GapMeasureStatus {
    param([string] $Path, [string] $Platform, [string] $Commit, $Target, $References, [System.Collections.IDictionary] $AreaStatus, [string] $Failure)
    $matched = @($References.Values | Where-Object { $_ -ne 'none' })
    $status = [ordered]@{
        platform = $Platform; commit = $Commit; target = $Target; references = $References
        reference = $(if ($matched.Count) { $matched -join '; ' } else { 'none' })
        areas = $AreaStatus; failure = $(if ($Failure) { $Failure } else { $null })
    }
    if ($DryRun) { Write-Host "[status] $Path"; return }
    $folder = Split-Path -Parent $Path
    if ($folder -and -not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null }
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($Path), ($status | ConvertTo-Json -Depth 4), (New-Object System.Text.UTF8Encoding $false))
}

function Invoke-GapMeasurement {
    # Steps 1 to 5. Returns the exit code.
    $selection = Resolve-GapAreaTools $Areas
    $platform = Get-GapAreaPlatform
    $areaStatus = [ordered]@{}
    foreach ($area in $selection.Areas) { $areaStatus[$area] = 'not measured' }
    . (Join-Path $script:ToolsDirectory 'GapProbeFunctions.ps1')
    Set-StrictMode -Off
    $ErrorActionPreference = 'Stop'
    $upstreams = @(Select-GapUpstreams -Names $Upstream)
    if ($Version -and $upstreams.Count -ne 1) { throw '-Version needs exactly one -Upstream.' }
    $target = [ordered]@{}
    foreach ($entry in $upstreams) { $target[$entry.Key] = $(if ($Version) { $Version } else { $entry.Version }) }
    $references = [ordered]@{}
    foreach ($entry in $upstreams) { $references[$entry.Key] = 'none' }
    $commit = '<commit of the tree>'
    if (-not $DryRun) {
        # Windows PowerShell 5.1 with Stop throws on git's stderr outside a repository.
        $ErrorActionPreference = 'Continue'
        $commit = "$(& git -C $Tree rev-parse HEAD 2>$null)".Trim()
        $ErrorActionPreference = 'Stop'
    }
    if ($ReferencePath) {
        foreach ($entry in $upstreams) {
            $variable = 'SNIP_UPSTREAM_' + $entry.Key.ToUpperInvariant()
            if (-not [Environment]::GetEnvironmentVariable($variable)) { [Environment]::SetEnvironmentVariable($variable, $ReferencePath) }
        }
    }
    if (-not $DryRun) { New-Item -ItemType Directory -Force -Path $OutDirectory, $WorkDirectory | Out-Null }
    Write-Host "Measuring $Tree ($commit) on $platform against $(@($target.Keys | ForEach-Object { "$_ $($target[$_])" }) -join ', '); areas: $($selection.Areas -join ', ')"

    $candidatePath = $Candidate
    if (-not $candidatePath) {
        $exeName = if ($script:OnWindows) { 'snip.exe' } else { 'snip' }
        $candidatePath = Join-Path $Tree "Hosts/Snip/Snip.Console/bin/Release/net10.0/$exeName"
        if ((Invoke-GapMeasureStep 'build' 'dotnet' @('build', (Join-Path $Tree 'Hosts/Snip/Snip.Console'), '-c', 'Release')) -ne 0) {
            Write-GapMeasureStatus $StatusFile $platform $commit $target $references $areaStatus 'the Release build of Snip.Console failed.'
            return 2
        }
    }
    $common = @('-Upstream', ('@(' + (@($upstreams | ForEach-Object { "'" + $_.Key + "'" }) -join ',') + ')'))
    if ($Version) { $common += @('-Version', $Version) }
    $release = @()
    if ($CacheRoot) { $release = @('-CacheRoot', $CacheRoot) }
    foreach ($entry in $upstreams) {
        $fetch = @('-Upstream', $entry.Key) + $release
        if ($Version) { $fetch += @('-Version', $Version) }
        if ((Invoke-GapMeasureTool "release-$($entry.Key)" 'Get-UpstreamRelease.ps1' $fetch) -ne 0) {
            Write-GapMeasureStatus $StatusFile $platform $commit $target $references $areaStatus "could not fetch $($entry.Key) $($target[$entry.Key])."
            return 2
        }
    }

    if (-not $DryRun) {
        foreach ($entry in $upstreams) {
            $reference = Get-GapReference -Upstream $entry -Program @($entry.Profile.programs)[0] -TargetVersion $target[$entry.Key]
            if ($null -ne $reference -and $reference.Matches) { $references[$entry.Key] = $reference.VersionLine }
            Write-Host "Reference $($entry.Key): $($references[$entry.Key])"
        }
    }

    $baselines = Join-Path (Split-Path $script:ToolsDirectory -Parent) 'Baselines'
    $exclusions = Get-GapExclusions (Join-Path $baselines 'exclusions.json') $platform
    foreach ($pair in (Get-GapExclusions (Join-Path $baselines 'platform-exclusions.json') $platform -RequirePlatform).GetEnumerator()) { $exclusions[$pair.Key] = $pair.Value }
    foreach ($tool in $selection.Tools) {
        $out = { param([string] $Name) Join-Path $OutDirectory "$Name.json" }
        switch ($tool) {
            'options' { $code = Invoke-GapMeasureTool 'options' 'Measure-OptionGap.ps1' ($common + $release + @('-Candidate', $candidatePath, '-OutFile', (& $out 'options'))) }
            'features' { $code = Invoke-GapMeasureTool 'features' 'Measure-FeatureGap.ps1' ($common + @('-Candidate', $candidatePath, '-OutFile', (& $out 'features'))) }
            'cases' { $code = Invoke-GapMeasureTool 'cases' 'Measure-BehaviourGap.ps1' ($common + $release + @('-Candidate', $candidatePath, '-OutDirectory', $OutDirectory)) }
        }
        foreach ($area in (Get-GapToolAreas $tool)) {
            if (-not $areaStatus.Contains($area)) { continue }
            $path = & $out $area
            if ($DryRun) { $areaStatus[$area] = 'dry run' }
            elseif ($code -eq 0 -and (Test-Path -LiteralPath $path)) {
                $excluded = Set-GapExclusions $path $exclusions
                if ($excluded -gt 0) { Write-Host "[exclusions] $area`: $excluded item(s) excluded on $platform" }
                $areaStatus[$area] = Get-MeasurementCount $path
            }
            else { $areaStatus[$area] = "not measured: $tool exited $code"; Write-Host "Area $area not measured: $tool exited $code." }
        }
        # The cases tool writes all three areas; drop the ones not selected.
        if (-not $DryRun -and $tool -eq 'cases') {
            foreach ($area in (Get-GapToolAreas $tool)) { if (-not $areaStatus.Contains($area)) { Remove-Item -LiteralPath (& $out $area) -ErrorAction SilentlyContinue } }
        }
    }
    Write-GapMeasureStatus $StatusFile $platform $commit $target $references $areaStatus $null
    foreach ($area in $areaStatus.Keys) { Write-Host ("  {0,-12} {1}" -f $area, $areaStatus[$area]) }
    if (@($areaStatus.Values | Where-Object { $_ -like 'not measured*' }).Count -gt 0) { return 1 }
    return 0
}

function Invoke-GapMeasureSelfTest {
    $results = New-Object System.Collections.Generic.List[string]
    $report = { param([string] $Name, [bool] $Passed) $results.Add($(if ($Passed) { "PASS $Name" } else { "FAIL $Name" })) }
    $all = Resolve-GapAreaTools @()
    & $report 'no -Areas runs the three tools in order' (($all.Tools -join ',') -eq 'options,features,cases')
    & $report '-Areas exitcodes,behaviour runs the cases tool once' (((Resolve-GapAreaTools @('exitcodes,behaviour')).Tools -join ',') -eq 'cases')
    & $report 'the cases tool writes exitcodes, environment and behaviour' (((Get-GapToolAreas 'cases') -join ',') -eq 'exitcodes,environment,behaviour')
    $threw = $false; try { Resolve-GapAreaTools @('writeout') | Out-Null } catch { $threw = $true }
    & $report 'an unknown area is refused' $threw
    & $report 'the platform is windows, linux or macos' (@('windows', 'linux', 'macos') -contains (Get-GapAreaPlatform))

    $scratch = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-measure-selftest-' + [guid]::NewGuid().ToString('N'))
    # A repository of its own: GapProbeFunctions.ps1 reads UpstreamVersions.json two folders above Tools.
    $tools = Join-Path $scratch 'repo/Gap/Tools'
    New-Item -ItemType Directory -Force -Path $tools | Out-Null
    $savedTools = $script:ToolsDirectory
    try {
        $measurement = '{ "area": "AREA", "counts": { "match": 3, "gap": 1, "unmeasured": 1, "excluded": 2, "x": 3, "y": 5 } }'
        $counted = Join-Path $scratch 'counted.json'
        [System.IO.File]::WriteAllText($counted, $measurement.Replace('AREA', 'options'))
        & $report 'a measurement reads as "X of Y"' ((Get-MeasurementCount $counted) -eq '3 of 5')
        & $report 'an unreadable measurement says so' ((Get-MeasurementCount (Join-Path $scratch 'none.json')) -eq 'measured (counts unreadable)')
        & $report 'no exclusions file means no exclusions' ((Get-GapExclusions (Join-Path $scratch 'none.json') 'windows').Count -eq 0)
        $exclusionsFile = Join-Path $scratch 'platform-exclusions.json'
        [System.IO.File]::WriteAllText($exclusionsFile, '{ "items": [ { "key": "behaviour:fd:b", "platform": "windows", "reason": "decided:ADR-0002" }, { "key": "behaviour:fd:a", "platform": "linux", "reason": "decided:ADR-0002" } ] }')
        $table = Get-GapExclusions $exclusionsFile 'windows' -RequirePlatform
        & $report 'a platform exclusion applies only on its own platform' ($table.Count -eq 1 -and $table['behaviour:fd:b'] -eq 'decided:ADR-0002')
        [System.IO.File]::WriteAllText($exclusionsFile, '{ "items": [ { "key": "behaviour:fd:b", "reason": "decided:ADR-0002" } ] }')
        $threw = $false; try { Get-GapExclusions $exclusionsFile 'windows' -RequirePlatform | Out-Null } catch { $threw = $true }
        & $report 'a platform exclusion without a platform is refused, and an exclusion without one holds everywhere' ($threw -and (Get-GapExclusions $exclusionsFile 'macos').Count -eq 1)
        $behaviour = Join-Path $scratch 'behaviour.json'
        [System.IO.File]::WriteAllText($behaviour, '{ "area": "behaviour", "measuredAt": "2026-12-16T16:37:00Z", "items": [ { "key": "behaviour:fd:a", "state": "match", "reason": null, "expected": "e1", "actual": "a1" }, { "key": "behaviour:fd:b", "state": "gap", "reason": null, "expected": "exit 2", "actual": "exit 8" }, { "key": "behaviour:fd:c", "state": "unmeasured", "reason": "no-reference", "expected": null, "actual": null } ], "counts": { "match": 1, "gap": 1, "unmeasured": 1, "excluded": 0, "x": 1, "y": 3 }, "reasons": { "no-reference": 1 } }')
        $changed = Set-GapExclusions $behaviour @{ 'behaviour:fd:b' = 'decided:ADR-0002' }
        $after = Get-Content -LiteralPath $behaviour -Raw | ConvertFrom-Json
        $b = @($after.items | Where-Object { $_.key -eq 'behaviour:fd:b' })[0]
        & $report 'a listed item becomes excluded with its reason and keeps its answers' ($changed -eq 1 -and $b.state -eq 'excluded' -and $b.reason -eq 'decided:ADR-0002' -and $b.expected -eq 'exit 2' -and $b.actual -eq 'exit 8')
        & $report 'counts and reasons are recounted after an exclusion' ($after.counts.gap -eq 0 -and $after.counts.excluded -eq 1 -and $after.counts.x -eq 1 -and $after.counts.y -eq 2 -and $after.reasons.'decided:ADR-0002' -eq 1 -and $after.reasons.'no-reference' -eq 1 -and (Get-Content -LiteralPath $behaviour -Raw) -match '"measuredAt":\s*"2026-12-16T16:37:00Z"')
        $before = [System.IO.File]::ReadAllBytes($behaviour)
        & $report 'a measurement already excluded is left unwritten' ((Set-GapExclusions $behaviour @{ 'behaviour:fd:b' = 'decided:ADR-0002' }) -eq 0 -and [Convert]::ToBase64String($before) -eq [Convert]::ToBase64String([System.IO.File]::ReadAllBytes($behaviour)))

        # Faked tools: options writes its file, features fails, the release fetch succeeds, no reference is found.
        $writer = 'param($Upstream, [string] $CacheRoot, [string] $Candidate, [string] $OutFile) [System.IO.File]::WriteAllText($OutFile, ''' + $measurement.Replace('AREA', 'options').Replace("'", "''") + '''); exit 0'
        [System.IO.File]::WriteAllText((Join-Path $tools 'Measure-OptionGap.ps1'), $writer)
        [System.IO.File]::WriteAllText((Join-Path $tools 'Measure-FeatureGap.ps1'), 'exit 3')
        [System.IO.File]::WriteAllText((Join-Path $tools 'Get-UpstreamRelease.ps1'), 'exit 0')
        Copy-Item -LiteralPath (Join-Path $savedTools 'GapProbeFunctions.ps1'), (Join-Path $savedTools 'GapUpstreams.json') -Destination $tools
        Add-Content -LiteralPath (Join-Path $tools 'GapProbeFunctions.ps1') -Value 'function Get-GapReference { return $null }'
        Copy-Item -LiteralPath (Join-Path (Split-Path (Split-Path $savedTools -Parent) -Parent) 'UpstreamVersions.json') -Destination (Join-Path $scratch 'repo')
        $script:ToolsDirectory = $tools
        $out = Join-Path $scratch 'measurements'
        $status = Join-Path $scratch 'status.json'
        & {
            $code = & {
                $Tree = $scratch; $OutDirectory = $out; $WorkDirectory = (Join-Path $scratch 'work'); $StatusFile = $status
                $Upstream = @('fd'); $Version = ''; $Areas = @('options', 'features'); $Candidate = (Join-Path $scratch 'snip'); $CacheRoot = ''; $ReferencePath = ''
                Invoke-GapMeasurement
            } 6>$null
            $read = Get-Content -LiteralPath $status -Raw | ConvertFrom-Json
            & $report 'a failed tool exits 1 and its area is not measured, naming the tool and code' ($code -eq 1 -and $read.areas.features -eq 'not measured: features exited 3')
            & $report 'a measured area reads as "X of Y" in the status file' ($read.areas.options -eq '3 of 5' -and (Test-Path -LiteralPath (Join-Path $out 'options.json')))
            & $report 'the status file names platform, each upstream''s target and reference, with no failure' ($read.platform -eq (Get-GapAreaPlatform) -and $read.target.fd -ne $null -and $read.references.fd -eq 'none' -and $read.reference -eq 'none' -and $null -eq $read.failure)
            [System.IO.File]::WriteAllText((Join-Path $tools 'Get-UpstreamRelease.ps1'), 'exit 1')
            $code = & {
                $Tree = $scratch; $OutDirectory = $out; $WorkDirectory = (Join-Path $scratch 'work'); $StatusFile = $status
                $Upstream = @('fd'); $Version = ''; $Areas = @('options'); $Candidate = (Join-Path $scratch 'snip'); $CacheRoot = ''; $ReferencePath = ''
                Invoke-GapMeasurement
            } 6>$null
            $read = Get-Content -LiteralPath $status -Raw | ConvertFrom-Json
            & $report 'a release that cannot be fetched exits 2 and the status file says why' ($code -eq 2 -and $read.failure -like 'could not fetch fd *' -and $read.areas.options -eq 'not measured')
        }
    } finally {
        $script:ToolsDirectory = $savedTools
        Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
    }
    return $results
}

if ($SelfTest) {
    $lines = @(Invoke-GapMeasureSelfTest)
    $lines | ForEach-Object { Write-Output $_ }
    if (@($lines | Where-Object { $_ -like 'FAIL *' }).Count -gt 0) { exit 1 }
    exit 0
}
if (-not $Tree -or -not $OutDirectory) { throw 'Pass -Tree and -OutDirectory, or -SelfTest.' }
$Tree = [System.IO.Path]::GetFullPath($Tree)
$OutDirectory = [System.IO.Path]::GetFullPath($OutDirectory)
if (-not $WorkDirectory) { $WorkDirectory = $OutDirectory.TrimEnd('\', '/') + '-work' }
$WorkDirectory = [System.IO.Path]::GetFullPath($WorkDirectory)
if (-not $StatusFile) { $StatusFile = Join-Path $WorkDirectory 'status.json' }
$StatusFile = [System.IO.Path]::GetFullPath($StatusFile)
exit (Invoke-GapMeasurement)
