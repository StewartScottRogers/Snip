# Publishes what the subagent lanes are doing to the board branch's status.json, which the live "Snip task board" page
# reads. Same schema 1 and same parentless, force-pushed commit as DarkFactory/Heartbeat.ps1. Never run it beside a
# RunDarkFactory shift, whose coordinator writes the same file.
# Everything shown is observed: the task is the one the lane's branch names while the board has it in Doing; the
# heartbeat is the newest of the lane's running processes, its container and its files.
# -DryRun prints the JSON and pushes nothing. -Once publishes once. Otherwise it publishes within seconds of a task's move, and
# every -Minutes, until the file stop-lane-status exists in the lanes folder, then publishes "ended".
# -Model is the model the lanes run on. Without it, it is the CLAUDE_MODEL the launcher set, and with neither the page names no model.
param([switch]$DryRun, [switch]$Once, [int]$Minutes = 1, [string]$Model = $env:CLAUDE_MODEL, [string]$Shift = (Get-Date -Format 'yyyyMMdd-HHmmss'))
$ErrorActionPreference = 'Continue'
Remove-Item Env:GIT_DIR -ErrorAction SilentlyContinue
. "$PSScriptRoot/LanePaths.ps1"
$root = $MainCheckout; $lanesRoot = $LanesRoot; $branch = $LaneBranch
$lanesPattern = [regex]::Escape((Split-Path $LanesRoot -Leaf))
$stopFile = Join-Path $lanesRoot 'stop-lane-status'
$utf8 = New-Object System.Text.UTF8Encoding $false
function Get-Stamp([datetime]$When) { $When.ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') }

function Get-Lanes([string]$State) {
    git -C $root fetch -q origin $branch 2>$null
    $remote = @(git -C $root ls-tree -r --name-only "origin/$branch" -- Tasks/Doing Tasks/Done Tasks/Blocked)
    $local = @(Get-ChildItem "$root/Tasks/Doing/BL-*.md" | ForEach-Object Name)
    $processes = @(Get-FactoryProcessTable | Where-Object { $_.CommandLine -match "$lanesPattern[\\/]lane-\d+" -and $_.ProcessId -ne $PID })
    $containers = @(docker ps --format '{{.Names}}' 2>$null)
    foreach ($dir in @(Get-ChildItem $lanesRoot -Directory -Filter 'lane-*' | Sort-Object { [int]($_.Name -replace '\D') })) {
        $number = [int]($dir.Name -replace '\D')
        $laneBranch = "$(git -C $dir.FullName branch --show-current)"
        $id = if ($laneBranch -match 'BL-\d+') { $Matches[0] } else { '' }
        $held = $id -and (($remote -like "Tasks/Doing/$id-*") -or (($local -like "$id-*") -and -not ($remote -like "Tasks/Done/$id-*") -and -not ($remote -like "Tasks/Blocked/$id-*")))
        $lane = [ordered]@{ lane = $number; task = $null; title = $null; model = $null; modelWhy = $null; phase = 'idle'; step = ''; taskStartedAt = $null; heartbeatAt = Get-Stamp (Get-Date) }
        if ($held) {
            $mine = @($processes | Where-Object { $_.CommandLine -match "$lanesPattern[\\/]lane-$number(?!\d)" })
            $container = @($containers | Where-Object { $_ -like "$($id.ToLower() -replace '-')*" })
            $file = Get-ChildItem "$($dir.FullName)/Tasks" -Recurse -Filter "$id-*.md" | Select-Object -First 1
            $title = if ($file) { ([IO.File]::ReadAllLines($file.FullName, $utf8) | Where-Object { $_ -like 'title: *' } | Select-Object -First 1) -replace '^title: *"?|"$' }
            $lines = ($mine | ForEach-Object CommandLine) -join "`n"
            $lane.phase = 'run'
            $lane.step = if ($lines -match 'Measure-CodeQuality') { 'quality' } elseif ($lines -match 'dotnet(\.exe)?"?\s+test|testhost|vstest') { 'test' } elseif ($lines -match 'dotnet(\.exe)?"?\s+(build|restore|format)|csc') { 'build' } elseif ($container) { "container $($container[0])" } else { '' }
            if ($lines -match 'Integrate-Task') { $lane.phase = 'integrate'; $lane.step = 'rebase, build, test, push or waiting for the lock' }
            $lane.task = $id; $lane.title = $title; if ($Model) { $lane.model = $Model; $lane.modelWhy = 'the session''s model' }
            $created = @(git -C $root reflog show $laneBranch --date=iso-strict --format='%gd' 2>$null) | Select-Object -Last 1
            if ($created -match '\{(.+)\}') { $lane.taskStartedAt = Get-Stamp ([datetimeoffset]::Parse($Matches[1]).LocalDateTime) }
            if (-not $mine.Count -and -not $container.Count) {
                $changed = @(git -C $dir.FullName status --short --untracked-files=all | ForEach-Object { Join-Path $dir.FullName $_.Substring(3).Trim('"') } | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { (Get-Item -LiteralPath $_).LastWriteTime })
                $git = "$(git -C $dir.FullName rev-parse --absolute-git-dir)"
                $newest = @($changed) + (Get-Item "$git/index").LastWriteTime | Sort-Object | Select-Object -Last 1
                $lane.heartbeatAt = Get-Stamp $newest
            }
        }
        if ($State -eq 'ended') { $lane.phase = 'finished' }
        [pscustomobject]$lane
    }
}

function Publish([string]$State) {
    $json = [pscustomobject][ordered]@{ schema = 1; shift = $Shift; branch = $branch; state = $State; publishedAt = Get-Stamp (Get-Date); autoLanes = $null; lanes = @(Get-Lanes $State) } | ConvertTo-Json -Depth 4
    if ($DryRun) { return $json }
    $file = Join-Path ([IO.Path]::GetTempPath()) "lane-status-$PID.json"; $index = "$file.index"
    [IO.File]::WriteAllText($file, $json, $utf8)
    $blob = "$(git -C $root hash-object -w -- $file)".Trim()
    # A private index makes the one-file tree without a shell redirection, so it works the same on every platform.
    try {
        $env:GIT_INDEX_FILE = $index
        git -C $root read-tree --empty
        git -C $root update-index --add --cacheinfo "100644,$blob,status.json"
        $tree = "$(git -C $root write-tree)".Trim()
    }
    finally { Remove-Item Env:GIT_INDEX_FILE; Remove-Item $file, $index -ErrorAction SilentlyContinue }
    if ($tree -notmatch '^[0-9a-f]{40,64}$') { return "$(Get-Date -Format HH:mm) not published: the tree could not be written" }
    $commit = "$(git -C $root commit-tree $tree -m "chore(board): lane status $(Get-Stamp (Get-Date))")".Trim()
    git -C $root push -q --force origin "${commit}:refs/heads/board" 2>$null
    "$(Get-Date -Format HH:mm) $(if ($LASTEXITCODE) { 'push failed' } else { "published $($commit.Substring(0, 8)) $State" })"
}

# What a claim, a finish or another push changes. It reads only this computer: the worktrees share the main checkout's remote refs.
function Get-BoardMark { "$(git -C $root rev-parse "origin/$branch" 2>$null) $((Get-ChildItem "$root/Tasks/Doing/BL-*.md" | ForEach-Object Name) -join ' ')" }

$mark = Get-BoardMark
Publish 'running'
if ($DryRun -or $Once) { return }
while (-not (Test-Path $stopFile)) {
    $next = (Get-Date).AddMinutes($Minutes)
    while ((Get-Date) -lt $next -and -not (Test-Path $stopFile) -and (Get-BoardMark) -eq $mark) { Start-Sleep -Seconds 5 }
    $mark = Get-BoardMark
    if (-not (Test-Path $stopFile)) { Publish 'running' }
}
Publish 'ended'
Remove-Item $stopFile
