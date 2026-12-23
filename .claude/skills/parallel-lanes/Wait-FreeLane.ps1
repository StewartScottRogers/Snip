# Waits until a lane has nothing to do, then names it and exits, so that a session running this in the background is woken to
# refill the lane even when the subagent's own finish notice is late. Start it again after each refill.
# A lane is free when the task its branch names has not been in Tasks/Doing on the pushed board for -GraceSeconds. The grace lets the
# subagent finish its last steps: still check that it has ended before Claim-Lane.ps1 moves its worktree.
# It only reads and fetches. Exit codes: 0 a lane is free, 1 a lane named in -Lanes does not exist, 2 -TimeoutMinutes passed.
param([Parameter(Mandatory = $true)][string]$Lanes, [int]$GraceSeconds = 120, [int]$PollSeconds = 15, [int]$TimeoutMinutes = 600)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
$numbers = @($Lanes -split '[, ]+' | Where-Object { $_ })
foreach ($n in $numbers) { if (-not (Test-Path -LiteralPath (Join-Path $LanesRoot "lane-$n"))) { "lane-$n does not exist."; exit 1 } }
$since = @{}
$end = (Get-Date).AddMinutes($TimeoutMinutes)
while ((Get-Date) -lt $end) {
    git -C $MainCheckout fetch -q origin $LaneBranch 2>$null
    $doing = @(git -C $MainCheckout ls-tree -r --name-only "origin/$LaneBranch" -- Tasks/Doing)
    # A board that cannot be read says nothing about the lanes.
    if ($LASTEXITCODE -eq 0) {
        $free = foreach ($n in $numbers) {
            $id = "$(git -C (Join-Path $LanesRoot "lane-$n") branch --show-current)" -replace '^subagent/'
            $key = "$n $id"
            if ($id -and ($doing -like "Tasks/Doing/$id-*")) { $since.Remove($key); continue }
            if (-not $since[$key]) { $since[$key] = Get-Date }
            if (((Get-Date) - $since[$key]).TotalSeconds -ge $GraceSeconds) { "FREE lane ${n}: $(if ($id) { "$id is no longer in Doing" } else { 'no task' }) since $($since[$key].ToString('HH:mm:ss'))" }
        }
        if ($free) { $free; exit 0 }
    }
    Start-Sleep -Seconds $PollSeconds
}
'No lane became free in time.'
exit 2
