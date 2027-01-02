# Brings the main checkout up to date with GitHub at the start of a session, and says what is new since the last one.
# It only moves the current branch forward. With uncommitted changes, unpushed commits that GitHub's branch does not hold, or no
# connection it changes no file, says why, and leaves the decision to the session.
# Exit codes: 0 up to date (or only ahead, with commits to push), 1 could not fetch, 2 not updated: the message says why.
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/../../hooks/ToolsOff.ps1"
if (Test-ToolsOff) { "NOT UPDATED: our tools are switched off by the file $(Get-ToolsOffPath); pull by hand."; exit 0 }
if (Test-HookOffLine $PSCommandPath) { "NOT UPDATED: this script failed three times in a row and stays off until it changes or you delete $(Get-HookFailurePath $PSCommandPath); pull by hand."; exit 0 }
# Only a fault of the script counts: no connection or a checkout it must not move is an answer.
trap { Add-HookFailure $PSCommandPath; "NOT UPDATED: this script failed: $($_.Exception.Message)"; exit 0 }
. "$PSScriptRoot/LanePaths.ps1"
Set-Location -LiteralPath $MainCheckout
$branch = "$(git branch --show-current)"
if (-not $branch) { 'NOT UPDATED: the main checkout is on no branch.'; exit 2 }
git fetch -q --prune origin
if ($LASTEXITCODE -ne 0) { 'NOT UPDATED: GitHub could not be reached, so this checkout may be old.'; exit 1 }
git rev-parse -q --verify "refs/remotes/origin/$branch" | Out-Null
if ($LASTEXITCODE -ne 0) { "NOT UPDATED: $branch is not on GitHub."; exit 2 }
$behind = [int]"$(git rev-list --count "HEAD..origin/$branch")"
$ahead = [int]"$(git rev-list --count "origin/$branch..HEAD")"
if ($behind) {
    if (git status --porcelain) { "NOT UPDATED: $behind new commit(s) on $branch, but the main checkout has uncommitted changes:"; git status --short; exit 2 }
    if ($ahead) { "NOT UPDATED: $branch has $ahead unpushed commit(s) here and $behind new one(s) on GitHub: rebase the unpushed ones."; exit 2 }
    $old = "$(git rev-parse HEAD)"
    git merge -q --ff-only "origin/$branch"
    if ($LASTEXITCODE -ne 0) { "NOT UPDATED: $branch could not be moved forward."; exit 2 }
    "Pulled $behind new commit(s) on ${branch}, the newest first:"
    git log --oneline -20 "$old..HEAD"
}
else { "$branch is up to date with GitHub." }
if ($ahead) { "$ahead commit(s) here are not on GitHub yet: push them." }
Reset-HookFailure $PSCommandPath
if ($branch -ne $LaneBranch) { "The task board and the lanes use $LaneBranch, not ${branch}: git switch $LaneBranch." }
exit 0
