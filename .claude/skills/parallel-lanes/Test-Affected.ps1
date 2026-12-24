# Verifies a subagent's worktree before it commits: builds the whole solution with warnings as errors, checks the
# format of the changed files, and runs the fast tests of every test project the change can affect. The change is everything since the
# merge base with origin/work/dark-factory: commits, uncommitted edits and new files.
# The selection is DarkFactory/AffectedTests.ps1's own: it follows project references, and picks every test project
# when a shared build file or a .csproj changed.
# -ListOnly prints the selection and runs nothing.
# Exit codes: 0 passed, 3 the selection failed, 4 build failed, 5 tests failed or a project gave no result, 8 format.
param([Parameter(Mandatory = $true)][string]$Worktree, [switch]$ListOnly)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
$env:MSBUILDDISABLENODEREUSE = '1'
Remove-Item Env:GIT_DIR, Env:PYTHONIOENCODING, Env:DOTNET_ROOT -ErrorAction SilentlyContinue
Set-Location -LiteralPath $Worktree
$name = Split-Path $Worktree -Leaf
$temp = [IO.Path]::GetTempPath()

# A commit object holding the worktree as it is, made through a private index: no branch, index or file changes.
$index = Join-Path $temp "affected-$name-$PID.index"
try {
    $env:GIT_INDEX_FILE = $index
    git read-tree HEAD
    # A file git cannot read makes it stage nothing, and an empty change would pass with no test run. One that is only
    # busy for a moment is tried again.
    foreach ($attempt in 1..3) {
        $staging = @(git add -A 2>&1 | ForEach-Object { "$_" })
        if ($LASTEXITCODE -eq 0) { break }
        if ($attempt -eq 3) { 'Could not stage the worktree, so nothing was checked:'; $staging | Where-Object { $_ -match '(error|fatal):' }; exit 3 }
        Start-Sleep -Seconds 2
    }
    $tree = "$(git write-tree)".Trim()
}
finally { Remove-Item Env:GIT_INDEX_FILE; Remove-Item -LiteralPath $index -ErrorAction SilentlyContinue }
$snapshot = if ($tree) { "$(git commit-tree $tree -p HEAD -m 'worktree snapshot')".Trim() }
if (-not $snapshot) { 'Could not snapshot the worktree.'; exit 3 }

# The selector compares with HEAD; point it at the snapshot instead.
$source = [IO.File]::ReadAllText((Join-Path $Worktree 'DarkFactory/AffectedTests.ps1'))
$old = '"$Base...HEAD" 2>$null'
if ($source.Split([string[]]@($old), 'None').Count -ne 2) { 'AffectedTests.ps1 has changed: update this script.'; exit 3 }
$TestAffectedTests = $false; $TestFlakyTests = $false
. ([scriptblock]::Create($source.Replace($old, "`"`$Base...$snapshot`" 2>`$null")))
$affected = Get-AffectedTestProjects -Repo $Worktree -Base 'origin/work/dark-factory'
"Selected $($affected.Why)"
if ($ListOnly) { $affected.Projects; exit 0 }

$log = Join-Path $temp "affected-$name.log"
dotnet build -warnaserror -v q -nologo *> $log
if ($LASTEXITCODE -ne 0) { "Build failed (full log $log):"; Select-String $log -Pattern 'error' | Select-Object -First 15 | ForEach-Object Line; exit 4 }
'Build clean.'

# The format check covers the C# files the change adds or edits (Stewart's decision, 2026-12-22), and the whole
# solution when a project, build or formatting-rule file changed, or when the list is too long for a command line.
# CI does not check the format, so the whole solution is checked before each merge to master.
$changed = @(git diff --name-only --no-renames --diff-filter=d "origin/work/dark-factory...$snapshot")
$formatAll = $affected.All -or $LASTEXITCODE -ne 0 -or @($changed | Where-Object { $_ -match '(?i)(\.(csproj|props|targets|slnx|globalconfig)|(^|/)\.editorconfig)$' }).Count
$formatFiles = @($changed | Where-Object { $_ -match '(?i)\.cs$' })
if (($formatFiles -join ' ').Length -gt 20000) { $formatAll = $true }
$formatArguments = @('format', '--no-restore', '--verify-no-changes')
if (-not $formatAll) { $formatArguments += @('--include') + $formatFiles }
$formatScope = if ($formatAll) { 'the whole solution' } else { "$($formatFiles.Count) changed C# files" }
# The format check and the tests only read the build, so they run side by side; both are always reported.
$formatLog = Join-Path $temp "affected-$name-format.log"
$format = if ($formatAll -or $formatFiles.Count) { Start-Process dotnet -ArgumentList $formatArguments -WorkingDirectory $Worktree -PassThru -NoNewWindow -RedirectStandardOutput $formatLog -RedirectStandardError "$formatLog.err" }
if ($format) { $null = $format.Handle }
$failed = 0
if (-not $affected.Projects.Count) { 'No test project is affected.' }
else {
    $folders = Get-RepoProjectFolders $Worktree
    $solution = Join-Path $temp "affected-$name.slnx"
    $lines = @('<Solution>') + @($affected.Projects | ForEach-Object { "<Project Path=`"$(Join-Path $Worktree "$($folders[$_])/$_.csproj")`" />" }) + '</Solution>'
    [IO.File]::WriteAllLines($solution, $lines)
    # Results come from the .trx files: the console output of projects running side by side can split a result line.
    $results = Join-Path $temp "affected-$name-results"
    Remove-Item -LiteralPath $results -Recurse -Force -ErrorAction SilentlyContinue
    dotnet test $solution --no-build --filter 'TestCategory!=Integration' --blame-hang-timeout 10m --logger trx --results-directory $results -nologo *> $log
    $code = $LASTEXITCODE
    $passed = @(Get-ChildItem -LiteralPath $results -Recurse -Filter *.trx -ErrorAction SilentlyContinue | ForEach-Object {
        $run = ([xml][IO.File]::ReadAllText($_.FullName)).TestRun
        $counts = $run.ResultSummary.Counters
        if ($run.ResultSummary.outcome -eq 'Completed' -and [int]$counts.passed -gt 0 -and [int]$counts.failed -eq 0) {
            [IO.Path]::GetFileNameWithoutExtension(@($run.TestDefinitions.UnitTest)[0].storage)
        }
    } | Sort-Object -Unique)
    $missing = @($affected.Projects | Where-Object { $_ -notin $passed })
    if ($code -ne 0 -or $missing.Count) {
        "Tests failed (full log $log). Not passed: $($missing -join ', ')"
        Select-String $log -Pattern '^\s+Failed |Failed!|error|aborted' | Select-Object -First 25 | ForEach-Object Line
        $failed = 5
    }
    else { "Passed: all $($passed.Count) affected test projects." }
}
if (-not $format) { 'No C# file changed, so there is no format to check.'; exit $failed }
$format.WaitForExit()
if ($format.ExitCode -ne 0) {
    "Format check failed on $formatScope (full log $formatLog):"
    Get-Content $formatLog, "$formatLog.err" | Select-Object -First 15
    if (-not $failed) { $failed = 8 }
}
else { "Format clean: $formatScope." }
exit $failed
