# Proves the scripts in this folder work on any computer: it clones a small stand-in repository into a temporary folder with another name
# and a space in its path, then runs them there from the main checkout and from a lane. It touches no real checkout and no network.
# Run it on each platform after changing a script here. Exit codes: 0 every check passed, 1 one failed.
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot/LanePaths.ps1"
$source = [IO.Path]::GetFullPath("$PSScriptRoot/../../..")
$base = Join-Path ([IO.Path]::GetTempPath()) "lane scripts $PID"
$origin = Join-Path $base 'origin.git'; $clone = Join-Path $base 'My Copy'; $lane = Join-Path "$clone.lanes" 'lane-3'
$script:failed = 0
function Test-That([string]$Name, [bool]$Ok, $Detail = '') {
    if ($Ok) { "PASS $Name"; return }
    $script:failed++; "FAIL $Name"; $Detail | ForEach-Object { "     $_" }
}
function Invoke-Script([string]$From, [string]$Name, [string[]]$With = @()) {
    $script:out = @(& $PowerShellExe -NoProfile -ExecutionPolicy Bypass -File "$From/.claude/skills/parallel-lanes/$Name.ps1" @With 2>&1 | ForEach-Object { "$_" }); $script:code = $LASTEXITCODE
}
$utf8 = New-Object Text.UTF8Encoding $false
$variables = @{ GIT_AUTHOR_NAME = 'Test'; GIT_AUTHOR_EMAIL = 'test@example.invalid'; GIT_COMMITTER_NAME = 'Test'; GIT_COMMITTER_EMAIL = 'test@example.invalid'; GIT_CONFIG_GLOBAL = (Join-Path $base 'gitconfig'); GIT_CONFIG_NOSYSTEM = '1' }
# The scripts name their logs after the lane, so a real lane-3 must not share a temporary folder with this one.
foreach ($key in 'TEMP', 'TMP', 'TMPDIR') { $variables[$key] = Join-Path $base 'temp' }
$saved = @{}; foreach ($key in $variables.Keys) { $saved[$key] = [Environment]::GetEnvironmentVariable($key) }
try {
    New-Item -ItemType Directory $base, (Join-Path $base 'temp') | Out-Null
    foreach ($key in $variables.Keys) { [Environment]::SetEnvironmentVariable($key, $variables[$key]) }
    [IO.File]::WriteAllText($variables.GIT_CONFIG_GLOBAL, "[core]`n`tautocrlf = false`n`tlongpaths = true`n[safe]`n`tdirectory = *`n", $utf8)
    git init -q --bare $origin; git -C $origin symbolic-ref HEAD refs/heads/master
    $seed = Join-Path $base 'seed'; git init -q $seed; git -C $seed symbolic-ref HEAD refs/heads/master
    foreach ($folder in '.claude/skills/parallel-lanes', '.claude/skills/task-board', 'DarkFactory') {
        New-Item -ItemType Directory -Force "$seed/$folder" | Out-Null; Copy-Item "$source/$folder/*" "$seed/$folder" -Recurse
    }
    foreach ($state in 'Backlog', 'Doing', 'Blocked', 'Deferred', 'Done') { New-Item -ItemType Directory -Force "$seed/Tasks/$state" | Out-Null; [IO.File]::WriteAllText("$seed/Tasks/$state/README.md", "# $state`n") }
    foreach ($task in @('BL-001', 'Done'), @('BL-002', 'Backlog')) {
        $text = "---`nid: $($task[0])`ntitle: A task`npriority: Normal`nassignee: Claude`npipeline: direct`ndepends-on: []`ntouches: [Documentation]`nrequirement: none`ncreated: 2026-12-01`ncompleted:`n---`n# $($task[0]) - A task`n`n## Goal`n`nSomething.`n`n## Context`n`nNone.`n`n## Acceptance criteria`n`n- [x] It works.`n`n## Notes`n`n## Log`n`n- 2026-12-01: Created.`n"
        [IO.File]::WriteAllText("$seed/Tasks/$($task[1])/$($task[0])-a-task.md", $text, $utf8)
    }
    git -C $seed add -A; git -C $seed commit -q -m 'test: seed'; git -C $seed push -q $origin master master:work/dark-factory
    git clone -q $origin $clone
    $claude = Join-Path $base 'claude'; $memory = Join-Path $claude "projects/$($clone -replace '[^A-Za-z0-9]', '-')/memory"

    Invoke-Script $clone 'Claim-Lane' @('-Lane', '3', '-Task', 'BL-002')
    Test-That 'a claim on another branch is refused' ($code -eq 1 -and "$out" -match 'git switch') $out
    git -C $clone switch -q work/dark-factory
    Invoke-Script $clone 'Test-Retirement' @('-ClaudeFolder', $claude)
    Test-That 'a fresh clone may be retired' ($code -eq 0) $out
    Invoke-Script $clone 'Claim-Lane' @('-Lane', '3', '-Task', 'BL-002')
    Test-That 'a claim creates the lane and its test folder' ($code -eq 0 -and "$(git -C $lane branch --show-current)" -eq 'subagent/BL-002' -and (Test-Path "$clone.scratch/BL-002/.snip-scratch.json")) $out
    Test-That 'the claim is pushed' ($code -eq 0 -and "$(git -C $origin ls-tree -r --name-only work/dark-factory)" -match 'Tasks/Doing/BL-002') $out
    Invoke-Script $lane 'Wait-FreeLane' @('-Lanes', '3', '-GraceSeconds', '0', '-PollSeconds', '1', '-TimeoutMinutes', '0')
    Test-That 'waiting for a free lane can time out' ($code -eq 2) $out
    $finish = Join-Path $base 'finish'; git clone -q -b work/dark-factory $origin $finish
    $wait = Start-Job { param($exe, $script) & $exe -NoProfile -ExecutionPolicy Bypass -File $script -Lanes 3 -GraceSeconds 2 -PollSeconds 1 -TimeoutMinutes 2; "exit $LASTEXITCODE" } -ArgumentList $PowerShellExe, "$lane/.claude/skills/parallel-lanes/Wait-FreeLane.ps1"
    Start-Sleep -Seconds 8
    Test-That 'a lane at work is not called free' ($wait.State -eq 'Running') (Receive-Job $wait -Keep)
    git -C $finish mv (git -C $finish ls-files 'Tasks/Doing/BL-002*') Tasks/Done/; git -C $finish commit -q -m 'test: finish'; git -C $finish push -q origin HEAD
    Wait-Job $wait -Timeout 60 | Out-Null; $out = @(Receive-Job $wait); Remove-Job $wait -Force
    Test-That 'a finished lane is called free' ("$out" -match 'FREE lane 3: BL-002' -and "$out" -match 'exit 0') $out
    git -C $finish revert --no-edit HEAD 2>&1 | Out-Null; git -C $finish push -q origin HEAD
    Invoke-Script $lane 'Publish-Lanes' @('-Once')
    $status = "$(git -C $origin show board:status.json)" | ConvertFrom-Json
    Test-That 'the lane status is published' ($status.lanes.Count -eq 1 -and $status.lanes[0].lane -eq 3 -and $status.lanes[0].task -eq 'BL-002' -and $status.lanes[0].title -eq 'A task') $out
    New-Item -ItemType Directory "$lane/Documentation" | Out-Null; [IO.File]::WriteAllText("$lane/Documentation/note.md", "A note.`n")
    Invoke-Script $lane 'Integrate-Task' @('-Worktree', $lane)
    Test-That 'uncommitted work is not integrated' ($code -eq 2) $out
    git -C $lane add -A; git -C $lane commit -q -m 'docs: add a note'
    Invoke-Script $lane 'Integrate-Task' @('-Worktree', $lane)
    Test-That 'a lane pushes its work' ($code -eq 0 -and "$(git -C $origin show work/dark-factory:Documentation/note.md)" -eq 'A note.') $out

    # The start of a session: GitHub moved on, then the checkout has work of its own.
    git -C $clone checkout -q -B work/dark-factory origin/work/dark-factory
    $second = Join-Path $base 'second'; git clone -q -b work/dark-factory $origin $second
    $push = { param($name) [IO.File]::WriteAllText("$second/$name", 'x'); git -C $second add -A; git -C $second commit -q -m "test: add $name"; git -C $second push -q origin HEAD }
    & $push 'first.md'; Invoke-Script $clone 'Update-Checkout'
    Test-That 'a session starts on the newest commit' ($code -eq 0 -and (Test-Path "$clone/first.md") -and "$out" -match 'Pulled \d+ new' -and "$out" -match 'test: add first.md') $out
    Invoke-Script $clone 'Update-Checkout'
    Test-That 'an up-to-date checkout is left alone' ($code -eq 0 -and "$out" -match 'is up to date') $out
    & $push 'second.md'; [IO.File]::WriteAllText("$clone/mine.md", 'mine'); Invoke-Script $clone 'Update-Checkout'
    Test-That 'uncommitted work stops the pull and is kept' ($code -eq 2 -and "$out" -match 'NOT UPDATED' -and -not (Test-Path "$clone/second.md") -and [IO.File]::ReadAllText("$clone/mine.md") -eq 'mine') $out
    git -C $clone add mine.md; git -C $clone commit -q -m 'test: mine'; $mine = "$(git -C $clone rev-parse HEAD)"; Invoke-Script $clone 'Update-Checkout'
    Test-That 'unpushed commits stop the pull and are kept' ($code -eq 2 -and "$out" -match '1 unpushed' -and "$(git -C $clone rev-parse HEAD)" -eq $mine) $out
    git -C $clone reset -q --hard origin/work/dark-factory
    git -C $clone remote set-url origin "$origin.gone"; Invoke-Script $clone 'Update-Checkout'; git -C $clone remote set-url origin $origin
    Test-That 'no connection is said' ($code -eq 1 -and "$out" -match 'could not be reached') $out

    # A stand-in dotnet counts the test runs, and during the first one another push moves the branch, as a claim or another lane does.
    $tools = Join-Path $base 'tools'; New-Item -ItemType Directory $tools | Out-Null; $path = $env:PATH
    $other = Join-Path $base 'other'; git clone -q -b work/dark-factory $origin $other
    [IO.File]::WriteAllText("$tools/dotnet.ps1", 'if ($args[0] -ne "test") { exit 0 }; Add-Content "$PSScriptRoot/runs.txt" "run"; if (Test-Path "$PSScriptRoot/move.txt") { $file = [IO.File]::ReadAllText("$PSScriptRoot/move.txt"); Remove-Item "$PSScriptRoot/move.txt"; $repo = Join-Path $PSScriptRoot "../other"; git -C $repo pull -q --rebase; New-Item -ItemType Directory -Force (Split-Path "$repo/$file") | Out-Null; Set-Content "$repo/$file" "moved"; git -C $repo add -A; git -C $repo commit -q -m "test: move the branch"; git -C $repo push -q origin HEAD }; exit 0')
    if (Test-FactoryOnWindows) { [IO.File]::WriteAllText("$tools/dotnet.cmd", "@$PowerShellExe -NoProfile -ExecutionPolicy Bypass -File ""%~dp0dotnet.ps1"" %*`r`n") }
    else { [IO.File]::WriteAllText("$tools/dotnet", "#!/bin/sh`nexec pwsh -NoProfile -File ""`$(dirname ""`$0"")/dotnet.ps1"" ""`$@""`n"); & chmod +x "$tools/dotnet" }
    foreach ($case in @('Tasks/README.md', 1, 'a board push during the tests does not test again'), @('Shared/Other.cs', 2, 'a code push during the tests tests again')) {
        New-Item -ItemType Directory -Force "$lane/Shared" | Out-Null; [IO.File]::WriteAllText("$lane/Shared/Mine$($case[1]).cs", "// $($case[1])`n"); git -C $lane add -A; git -C $lane commit -q -m 'test: change code'
        [IO.File]::WriteAllText("$tools/move.txt", $case[0]); [IO.File]::WriteAllText("$tools/runs.txt", '')
        $env:PATH = "$tools$([IO.Path]::PathSeparator)$path"
        try { Invoke-Script $lane 'Integrate-Task' @('-Worktree', $lane) } finally { $env:PATH = $path }
        $runs = @(Get-Content "$tools/runs.txt" | Where-Object { $_ }).Count; $files = "$(git -C $origin ls-tree -r --name-only work/dark-factory)"
        Test-That $case[2] ($code -eq 0 -and $runs -eq $case[1] -and -not (Test-Path "$tools/move.txt") -and $files -match "Shared/Mine$($case[1])" -and $files -match [regex]::Escape($case[0]) -and "$out" -match 'Push refused') (@("$runs test runs") + $out)
    }
    git -C $clone pull -q --rebase

    # The test folders: made and cleared from the lane, whose main checkout they belong to.
    $scratch = "$clone.scratch"; $outside = Join-Path $base 'outside'; New-Item -ItemType Directory $outside | Out-Null; [IO.File]::WriteAllText("$outside/keep.txt", 'precious')
    $made = foreach ($name in 'BL-001', 'old', 'young', 'renamed', 'locked') { Invoke-Script $lane 'New-Scratch' @('-Name', $name); $code }
    Test-That 'test folders are made' (-not ($made -ne 0) -and (Test-Path "$scratch/young")) $out
    $refused = foreach ($name in '..', 'a/b', 'x.', ' ') { Invoke-Script $lane 'New-Scratch' @('-Name', $name); $code }
    Test-That 'names that leave the folder are refused' (-not ($refused -ne 1) -and $refused.Count -eq 4) $refused
    foreach ($name in 'BL-002', 'old', 'renamed', 'locked') {
        $marker = "$scratch/$name/.snip-scratch.json"; $text = [IO.File]::ReadAllText($marker) -replace '\d{4}-\d\d-\d\dT[\d:]+Z', [DateTime]::UtcNow.AddDays(-9).ToString('yyyy-MM-ddTHH:mm:ssZ')
        [IO.File]::WriteAllText($marker, ($text -creplace 'renamed', 'other'))
    }
    New-Item -ItemType Directory "$scratch/unmarked", "$scratch/old/sub" | Out-Null
    $kind = if (Test-FactoryOnWindows) { 'Junction' } else { 'SymbolicLink' }
    New-Item -ItemType $kind -Path "$scratch/link" -Target $outside | Out-Null; New-Item -ItemType $kind -Path "$scratch/old/sub/link" -Target $outside | Out-Null
    [IO.File]::WriteAllText("$scratch/old/readonly.txt", 'x'); (Get-Item "$scratch/old/readonly.txt").IsReadOnly = $true
    $everything = 'BL-001 BL-002 link locked old renamed unmarked young'
    $names = { (Get-ChildItem -LiteralPath $scratch -Force | ForEach-Object Name | Sort-Object) -join ' ' }
    Invoke-Script $lane 'Clear-Scratch'
    Test-That 'without -Delete nothing is deleted' ($code -eq 0 -and (& $names) -eq $everything) $out
    Invoke-Script $lane 'Clear-Scratch' @('-Delete', '-Checkout', $outside)
    Test-That 'nothing is deleted when the board cannot be read' ($code -eq 1 -and (& $names) -eq $everything) $out
    # Only Windows refuses to delete an open file.
    $held = [IO.File]::Open("$scratch/locked/held.txt", 'Create', 'ReadWrite', 'None')
    Invoke-Script $lane 'Clear-Scratch' @('-Delete')
    $held.Dispose()
    if (Test-FactoryOnWindows) { Test-That 'a folder in use is reported and keeps its marker' ($code -eq 2 -and (Test-Path "$scratch/locked/.snip-scratch.json")) $out; Invoke-Script $lane 'Clear-Scratch' @('-Delete') }
    Test-That 'only finished and old test folders are deleted' ($code -eq 0 -and (& $names) -eq 'BL-002 link renamed unmarked young') (@(& $names) + $out)
    Test-That 'a link is never followed' ([IO.File]::ReadAllText("$outside/keep.txt") -eq 'precious')

    [IO.File]::WriteAllText("$clone/stash.md", 'x'); git -C $clone stash push -q -u -m 'test'
    [IO.File]::WriteAllText("$clone/new.md", 'x'); [IO.File]::WriteAllText("$lane/Documentation/note.md", "More.`n"); git -C $lane commit -q -am 'docs: say more'
    New-Item -ItemType Directory $memory, "$clone.old" | Out-Null; [IO.File]::WriteAllText("$memory/a-note.md", 'x')
    [IO.File]::WriteAllText("$clone/CLAUDE.local.md", 'x')
    $before = "$(git -C $clone status --porcelain)$(git -C $clone stash list)$(git -C $clone for-each-ref)"
    Invoke-Script $clone 'Test-Retirement' @('-ClaudeFolder', $claude)
    Test-That 'everything found only here is listed' ($code -eq 2 -and @($out -like 'FOUND *').Count -eq 7 -and "$out" -match 'subagent/BL-002: 1 commit' -and "$out" -match 'a-note\.md' -and "$out" -match 'My Copy\.old') $out
    Test-That 'the check changes nothing' ("$(git -C $clone status --porcelain)$(git -C $clone stash list)$(git -C $clone for-each-ref)" -eq $before)

    $fixed = @(Get-ChildItem $PSScriptRoot -File | Select-String -Pattern '(?i)\b[a-z]:[\\/][a-z]|/z/|/home/|/Users/' | Where-Object { $_.Path -ne (Join-Path $PSScriptRoot 'Test-LaneScripts.ps1') } | ForEach-Object { "$($_.Filename):$($_.LineNumber) $($_.Line)" })
    Test-That 'no file here names a path of one computer' (-not $fixed.Count) $fixed
}
finally {
    foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
    Set-Location $source
    if (Test-Path -LiteralPath $base) { if (Test-FactoryOnWindows) { & "$env:SystemRoot\System32\cmd.exe" /d /c "rd /s /q ""\\?\$base"" 2>nul" } else { & rm -rf -- $base } }
}
if ($script:failed) { "$($script:failed) check(s) failed."; exit 1 }
'Every check passed.'
exit 0
