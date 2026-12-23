# Lists everything about Snip that exists only on this computer, so it can be retired without losing work. It deletes and pushes nothing.
# What GitHub holds is asked of GitHub itself, so a branch deleted there does not count as pushed.
# Exit codes: 0 nothing found, 1 the check could not run, 2 something was found: deal with each line, then run it again.
param([string]$ClaudeFolder = $(if ($env:CLAUDE_CONFIG_DIR) { $env:CLAUDE_CONFIG_DIR } else { Join-Path $HOME '.claude' }))
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
Set-Location -LiteralPath $MainCheckout
git fetch -q origin
if ($LASTEXITCODE -ne 0) { 'Stopped: GitHub could not be reached, so nothing can be compared with it.'; exit 1 }
$heads = @(git ls-remote origin 'refs/heads/*' 'refs/tags/*' | ForEach-Object { ($_ -split '\s')[0] } | Sort-Object -Unique)
if ($LASTEXITCODE -ne 0 -or -not $heads.Count) { 'Stopped: GitHub gave no list of branches.'; exit 1 }
$known = @($heads | Where-Object { git cat-file -e $_ 2>$null; $LASTEXITCODE -eq 0 })
$found = 0
function Write-Found([string]$Heading, [string[]]$Lines) {
    if (-not $Lines.Count) { "ok     $Heading"; return }
    $script:found += $Lines.Count
    "FOUND  $Heading"
    $Lines | ForEach-Object { "         $_" }
}

$worktrees = @(git worktree list --porcelain | Where-Object { $_ -like 'worktree *' } | ForEach-Object { $_.Substring(9) })
$dirty = foreach ($path in $worktrees) {
    if (-not (Test-Path -LiteralPath $path)) { "$path is listed as a worktree, but is not there"; continue }
    $count = @(git -C $path status --porcelain).Count
    if ($count) { "$path has $count uncommitted or new file(s)" }
}
Write-Found 'uncommitted changes' @($dirty)

# A commit counts as pushed when GitHub has it, or has the same change under another ID, as after a rebase.
$refs = @(git for-each-ref refs/heads --format='%(refname:short)')
$refs += @($worktrees | Where-Object { (Test-Path -LiteralPath $_) -and -not "$(git -C $_ branch --show-current)" } | ForEach-Object { "$(git -C $_ rev-parse HEAD)" })
$onGitHub = @{}
$unpushed = foreach ($ref in $refs) {
    $own = @(git rev-list --no-merges $ref --not $known)
    if (-not $own.Count) { continue }
    $base = if (git rev-parse -q --verify "origin/$LaneBranch") { "origin/$LaneBranch" } else { 'origin/HEAD' }
    $new = @(git cherry $base $ref | Where-Object { $_ -like '+ *' } | ForEach-Object { $_.Substring(2) } | Where-Object { $_ -in $own })
    if (-not $new.Count) { continue }
    if (-not $onGitHub.Count) { git log --format=%s $base | ForEach-Object { $onGitHub[$_] = $true } }
    $same = @($new | Where-Object { $onGitHub["$(git log -1 --format=%s $_)"] }).Count
    "${ref}: $($new.Count) commit(s) GitHub does not have$(if ($same) { "; for $same of them it has one with the same title, so they may be earlier versions" })"
}
Write-Found 'unpushed commits' @($unpushed)
Write-Found 'stashes' @(git stash list)

$doing = @(git ls-tree -r --name-only "origin/$LaneBranch" -- Tasks/Doing 2>$null)
$lanes = foreach ($path in $worktrees) {
    if ((Test-Path -LiteralPath $path) -and "$(git -C $path branch --show-current)" -match 'BL-\d+') {
        $id = $Matches[0]
        if ($doing -like "Tasks/Doing/$id-*") { "$id is still in Doing, in ${path}: finish it, or move it back to Backlog" }
    }
}
Write-Found 'tasks being worked here' @($lanes)

$personal = @('.claude/settings.local.json', 'CLAUDE.local.md' | ForEach-Object { Join-Path $MainCheckout $_ } | Where-Object { Test-Path -LiteralPath $_ })
Write-Found 'personal settings that git ignores' $personal
# Claude Code names a project's folder after its path, with everything but letters and digits turned into dashes.
$projects = Join-Path $ClaudeFolder 'projects'
$name = $MainCheckout -replace '[^A-Za-z0-9]', '-'
$memory = @(if (Test-Path -LiteralPath $projects) {
        Get-ChildItem -LiteralPath $projects -Directory | Where-Object { $_.Name -eq $name -or $_.Name -like "$name-*" } |
            ForEach-Object { Join-Path $_.FullName 'memory' } | Where-Object { Test-Path -LiteralPath $_ } |
            ForEach-Object { Get-ChildItem -LiteralPath $_ -File | Where-Object { $_.Name -ne 'MEMORY.md' } | ForEach-Object FullName }
    })
Write-Found "Claude's memory (move what matters into CLAUDE.md)" $memory
$beside = @(Get-ChildItem -LiteralPath (Split-Path $MainCheckout -Parent) -Directory | Where-Object { $_.Name -like "$(Split-Path $MainCheckout -Leaf).*" -and $_.FullName -notin $LanesRoot, $ScratchRoot -and ($_.FullName -replace '\\', '/') -notin @($worktrees -replace '\\', '/') } | ForEach-Object FullName)
Write-Found 'other folders beside the checkout: look inside' $beside

if ($found) { "$found thing(s) found. Nothing was changed."; exit 2 }
'Nothing about Snip exists only here. Before the computer goes, sign out of GitHub (gh auth logout) and Claude (/logout).'
exit 0
