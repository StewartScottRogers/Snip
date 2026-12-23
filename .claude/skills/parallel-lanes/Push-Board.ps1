# Pushes the main checkout's committed task-board changes to work/dark-factory, holding the lock Integrate-Task.ps1
# uses, so the push never moves the branch under a lane that is testing. Refuses anything outside Tasks/.
# Exit codes: 0 pushed or nothing to push, 2 uncommitted or non-board changes, 3 rebase conflict, 6 push refused, 7 lock held.
param([int]$WaitMinutes = 9)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
$branch = $LaneBranch
New-Item -ItemType Directory -Force $LanesRoot | Out-Null
Remove-Item Env:GIT_DIR -ErrorAction SilentlyContinue
Set-Location -LiteralPath $MainCheckout
if (git status --short) { 'Uncommitted changes:'; git status --short; exit 2 }
$lock = $null
$deadline = (Get-Date).AddMinutes($WaitMinutes)
while (-not $lock) {
    try { $lock = [IO.File]::Open($LaneLock, 'OpenOrCreate', 'ReadWrite', 'None') }
    catch { if ((Get-Date) -gt $deadline) { 'The lock is still held. Run this again.'; exit 7 }; Start-Sleep -Milliseconds 300 }
}
try {
    git fetch -q origin
    git rebase -q "origin/$branch"
    if ($LASTEXITCODE -ne 0) { 'Rebase conflict in:'; git diff --name-only --diff-filter=U; git rebase --abort; exit 3 }
    Invoke-LaneBoard dedupe -Since "origin/$branch"
    if (git status --short -- Tasks) { git add -A -- Tasks; git commit -q -m 'chore(tasks): renumber a task ID another change took first' }
    $other = @(git diff --name-only "origin/$branch...HEAD" | Where-Object { $_ -notlike 'Tasks/*' })
    if ($other.Count) { 'Not only board changes:'; $other; exit 2 }
    git push -q origin "HEAD:$branch"
    if ($LASTEXITCODE -ne 0) { 'Push refused.'; exit 6 }
    "Board pushed: $(git rev-parse --short HEAD)."
}
finally { $lock.Dispose() }
