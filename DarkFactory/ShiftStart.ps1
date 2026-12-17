# The start of a shift that runs work: the lane marker, the log folder, the refusal while an
# audit runs, and the shift's end time. Dot-sourced by RunDarkFactory.ps1 in its order; see
# the loader there.

# ---------------------------------------------------------------------------- shift

# Every launcher and self-test has exited by now, so this process runs work: mark it and
# everything it starts (LANE MARKER in RunDarkFactory.ps1's help).
$env:SNIP_DARK_FACTORY_LANE = Get-LaneMarker -ForLane $Lane
$LaneMarkerTrace = "lane-marker=SNIP_DARK_FACTORY_LANE=$env:SNIP_DARK_FACTORY_LANE"

New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
# Stewart's stop switch for -Continuous: while <factory data folder>\no-next-shift exists, a
# shift that a previous shift handed over (-ShiftBranch is set only then) writes one trace
# line, so the shift that started it sees a log, closes its own tab and exits. A shift started
# by hand still runs. The file is checked at each hand-over, so creating it reaches a
# continuous run that is already going.
if (-not $Lane -and $ShiftBranch -and (Test-Path -LiteralPath (Join-Path (Get-FactoryDataDir) 'no-next-shift'))) {
    Write-Trace '-' 'shift' "not started: $(Join-Path (Get-FactoryDataDir) 'no-next-shift') is present, so -Continuous ends here" 'Yellow'
    Close-OwnHerdrTab 'no-next-shift'
    exit 0
}
# Shifts start between audits: while Audit\RunAudit.ps1 runs, refuse, or with
# -Continuous wait and look again every 5 minutes. Lanes are started by a shift that already
# passed this, so only the coordinator or a single runner checks.
if (-not $Lane) {
    while ($true) {
        $ciFixWaiting = [bool](Get-ChildItem (Join-Path $Root 'Tasks\Backlog') -Filter 'BL-*.md' -ErrorAction SilentlyContinue | Select-String -Pattern '^title: .*(Fix CI failure|Fix flaky CI test)' -List)
        $decision = Get-ShiftStartDecision @(Get-FactoryProcessTable | Select-Object CommandLine) $Continuous.IsPresent $ciFixWaiting
        if ($decision -eq 'start') { break }
        if ($decision -eq 'refuse') { Write-Trace '-' 'refuse' 'An audit is running; shifts start between audits.' 'Red'; exit 1 }
        Write-Trace '-' 'audit' 'An audit is running; shifts start between audits. Looking again in 5 minutes.' 'Yellow'
        Start-Sleep -Seconds 300
    }
}
# Logs used to be written to logs\ inside the checkout. Move them beside it, where the
# next shift looks for the lanes it adopts - but never while a lane still writes there.
$oldLogDir = Join-Path $Root 'logs'
if (-not $Lane -and -not $LogRoot -and (Test-Path $oldLogDir)) {
    # Only the newest shift can still be running; a lane is a powershell process.
    $newest = Get-ChildItem $oldLogDir -Directory -Filter 'lanes-*' -ErrorAction SilentlyContinue | Sort-Object Name | Select-Object -Last 1
    $pids = if ($newest) { @(Get-ChildItem $newest.FullName -Filter 'lane-*.pid') } else { @() }
    $writing = @($pids | Where-Object { $p = "$(Get-Content $_.FullName -TotalCount 1)".Trim(); $p -match '^\d+$' -and (Get-Process -Id ([int]$p) -ErrorAction SilentlyContinue | Where-Object ProcessName -eq 'powershell') })
    if (-not $writing.Count) {
        Get-ChildItem $oldLogDir -Force | Move-Item -Destination $LogDir -Force -ErrorAction SilentlyContinue
        if (-not (Get-ChildItem $oldLogDir -Force -ErrorAction SilentlyContinue)) { Remove-Item $oldLogDir -Force -ErrorAction SilentlyContinue }
        Write-Trace '-' 'logs' "moved logs\ to $LogDir"
    }
}
$shiftEnd = (Get-Date).AddHours($Hours)

# ------------------------------------------------ coordinator: start lanes, wait, alarm

# Auto always coordinates lanes, even at one lane.

# This file ran to its end; RunDarkFactory.ps1 goes on to the next one.
$AreaFileFinished = $true
