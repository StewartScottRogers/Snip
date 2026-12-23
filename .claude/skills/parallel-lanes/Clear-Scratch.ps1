# Deletes finished test folders from <checkout>.scratch: the only thing that may delete there. Without -Delete it only shows what it would do.
# A folder goes when its task is in Done on origin/work/dark-factory, or when it is more than -Days days old.
# It stays while its task is in Doing or a lane's worktree is on its branch, and always when it has no valid marker file.
# Links are removed, never followed. If git cannot say which tasks are running, nothing is deleted.
# Exit codes: 0 done, 1 stopped before deleting anything, 2 a folder could not be deleted completely.
param([switch]$Delete, [ValidateRange(1, 3650)][int]$Days = 7, [string]$Root, [string]$Checkout)
. "$PSScriptRoot/LanePaths.ps1"
if (-not $Root) { $Root = $ScratchRoot }
if (-not $Checkout) { $Checkout = $MainCheckout }
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Root -PathType Container)) { "Nothing to do: $Root does not exist."; exit 0 }
$rootItem = Get-Item -LiteralPath $Root -Force
if ($rootItem.Name -notlike '*.scratch') { "Stopped: $Root is not a .scratch folder."; exit 1 }
if ($rootItem.Attributes -band [IO.FileAttributes]::ReparsePoint) { "Stopped: $Root is a link."; exit 1 }

$ErrorActionPreference = 'Continue'
git -C $Checkout fetch -q origin 2>$null
if ($LASTEXITCODE -ne 0) { 'Stopped: git could not fetch the board.'; exit 1 }
$board = @(git -C $Checkout ls-tree -r --name-only origin/work/dark-factory -- Tasks)
if ($LASTEXITCODE -ne 0 -or $board.Count -eq 0) { 'Stopped: git could not read the board.'; exit 1 }
$worktrees = @(git -C $Checkout worktree list --porcelain)
if ($LASTEXITCODE -ne 0) { 'Stopped: git could not list the lanes.'; exit 1 }
$ErrorActionPreference = 'Stop'

$running = @{}; $done = @{}
foreach ($path in $board) {
    if ($path -match '^Tasks/Doing/(BL-\d+)-') { $running[$Matches[1]] = 'its task is running' }
    elseif ($path -match '^Tasks/Done/(?:.*/)?(BL-\d+)-[^/]*$') { $done[$Matches[1]] = $true }
}
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $Checkout 'Tasks/Doing') -Filter 'BL-*.md') { if ($file.Name -match '^(BL-\d+)-') { $running[$Matches[1]] = 'its task is running' } }
foreach ($line in $worktrees) { if ($line -match '^branch refs/heads/subagent/(BL-\d+)$' -and -not $running[$Matches[1]]) { $running[$Matches[1]] = 'a lane is still on its branch' } }

$failed = 0
foreach ($folder in Get-ChildItem -LiteralPath $Root -Directory -Force | Sort-Object Name) {
    $name = $folder.Name
    if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { "keep    $name  (a link)"; continue }
    $marker = Join-Path $folder.FullName '.snip-scratch.json'
    $created = $null
    try {
        $item = Get-Item -LiteralPath $marker -Force
        if (-not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -and $item.Length -lt 4096) {
            $text = [IO.File]::ReadAllText($marker)
            $data = $text | ConvertFrom-Json
            if ($data.name -ceq $name -and $data.madeBy -ceq 'Claude Code') {
                # PowerShell 7 has already read the date; Windows PowerShell leaves it as text.
                $created = if ($data.created -is [DateTime]) { $data.created.ToUniversalTime() } else { [DateTime]::ParseExact(([string]$data.created), "yyyy-MM-dd'T'HH:mm:ss'Z'", [Globalization.CultureInfo]::InvariantCulture, 'AssumeUniversal, AdjustToUniversal') }
            }
        }
    } catch { $created = $null }
    if ($null -eq $created) { "keep    $name  (no valid marker file)"; continue }

    $task = if ($name -match '^(BL-\d+)(?![0-9])') { $Matches[1] } else { '' }
    $age = [math]::Floor(([DateTime]::UtcNow - $created).TotalDays)
    if ($task -and $running[$task]) { "keep    $name  ($($running[$task]))"; continue }
    if ($task -and $done[$task]) { $why = 'its task is done' }
    elseif (([DateTime]::UtcNow - $created).TotalDays -gt $Days) { $why = "$age days old" }
    else { "keep    $name  ($age days old)"; continue }

    if (-not $Delete) { "would delete  $name  ($why)"; continue }
    # rd and rm remove a link inside the folder without entering it; \\?\ lets rd reach names and paths Windows otherwise refuses.
    if (Test-FactoryOnWindows) { & "$env:SystemRoot\System32\cmd.exe" /d /c "rd /s /q ""\\?\$($folder.FullName)"" 2>nul" | Out-Null }
    else { & rm -rf -- $folder.FullName 2>$null }
    if (Test-Path -LiteralPath $folder.FullName) {
        $failed++
        # Put the marker back, so the rest can go next time.
        if (-not (Test-Path -LiteralPath $marker)) { [IO.File]::WriteAllText($marker, $text) }
        "FAILED  $name  (part of it is in use or protected; try again later)"
    } else { "deleted $name  ($why)" }
}
if (-not $Delete) { 'Nothing was deleted: run it again with -Delete.' }
if ($failed) { exit 2 }
exit 0
