# Finds this checkout's folders and the platform's PowerShell, so no lane script names a path of one computer.
# Dot-sourced by every script in this folder, from the main checkout or from a lane's worktree:
#   $MainCheckout  the main checkout, whatever folder the repository was cloned into
#   $LanesRoot     <checkout>.lanes, which holds lane-1, lane-2 and so on
#   $ScratchRoot   <checkout>.scratch, which holds the test folders
#   $PowerShellExe powershell on Windows, pwsh elsewhere
Remove-Item Env:GIT_DIR, Env:CLAUDE_PROJECT_DIR -ErrorAction SilentlyContinue
$TestPlatform = $false
. "$PSScriptRoot/../../../DarkFactory/Platform.ps1"
$commonGitDir = "$(git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir)".Trim()
if ((Split-Path $commonGitDir -Leaf) -ne '.git') { Write-Output "Cannot find the main checkout from $PSScriptRoot."; exit 1 }
$MainCheckout = [IO.Path]::GetFullPath((Split-Path $commonGitDir -Parent))
$LanesRoot = "$MainCheckout.lanes"
$ScratchRoot = "$MainCheckout.scratch"
$PowerShellExe = Get-FactoryPowerShellExe
$LaneBranch = 'work/dark-factory'
$LaneLock = Join-Path $LanesRoot 'subagent-integrate.lock'

function Invoke-LaneBoard {
    # Runs the board script of the current directory's checkout in its own process.
    & $PowerShellExe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/task-board/task-board.ps1 @args
}
