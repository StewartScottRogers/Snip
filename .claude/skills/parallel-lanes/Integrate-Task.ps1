# Rebases a subagent's committed work onto origin/work/dark-factory, builds it, runs the fast tests its
# changes can affect and pushes it. One caller at a time; the lock is freed even if the caller dies.
# Exit codes: 0 pushed, 2 uncommitted changes, 3 rebase conflict (rebase aborted), 4 build failed,
# 5 tests failed or a project gave no result, 6 push refused, 7 another caller held the lock for 8 minutes: run it again.
param([Parameter(Mandatory = $true)][string]$Worktree)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
. "$PSScriptRoot/TestResults.ps1"
$branch = $LaneBranch
$env:MSBUILDDISABLENODEREUSE = '1'
Remove-Item Env:GIT_DIR, Env:PYTHONIOENCODING, Env:DOTNET_ROOT -ErrorAction SilentlyContinue
Set-Location -LiteralPath $Worktree
if (git status --short) { 'Uncommitted changes: commit or remove them first.'; git status --short; exit 2 }

$lock = $null
$deadline = (Get-Date).AddMinutes(8)
# First come, first served: a ticket holds when its caller first asked, and keeps the place for 3 minutes after an exit 7.
# A ticket not renewed for 3 minutes counts as abandoned, so a caller that died holds up nobody for longer.
$queue = Join-Path $LanesRoot 'integrate-queue'
New-Item -ItemType Directory -Force $queue | Out-Null
$ticket = Join-Path $queue "$(Split-Path $Worktree -Leaf).ticket"
function Test-LiveTicket([string]$Path) { (Test-Path -LiteralPath $Path) -and [IO.File]::GetLastWriteTimeUtc($Path) -gt [DateTime]::UtcNow.AddMinutes(-3) }
function Get-FirstTicket {
    Get-ChildItem -LiteralPath $queue -Filter '*.ticket' | Where-Object { Test-LiveTicket $_.FullName } |
        Sort-Object { try { [long][IO.File]::ReadAllText($_.FullName) } catch { [long]::MaxValue } }, Name | Select-Object -First 1 -ExpandProperty FullName
}
if (-not (Test-LiveTicket $ticket)) { [IO.File]::WriteAllText($ticket, "$([DateTime]::UtcNow.Ticks)") }
while (-not $lock) {
    try { [IO.File]::SetLastWriteTimeUtc($ticket, [DateTime]::UtcNow) } catch { }
    if ((Get-FirstTicket) -eq $ticket) {
        try { $lock = [IO.File]::Open($LaneLock, 'OpenOrCreate', 'ReadWrite', 'None') } catch { }
    }
    if (-not $lock) { if ((Get-Date) -gt $deadline) { 'The lock is still held. Run this again within 3 minutes to keep your place.'; exit 7 }; Start-Sleep -Seconds 5 }
}
Remove-Item -LiteralPath $ticket -ErrorAction SilentlyContinue
try {
    # Board pushes do not take the lock. When one moves the branch during the tests, the work is rebased onto it and pushed without
    # testing again, because only files under Tasks/ differ from what was tested. Any other difference is tested again.
    $tested = $null; $testRuns = 0
    foreach ($attempt in 1..20) {
        git fetch -q origin
        git rebase -q "origin/$branch"
        if ($LASTEXITCODE -ne 0) {
            'Rebase conflict in:'; git diff --name-only --diff-filter=U
            git rebase --abort
            exit 3
        }
        Invoke-LaneBoard dedupe -Since "origin/$branch"
        # The worktree was clean at the start, so everything changed here is dedupe's: task files and references to them.
        if (git status --short) { git add -A; git commit -q -m 'chore(tasks): renumber a task ID another change took first' }

        $changed = @(git diff --name-only "origin/$branch...HEAD")
        $code = @($changed | Where-Object { $_ -notmatch '^(Tasks|Documentation)/|\.md$' })
        $same = $tested -and -not @(git diff --name-only $tested HEAD | Where-Object { $_ -notlike 'Tasks/*' }).Count -and $LASTEXITCODE -eq 0
        if ($code.Count -and -not $same) {
            if ($testRuns -ge 3) { exit 6 }
            $testRuns++
            $log = Join-Path ([IO.Path]::GetTempPath()) "integrate-$(Split-Path $Worktree -Leaf).log"
            dotnet build -warnaserror -v q -nologo *> $log
            if ($LASTEXITCODE -ne 0) { 'Build failed:'; Select-String $log -Pattern 'error' | Select-Object -First 15 | ForEach-Object Line; exit 4 }
            # A change inside one upstream reaches that upstream, the hosts and the composition; any other reaches all.
            $projects = @(git ls-files '*.UnitTests.csproj' ':!Audit/Tools/Fixtures')
            if (-not ($code | Where-Object { $_ -notmatch '^(Original|Conformance)/' })) {
                $areas = @($code | ForEach-Object { ($_ -split '/')[1] } | Sort-Object -Unique)
                $projects = @($projects | Where-Object { $p = $_ -split '/'; $p[0] -in 'Hosts', 'CommandLine' -or $p[1] -in $areas -or $p[1] -eq 'Harness' })
            }
            "Testing $($projects.Count) projects."
            $files = Join-Path ([IO.Path]::GetTempPath()) "integrate-$(Split-Path $Worktree -Leaf)"
            $tests = Invoke-FastTests -Projects @($projects | ForEach-Object { Join-Path $Worktree $_ }) -Solution "$files.slnx" -Log $log -Results "$files-results"
            if ($tests.Code -ne 0 -or $tests.Missing.Count) {
                "Tests failed (full log $log):"
                if ($tests.Missing.Count) { "No passed result: $($tests.Missing -join ', ')" }
                Select-String $log -Pattern '^\s+Failed |Failed!|error|aborted' | Select-Object -First 25 | ForEach-Object Line
                exit 5
            }
            if ($tests.NoTests.Count) { "No fast test to run here: $($tests.NoTests -join ', ')" }
            "Passed: $($tests.Passed.Count) assemblies."
        }
        $tested = "$(git rev-parse HEAD)"
        git push -q origin "HEAD:$branch"
        if ($LASTEXITCODE -eq 0) { "Pushed $(git rev-parse --short HEAD) to $branch."; exit 0 }
        "Push refused (attempt $attempt); trying again on the newer $branch."
    }
    exit 6
}
finally { $lock.Dispose() }
