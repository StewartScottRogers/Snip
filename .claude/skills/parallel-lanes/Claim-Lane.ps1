# Claims the board's next ready task, or the one -Task names, for a free lane: updates the main checkout, moves the task to Doing,
# commits and pushes the move, so the board shows it at once, points the lane's worktree at it on branch subagent/<task ID> and makes the task's test folder. A lane that does
# not exist yet is created. If the push fails, the claim stands and the message says so: run Push-Board.ps1.
# Refuses, changing nothing, when a board push is running, or the main checkout or the lane holds unfinished work.
# Everything runs in this one process, because starting PowerShell is slow while the lanes keep the processor busy.
# Exit codes: 0 claimed, 1 refused or failed (the message says why), 2 no task is ready.
param([Parameter(Mandatory = $true)][ValidateRange(1, 99)][int]$Lane, [string]$Task)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
$worktree = Join-Path $LanesRoot "lane-$Lane"
$board = Join-Path $MainCheckout '.claude/skills/task-board/task-board.ps1'
Set-Location -LiteralPath $MainCheckout

if (Get-FactoryProcessTable | Where-Object { $_.CommandLine -match '-File \S*Push-Board\.ps1' -and $_.CommandLine -match [regex]::Escape($MainCheckout) }) { 'A board push is running: wait for it or stop it first.'; exit 1 }
if ("$(git branch --show-current)" -ne $LaneBranch) { "The main checkout is not on $LaneBranch. Run: git switch $LaneBranch"; exit 1 }
if (git status --porcelain) { 'The main checkout has uncommitted changes.'; exit 1 }
$exists = Test-Path -LiteralPath $worktree
if ($exists -and (git -C $worktree status --porcelain)) { "lane-$Lane has uncommitted changes."; exit 1 }
git fetch -q origin
if ($LASTEXITCODE -ne 0) { 'The fetch failed.'; exit 1 }
git rebase -q "origin/$LaneBranch"
if ($LASTEXITCODE -ne 0) { 'The pull failed.'; exit 1 }
if ($exists -and (git -C $worktree log --oneline "origin/$LaneBranch..HEAD")) { "lane-$Lane has unpushed commits."; exit 1 }

$next = if ($Task) { $Task } else { "$(& $board next | Select-Object -First 1)" }
if ($next -notmatch '^(BL-\d+)') { "No task is ready: $next"; exit 2 }
$id = $Matches[1]
& $board move -Id $id -To Doing
$file = @(Get-ChildItem "$MainCheckout/Tasks/Doing/$id-*.md")
if ($file.Count -ne 1) { "$id did not move to Doing."; exit 1 }
git add -A -- Tasks 2>$null
git commit -q -m "chore(tasks): claim $id for a parallel lane" -m 'Co-Authored-By: Claude <noreply@anthropic.com>'
if ($LASTEXITCODE -ne 0) { 'The commit failed.'; exit 1 }
& "$PSScriptRoot/Push-Board.ps1"
if ($LASTEXITCODE -ne 0) { "THE CLAIM IS NOT PUSHED (exit $LASTEXITCODE): run Push-Board.ps1." }
if ($exists) { git -C $worktree checkout -q -B "subagent/$id" $LaneBranch }
else { git worktree add -q -B "subagent/$id" $worktree $LaneBranch }
if ($LASTEXITCODE -ne 0) { "lane-$Lane could not be switched to $id."; exit 1 }
$scratch = "$(& "$PSScriptRoot/New-Scratch.ps1" -Name $id)"
if ($LASTEXITCODE -ne 0) { $scratch; exit 1 }
"lane-$Lane is on $(git -C $worktree branch --show-current): $worktree"
"Test folder: $scratch"
Get-Content $file[0].FullName -TotalCount 34 -Encoding UTF8
"Doing: $((Get-ChildItem "$MainCheckout/Tasks/Doing/BL-*.md" | ForEach-Object { $_.Name -replace '^(BL-\d+).*', '$1' }) -join ' ')"
exit 0
