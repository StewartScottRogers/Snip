# The checkout's sync with origin, failed-test names and projects, which test projects a
# change affects, and -TestAffectedTests and -TestFlakyTests. Dot-sourced by
# RunDarkFactory.ps1 in its order; see the loader there.

# ---------------------------------------------------------------------------- git

function Get-Dirty { return @(git -C $Root status --porcelain) | Where-Object { $_ } }

function Sync-CheckoutWithOrigin {
    # Brings a clean, freshly fetched checkout level with origin/<Branch> before a shift
    # starts. Only behind is fast-forwarded: a lane pushed after the last shift
    # synced. Ahead or diverged needs a person, so it returns the refusal text; $null
    # means the checkout now matches origin.
    param([string]$Repo, [string]$Branch)
    $head = "$(git -C $Repo rev-parse HEAD)".Trim()
    $remote = "$(git -C $Repo rev-parse "origin/$Branch")".Trim()
    if ($head -eq $remote) { return $null }
    git -C $Repo merge-base --is-ancestor $head $remote 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        git -C $Repo merge-base --is-ancestor $remote $head 2>&1 | Out-Null
        $how = if ($LASTEXITCODE -eq 0) { 'is ahead of' } else { 'has diverged from' }
        return "$Branch $how origin/$Branch; push or reconcile first"
    }
    $behind = "$(git -C $Repo rev-list --count "$head..$remote")".Trim()
    git -C $Repo merge -q --ff-only "origin/$Branch" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { return "$Branch is behind origin/$Branch and git merge --ff-only failed; pull first" }
    Write-Trace '-' 'sync' "fast-forwarded $Branch $behind commit(s) to origin/$Branch"
    return $null
}

function Get-FailedTestNames {
    # What a dotnet test run's -Output says failed, as one short line for a trace or a park
    # reason: "Snip.Walk.UnitTests: Walk_A, Walk_B", "a test host aborted", or "no test
    # named" when the run was red without naming one.
    param([string[]]$Output)
    $tests = @($Output | ForEach-Object { if ($_ -match '^\s+Failed\s+(\S+)\s+\[') { $Matches[1] } } | Select-Object -Unique)
    $assemblies = @($Output | ForEach-Object { if ($_ -match '^Failed!\s.*?-\s+([\w.]+)\.dll') { $Matches[1] } } | Select-Object -Unique)
    $aborted = [bool]($Output | Where-Object { $_ -match 'test run was aborted|Test host process crashed|hang timeout' })
    $parts = @()
    if ($tests.Count) {
        $shown = ($tests | Select-Object -First 4) -join ', '
        if ($tests.Count -gt 4) { $shown += " and $($tests.Count - 4) more" }
        $parts += $(if ($assemblies.Count) { "$($assemblies -join ', '): $shown" } else { $shown })
    } elseif ($assemblies.Count) { $parts += "$($assemblies -join ', ') failed" }
    if ($aborted) { $parts += 'a test host aborted' }
    if (-not $parts.Count) {
        # A run red without a name leaves a park with nothing to go on, so
        # the last line that looks like an error says why, when there is one.
        $why = @($Output | Where-Object { $_ -match '(?i)\berror\b|exited with|exception' } | Select-Object -Last 1)
        if (-not $why.Count) { return 'no test named' }
        $line = "$($why[0])".Trim()
        if ($line.Length -gt 120) { $line = $line.Substring(0, 117) + '...' }
        return "no test named: $line"
    }
    return $parts -join '; '
}

function Get-FailedTestProjects {
    # The test projects a red dotnet test run's -Output gives no reason to trust, so it can be
    # run again with only them: those it names as failed, and those of -TestProjects
    # it never reports as passed - a host that crashed, or a run red without naming a test,
    # leaves no summary line for its project. Empty when more than -Most are in
    # doubt: then the run broke as a whole, and nothing smaller can stand in for it.
    param([string[]]$Output, [string[]]$TestProjects = @(), [int]$Most = 10)
    $failed = @($Output | ForEach-Object { if ($_ -match '^Failed!\s.*?-\s+([\w.]+)\.dll') { $Matches[1] } })
    $passed = @($Output | ForEach-Object { if ($_ -match '^Passed!\s.*?-\s+([\w.]+)\.dll') { $Matches[1] } })
    $unreported = @($TestProjects | Where-Object { $_ -notin $passed -and $_ -notin $failed })
    $doubt = @(@($failed) + @($unreported) | Select-Object -Unique)
    if ($doubt.Count -gt $Most) { return @() }
    return $doubt
}

function Get-RepoProjectFolders {
    # Every project of -Repo, name to repository-relative folder ('/' separated): a folder that
    # holds <folder>.csproj, at the root or up to four folders down. Projects sit under their
    # solution-folder path, a library and its tests side by side in one area folder
    # (Original/Fd/Snip.Fd.UnitLibrary beside Original/Fd/Snip.Fd.UnitTests). The offices' and
    # the board's own folders hold no project.
    param([string]$Repo)
    $root = (Resolve-Path -LiteralPath $Repo).Path.TrimEnd('\', '/')
    $folders = @{}
    foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -Depth 4 -Filter '*.csproj' -File -ErrorAction SilentlyContinue) {
        if ($file.BaseName -ne $file.Directory.Name) { continue }
        $relative = $file.Directory.FullName.Substring($root.Length + 1) -replace '\\', '/'
        if ($relative -match '^(Audit|Gap|Tasks|Documentation|DarkFactory|\.claude|\.github|\.git|data)(/|$)' -or $relative -match '(^|/)(bin|obj)(/|$)') { continue }
        $folders[$file.BaseName] = $relative
    }
    return $folders
}

function Get-PathProject {
    # The project a repository-relative path is in: the one whose folder is the longest prefix of
    # it, or nothing for a path in no project.
    param([string]$Path, [hashtable]$Folders)
    $best = $null; $bestLength = -1
    foreach ($name in $Folders.Keys) {
        $folder = $Folders[$name]
        if ($Path.StartsWith("$folder/", [StringComparison]::OrdinalIgnoreCase) -and $folder.Length -gt $bestLength) { $best = $name; $bestLength = $folder.Length }
    }
    return $best
}

function Get-UnitTestProjectNames {
    # The *.UnitTests projects a fast-test run of -Repo reports on: each prints a Passed! or
    # Failed! summary. *.IntegrationTests print none under the fast filter, so they are left out.
    param([string]$Repo)
    return @((Get-RepoProjectFolders $Repo).Keys | Where-Object { $_ -like '*.UnitTests' } | Sort-Object)
}

function Get-AffectedTestProjects {
    # The *.UnitTests projects of -Repo whose fast tests the commits in <Base>...HEAD can change:
    # those of the projects the commits change, and of every project that depends on
    # one of them, however indirectly. Returns All (every test project must run: a shared build
    # file or a .csproj changed, or git could not say what changed), Projects (the names, sorted)
    # and Why, one line for the trace. A path's project is the project whose folder holds it
    # (Get-PathProject); Tasks, Documentation, .claude, .github and scripts at the root are in no
    # project and select nothing.
    param([string]$Repo, [string]$Base)
    $all = Get-UnitTestProjectNames $Repo
    # The three-dot form diffs HEAD against its merge base with -Base: after the rebase that is
    # -Base itself, and before one it is still only this lane's own commits. --no-renames lists
    # both ends of a move, so a file moved out of a project counts for it too.
    $changed = @(git -C $Repo diff --name-only --no-renames "$Base...HEAD" 2>$null | Where-Object { $_ })
    if ($LASTEXITCODE -ne 0) { return [pscustomobject]@{ All = $true; Projects = $all; Why = "all $($all.Count) test projects: git diff $Base...HEAD failed" } }
    $folders = Get-RepoProjectFolders $Repo
    $projects = @($folders.Keys)
    # Every project builds against these, and a .csproj can change any project's references
    # (and some tests read the .csproj files themselves), so any of them means every test.
    $shared = '(?i)^(Directory\.Build\.[^/]+|Directory\.Packages\.props|global\.json|NuGet\.config|[^/]+\.slnx?|[^/]+\.props|[^/]+\.targets|CodeMetricsConfig\.txt|\.editorconfig|MSTestSettings\.cs)$'
    $projectBuild = '(?i)(^|/)(Directory\.Build\.[^/]+|[^/]+\.props|[^/]+\.targets|[^/]+\.csproj|\.editorconfig)$'
    $sharedHit = @($changed | Where-Object { $_ -match $shared -or ($_ -match $projectBuild -and ((Get-PathProject $_ $folders) -or $_ -match '(^|/)([^/]+)/\2\.csproj$')) })
    if ($sharedHit.Count) { return [pscustomobject]@{ All = $true; Projects = $all; Why = "all $($all.Count) test projects: $(($sharedHit | Select-Object -First 3) -join ', ') changed" } }
    $touched = @($changed | ForEach-Object { Get-PathProject $_ $folders } | Where-Object { $_ } | Sort-Object -Unique)
    # UpstreamVersions.json pins the upstream release each differential test measures against, and
    # sits at the root in no project: a change to it is a change to the conformance tests.
    $conformance = 'Snip.Conformance.UnitTests'
    if ($conformance -in $projects -and @($changed | Where-Object { $_ -match '(?i)^UpstreamVersions\.json$' }).Count) { $touched = @($touched) + @($conformance) | Sort-Object -Unique }
    # Who depends on whom. A ProjectReference passes a change on to every project above it, so a
    # change to Snip.Command.Abstractions or a library in Shared/ reaches every port, the
    # composition, the hosts and their tests. An item that links a file in from another
    # project's folder (Compile Include="..\..\Fd\Snip.Fd.UnitTests\Fixture.cs") passes on only
    # a change to that folder itself: what the linked file uses, its linker must reference on its own.
    $dependents = @{}
    $linkers = @{}
    foreach ($project in $projects) {
        $text = Get-Content -Raw -LiteralPath (Join-Path $Repo "$($folders[$project])/$project.csproj")
        foreach ($m in [regex]::Matches("$text", '<(\w+)\s[^>]*?Include="(\.\.[\\/][^"]+)"')) {
            $parts = New-Object System.Collections.Generic.List[string]
            foreach ($segment in "$($folders[$project])/$($m.Groups[2].Value -replace '\\', '/')".Split('/')) {
                if ($segment -eq '..') { if ($parts.Count) { $parts.RemoveAt($parts.Count - 1) } } elseif ($segment -and $segment -ne '.') { $parts.Add($segment) }
            }
            $used = Get-PathProject ($parts -join '/') $folders
            if ($used -eq $project -or $used -notin $projects) { continue }
            $edges = if ($m.Groups[1].Value -eq 'ProjectReference') { $dependents } else { $linkers }
            if (-not $edges.ContainsKey($used)) { $edges[$used] = New-Object System.Collections.Generic.List[string] }
            $edges[$used].Add($project)
        }
    }
    $reached = New-Object System.Collections.Generic.HashSet[string]
    $queue = New-Object System.Collections.Generic.Queue[string]
    $seeds = @($touched) + @($touched | Where-Object { $linkers.ContainsKey($_) } | ForEach-Object { $linkers[$_] })
    foreach ($project in $seeds) { if ($reached.Add($project)) { $queue.Enqueue($project) } }
    while ($queue.Count) {
        $project = $queue.Dequeue()
        if (-not $dependents.ContainsKey($project)) { continue }
        foreach ($dependent in $dependents[$project]) { if ($reached.Add($dependent)) { $queue.Enqueue($dependent) } }
    }
    $selected = @($reached | Where-Object { $_ -in $all } | Sort-Object)
    if (-not $touched.Count) { return [pscustomobject]@{ All = $false; Projects = @(); Why = 'no test projects: the commits change no project' } }
    $names = ($touched | Select-Object -First 3) -join ', '
    if ($touched.Count -gt 3) { $names += " and $($touched.Count - 3) more" }
    return [pscustomobject]@{ All = $false; Projects = $selected; Why = "$($selected.Count) of $($all.Count) test projects: $names changed" }
}

if ($TestAffectedTests) {
    # A throwaway repository laid out as Snip is, with made-up projects that are never built:
    # each library and its tests sit side by side in one area folder; the ports reference
    # Snip.Command.Abstractions, Snip.Fd also Shared/Walk; Snip.Composition references both
    # ports, Snip.Console the composition, and the conformance tests the composition. Snip.Jq's
    # tests link a fixture in from Snip.Fd's tests. Each case commits one change on top of the
    # same base.
    $repo = Join-Path ([IO.Path]::GetTempPath()) "df-affected-tests-$PID"
    New-Item -ItemType Directory -Force -Path $repo | Out-Null
    git init -q -b work $repo 2>&1 | Out-Null
    git -C $repo config user.name t; git -C $repo config user.email t@t
    $abstractions = '<ProjectReference Include="..\..\..\CommandLine\Abstractions\Snip.Command.Abstractions.UnitLibrary\Snip.Command.Abstractions.UnitLibrary.csproj" />'
    $composition = '<ProjectReference Include="..\..\..\CommandLine\Composition\Snip.Composition.UnitLibrary\Snip.Composition.UnitLibrary.csproj" />'
    $uses = @{
        'CommandLine/Abstractions/Snip.Command.Abstractions.UnitLibrary' = @()
        'CommandLine/Abstractions/Snip.Command.Abstractions.UnitTests' = @('<ProjectReference Include="..\Snip.Command.Abstractions.UnitLibrary\Snip.Command.Abstractions.UnitLibrary.csproj" />')
        'Shared/Walk/Snip.Walk.UnitLibrary' = @()
        'Shared/Walk/Snip.Walk.UnitTests' = @('<ProjectReference Include="..\Snip.Walk.UnitLibrary\Snip.Walk.UnitLibrary.csproj" />')
        'Original/Fd/Snip.Fd.UnitLibrary' = @($abstractions, '<ProjectReference Include="..\..\..\Shared\Walk\Snip.Walk.UnitLibrary\Snip.Walk.UnitLibrary.csproj" />')
        'Original/Fd/Snip.Fd.UnitTests' = @('<ProjectReference Include="..\Snip.Fd.UnitLibrary\Snip.Fd.UnitLibrary.csproj" />')
        'Original/Jq/Snip.Jq.UnitLibrary' = @($abstractions)
        'Original/Jq/Snip.Jq.UnitTests' = @('<ProjectReference Include="..\Snip.Jq.UnitLibrary\Snip.Jq.UnitLibrary.csproj" />', '<Compile Include="..\..\Fd\Snip.Fd.UnitTests\Fixture.cs" Link="Fixture.cs" />')
        'CommandLine/Composition/Snip.Composition.UnitLibrary' = @('<ProjectReference Include="..\..\..\Original\Fd\Snip.Fd.UnitLibrary\Snip.Fd.UnitLibrary.csproj" />', '<ProjectReference Include="..\..\..\Original\Jq\Snip.Jq.UnitLibrary\Snip.Jq.UnitLibrary.csproj" />')
        'CommandLine/Composition/Snip.Composition.UnitTests' = @('<ProjectReference Include="..\Snip.Composition.UnitLibrary\Snip.Composition.UnitLibrary.csproj" />')
        'Hosts/Snip/Snip.Console' = @($composition)
        'Hosts/Snip/Snip.Console.UnitTests' = @('<ProjectReference Include="..\Snip.Console\Snip.Console.csproj" />')
        'Conformance/Harness/Snip.Conformance.UnitTests' = @($composition)
    }
    foreach ($folder in $uses.Keys) {
        $project = Split-Path $folder -Leaf
        New-Item -ItemType Directory -Force -Path (Join-Path $repo $folder) | Out-Null
        Set-Content -Path (Join-Path $repo "$folder\$project.csproj") -Value (@('<Project Sdk="Microsoft.NET.Sdk">', '  <ItemGroup>') + @($uses[$folder] | ForEach-Object { "    $_" }) + @('  </ItemGroup>', '</Project>'))
        Set-Content -Path (Join-Path $repo "$folder\Code.cs") -Value '// code'
    }
    New-Item -ItemType Directory -Force -Path (Join-Path $repo 'Tasks'), (Join-Path $repo 'Original\Jq\Snip.Jq.UnitLibrary\Build') | Out-Null
    Set-Content -Path (Join-Path $repo 'Directory.Build.props') -Value '<Project />'
    Set-Content -Path (Join-Path $repo 'UpstreamVersions.json') -Value '{}'
    Set-Content -Path (Join-Path $repo 'Original\Fd\CLAUDE.md') -Value 'area notes'
    Set-Content -Path (Join-Path $repo 'Original\Fd\Snip.Fd.UnitTests\Fixture.cs') -Value '// fixture'
    Set-Content -Path (Join-Path $repo 'Tasks\BL-001-x.md') -Value 'task'
    git -C $repo add -A 2>&1 | Out-Null
    git -C $repo commit -q -m base 2>&1 | Out-Null
    $base = "$(git -C $repo rev-parse HEAD)".Trim()
    $select = {
        param([string[]]$Paths, [string]$From = $base)
        git -C $repo checkout -q --detach $base 2>&1 | Out-Null
        foreach ($path in $Paths) { Add-Content -Path (Join-Path $repo $path) -Value '// changed' }
        git -C $repo add -A 2>&1 | Out-Null
        git -C $repo commit -q -m change 2>&1 | Out-Null
        $r = Get-AffectedTestProjects -Repo $repo -Base $From
        if ($r.All) { 'all' } elseif ($r.Projects.Count) { $r.Projects -join ',' } else { 'none' }
    }
    $cases = @(
        ,@('a change to Snip.Command.Abstractions selects every test project that builds on it', 'Snip.Command.Abstractions.UnitTests,Snip.Composition.UnitTests,Snip.Conformance.UnitTests,Snip.Console.UnitTests,Snip.Fd.UnitTests,Snip.Jq.UnitTests', (& $select @('CommandLine\Abstractions\Snip.Command.Abstractions.UnitLibrary\Code.cs')))
        ,@('a change to a Shared library selects the ports that use it and everything above them, not the others', 'Snip.Composition.UnitTests,Snip.Conformance.UnitTests,Snip.Console.UnitTests,Snip.Fd.UnitTests,Snip.Walk.UnitTests', (& $select @('Shared\Walk\Snip.Walk.UnitLibrary\Code.cs')))
        ,@('a port change selects its own tests beside it and its dependents'' tests, not another port''s', 'Snip.Composition.UnitTests,Snip.Conformance.UnitTests,Snip.Console.UnitTests,Snip.Jq.UnitTests', (& $select @('Original\Jq\Snip.Jq.UnitLibrary\Code.cs')))
        ,@('a change to a library''s tests selects only them', 'Snip.Walk.UnitTests', (& $select @('Shared\Walk\Snip.Walk.UnitTests\Code.cs')))
        ,@('a test file another project links in selects both', 'Snip.Fd.UnitTests,Snip.Jq.UnitTests', (& $select @('Original\Fd\Snip.Fd.UnitTests\Fixture.cs')))
        ,@('a host change selects only its tests', 'Snip.Console.UnitTests', (& $select @('Hosts\Snip\Snip.Console\Code.cs')))
        ,@('a change to UpstreamVersions.json selects the conformance tests', 'Snip.Conformance.UnitTests', (& $select @('UpstreamVersions.json')))
        ,@('a file in an area folder but in no project selects nothing', 'none', (& $select @('Original\Fd\CLAUDE.md')))
        ,@('a change only to Tasks selects no test project', 'none', (& $select @('Tasks\BL-001-x.md')))
        ,@('a change to the root Directory.Build.props selects all', 'all', (& $select @('Directory.Build.props')))
        ,@('a .props nested in a project folder selects all', 'all', (& $select @('Original\Jq\Snip.Jq.UnitLibrary\Build\Extra.props')))
        ,@('a .csproj change selects all', 'all', (& $select @('Original\Jq\Snip.Jq.UnitLibrary\Snip.Jq.UnitLibrary.csproj')))
        ,@('a base git cannot read selects all', 'all', (& $select @('Original\Jq\Snip.Jq.UnitLibrary\Code.cs') 'no-such-ref'))
        ,@('the trace line says how many and why', '1 of 7 test projects: Snip.Console changed', $(& $select @('Hosts\Snip\Snip.Console\Code.cs') | Out-Null; (Get-AffectedTestProjects -Repo $repo -Base $base).Why)))
    $failed = 0
    foreach ($case in $cases) {
        if ($case[1] -ceq $case[2]) { Write-Host "PASS $($case[0]): $($case[2])" -ForegroundColor Green }
        else { Write-Host "FAIL $($case[0]): expected $($case[1]), got $($case[2])" -ForegroundColor Red; $failed++ }
    }
    Remove-Item -Recurse -Force -Path $repo -ErrorAction SilentlyContinue
    exit $(if ($failed) { 1 } else { 0 })
}

if ($TestFlakyTests) {
    $cases = @(
        ,@('one named failure', 'Snip.Walk.UnitTests: Walk_DeepTree_StopsAtTheMaxDepth', (Get-FailedTestNames @(
            'Passed!  - Failed:     0, Passed:    44, Skipped:     0, Total:    44, Duration: 140 ms - Snip.Fd.UnitTests.dll (net10.0)',
            '  Failed Walk_DeepTree_StopsAtTheMaxDepth [484 ms]',
            'Failed!  - Failed:     1, Passed:   398, Skipped:     0, Total:   399, Duration: 1 s - Snip.Walk.UnitTests.dll (net10.0)')))
        ,@('many named failures', 'Snip.Cli.UnitTests, Snip.Output.UnitTests: A, B, C, D and 1 more', (Get-FailedTestNames @(
            '  Failed A [1 ms]', '  Failed B [1 ms]', '  Failed C [1 ms]',
            'Failed!  - Failed:     3, Passed:     1, Skipped:     0, Total:     4, Duration: 1 s - Snip.Cli.UnitTests.dll (net10.0)',
            '  Failed D [1 ms]', '  Failed E [1 ms]',
            'Failed!  - Failed:     2, Passed:     1, Skipped:     0, Total:     3, Duration: 1 s - Snip.Output.UnitTests.dll (net10.0)')))
        ,@('aborted host', 'a test host aborted', (Get-FailedTestNames @('The active test run was aborted. Reason: Test host process crashed')))
        ,@('red without a name', 'no test named', (Get-FailedTestNames @('Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)')))
        ,@('failed projects to rerun alone', 'Snip.Cli.UnitTests,Snip.Globset.UnitTests', ((Get-FailedTestProjects @(
            '  Failed A [1 ms]',
            'Failed!  - Failed:     1, Passed:     1, Skipped:     0, Total:     2, Duration: 1 s - Snip.Cli.UnitTests.dll (net10.0)',
            'Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)',
            'Failed!  - Failed:     1, Passed:     1, Skipped:     0, Total:     2, Duration: 1 s - Snip.Globset.UnitTests.dll (net10.0)')) -join ','))
        ,@('red without a name says the error line', 'no test named: Testhost process for source(s) Snip.Jq.UnitTests.dll exited with error: x', (Get-FailedTestNames @(
            'Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)',
            'Testhost process for source(s) Snip.Jq.UnitTests.dll exited with error: x')))
        ,@('crashed host project rerun alone', 'Snip.Cli.UnitTests,Snip.Jq.UnitTests', ((Get-FailedTestProjects -TestProjects 'Snip.Cli.UnitTests', 'Snip.Output.UnitTests', 'Snip.Jq.UnitTests' -Output @(
            'Failed!  - Failed:     1, Passed:     1 - Snip.Cli.UnitTests.dll (net10.0)',
            'Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)',
            'The active test run was aborted. Reason: Test host process crashed')) -join ','))
        ,@('unreported project rerun alone when none is named', 'Snip.Jq.UnitTests', ((Get-FailedTestProjects -TestProjects 'Snip.Output.UnitTests', 'Snip.Jq.UnitTests' -Output @(
            'Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)')) -join ','))
        ,@('no project to rerun when the whole run broke', '', ((Get-FailedTestProjects -Most 1 -TestProjects 'Snip.Output.UnitTests', 'Snip.Jq.UnitTests' -Output @('error MSB1009')) -join ','))
        ,@('no project to rerun when none is named or known', '', ((Get-FailedTestProjects @('Passed!  - Failed:     0, Passed:     1 - Snip.Output.UnitTests.dll (net10.0)')) -join ',')))
    $failed = 0
    foreach ($case in $cases) {
        if ($case[1] -ceq $case[2]) { Write-Host "PASS $($case[0]): $($case[2])" -ForegroundColor Green }
        else { Write-Host "FAIL $($case[0]): expected $($case[1]), got $($case[2])" -ForegroundColor Red; $failed++ }
    }
    exit $(if ($failed) { 1 } else { 0 })
}

# This file ran to its end; RunDarkFactory.ps1 goes on to the next one.
$AreaFileFinished = $true
