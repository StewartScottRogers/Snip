<#
.SYNOPSIS
    The functions every gap tool shares: the pinned upstreams and their profiles, the
    reference binaries, the candidate snip, one controlled run, one probe of both, the
    upstream inventories and the measurement file helpers.

.DESCRIPTION
    This file has no param block on purpose: dot-sourcing a script that has one binds its
    parameters in the caller's scope and overwrites the caller's own. The measurers
    dot-source this file; Invoke-GapProbe.ps1 is the command-line front end to it.

    The upstreams are the ones UpstreamVersions.json pins (the oracle, CLAUDE.md "Ports"),
    each joined with its profile in Gap/Tools/GapUpstreams.json. Item keys are
    <area>:<upstream>:<name>, or <area>:<upstream>:<program>:<name> for an upstream that
    ships more than one program (csvkit).
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:GapToolsDirectory = $PSScriptRoot
$script:GapRepositoryRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$script:GapIsWindows = [System.IO.Path]::DirectorySeparatorChar -eq '\'

function Get-GapPlatform {
    <# .SYNOPSIS windows, linux or macos: the platform this runs on. #>
    if ($script:GapIsWindows) { return 'windows' }
    if (Test-Path -LiteralPath '/System/Library/CoreServices') { return 'macos' }
    return 'linux'
}

function Get-GapUpstreams {
    <#
    .SYNOPSIS
        Every pinned upstream, in UpstreamVersions.json's order: { Key, Repository, Owner,
        Name, Version, Command, Package, Profile }.
    .PARAMETER VersionsPath
        The UpstreamVersions.json to read. Default: the repository root's.
    .PARAMETER ProfilesPath
        The GapUpstreams.json to read. Default: the one beside this file.
    #>
    param([string] $VersionsPath, [string] $ProfilesPath)
    if (-not $VersionsPath) { $VersionsPath = Join-Path $script:GapRepositoryRoot 'UpstreamVersions.json' }
    if (-not $ProfilesPath) { $ProfilesPath = Join-Path $script:GapToolsDirectory 'GapUpstreams.json' }
    $pinned = (Get-Content -LiteralPath $VersionsPath -Raw | ConvertFrom-Json).upstreams
    $profiles = (Get-Content -LiteralPath $ProfilesPath -Raw | ConvertFrom-Json).upstreams
    $list = New-Object System.Collections.Generic.List[object]
    foreach ($property in $pinned.PSObject.Properties) {
        $key = $property.Name
        $entry = $property.Value
        $profileProperty = $profiles.PSObject.Properties[$key]
        if ($null -eq $profileProperty) { throw "UpstreamVersions.json pins '$key' but $ProfilesPath has no profile for it." }
        if ([string] $entry.repository -notmatch '^https://github\.com/([^/]+)/([^/]+?)/?$') { throw "The repository of '$key' is not a GitHub repository: $($entry.repository)" }
        $list.Add([pscustomobject] @{
                Key = $key; Repository = [string] $entry.repository; Owner = $Matches[1]; Name = $Matches[2]
                Version = [string] $entry.version; Command = [string] $entry.command; Package = [string] $entry.package
                Profile = $profileProperty.Value
            })
    }
    return $list.ToArray()
}

function Get-GapUpstream {
    <# .SYNOPSIS The one pinned upstream named -Name (any case); throws naming the keys when there is none. #>
    param([Parameter(Mandatory = $true)] [string] $Name, [object[]] $Upstreams)
    if (-not $Upstreams) { $Upstreams = Get-GapUpstreams }
    $found = @($Upstreams | Where-Object { $_.Key -ieq $Name })
    if ($found.Count -eq 0) { throw "No pinned upstream '$Name'; UpstreamVersions.json pins $((@($Upstreams | ForEach-Object { $_.Key })) -join ', ')." }
    return $found[0]
}

function Select-GapUpstreams {
    <# .SYNOPSIS The upstreams -Names selects (comma lists allowed), or every one when none is named. #>
    param([string[]] $Names, [object[]] $Upstreams)
    if (-not $Upstreams) { $Upstreams = Get-GapUpstreams }
    $wanted = @($Names | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($wanted.Count -eq 0) { return $Upstreams }
    return @($wanted | ForEach-Object { Get-GapUpstream -Name $_ -Upstreams $Upstreams })
}

function Get-GapVersionNumber {
    <# .SYNOPSIS The dotted number in a tag: v10.5.2 and jq-1.8.2 give 10.5.2 and 1.8.2. #>
    param([string] $Version)
    if ($Version -match '(\d+(?:\.\d+)+)') { return $Matches[1] }
    return $Version
}

function Get-GapItemPrefix {
    <# .SYNOPSIS <upstream>, or <upstream>:<program> when the upstream ships more than one program. #>
    param($Upstream, $Program)
    if (@($Upstream.Profile.programs).Count -gt 1) { return "$($Upstream.Key):$($Program.name)" }
    return $Upstream.Key
}

function ConvertTo-GapCommandLineArgument {
    <#
    .SYNOPSIS
        Quotes one argument so CommandLineToArgvW (and the C runtime) reads it back unchanged.
    #>
    param([AllowEmptyString()] [string] $Argument)
    if ($Argument.Length -gt 0 -and $Argument -notmatch '[\s"]') { return $Argument }
    $builder = New-Object System.Text.StringBuilder
    [void] $builder.Append('"')
    $backslashes = 0
    foreach ($character in $Argument.ToCharArray()) {
        if ($character -eq '\') { $backslashes++; continue }
        if ($character -eq '"') {
            [void] $builder.Append('\', 2 * $backslashes + 1)
        } elseif ($backslashes -gt 0) {
            [void] $builder.Append('\', $backslashes)
        }
        $backslashes = 0
        [void] $builder.Append($character)
    }
    if ($backslashes -gt 0) { [void] $builder.Append('\', 2 * $backslashes) }
    [void] $builder.Append('"')
    return $builder.ToString()
}

function Get-GapLaunch {
    <#
    .SYNOPSIS
        The file name and leading arguments that run a binary, or a .ps1 stand-in through
        the current PowerShell host.
    #>
    param([string] $Path)
    if ($Path -like '*.ps1') {
        $hostPath = [System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
        $hostPrefix = @()
        # pwsh installed as a .NET tool runs as dotnet hosting pwsh.dll.
        if ([System.IO.Path]::GetFileNameWithoutExtension($hostPath) -eq 'dotnet') { $hostPrefix = @(Join-Path $PSHOME 'pwsh.dll') }
        return @{ FileName = $hostPath; Prefix = $hostPrefix + @('-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', $Path) }
    }
    return @{ FileName = $Path; Prefix = @() }
}

function Find-GapBinary {
    <# .SYNOPSIS The first of -Names found in -Folder (with .exe on Windows), else $null. #>
    param([string] $Folder, [string[]] $Names)
    foreach ($name in $Names) {
        foreach ($file in @($name, "$name.exe")) {
            $candidate = Join-Path $Folder $file
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
        }
    }
    return $null
}

function Get-GapReferencePath {
    <#
    .SYNOPSIS
        Finds the reference binary for one program of one upstream, or $null.
    .DESCRIPTION
        SNIP_UPSTREAM_<KEY> (the key upper-cased, as Set-DifferentialEnvironment names it)
        first: a folder is searched for the program's names, a file is the binary itself
        (only for an upstream with one program). Then the program's names on PATH. Nothing
        is ever downloaded.
    #>
    param($Upstream, $Program)
    $variable = 'SNIP_UPSTREAM_' + $Upstream.Key.ToUpperInvariant()
    $configured = [Environment]::GetEnvironmentVariable($variable)
    if ($configured) {
        if (Test-Path -LiteralPath $configured -PathType Container) {
            $found = Find-GapBinary -Folder $configured -Names @($Program.names)
            if ($found) { return $found }
        }
        elseif (@($Upstream.Profile.programs).Count -eq 1) { return $configured }
    }
    foreach ($name in @($Program.names)) {
        $command = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($null -ne $command) { return $command.Source }
    }
    return $null
}

function Get-GapReference {
    <#
    .SYNOPSIS
        Finds one program's reference binary and says whether it is the pinned version.
    .DESCRIPTION
        Returns { Path, VersionLine, Matches }: VersionLine is the first non-blank line the
        profile's versionArguments print (stdout, else stderr), and Matches is true when it
        holds the pinned version's number as a whole word. $null when there is no reference.
    .PARAMETER TargetVersion
        The version to match instead of the pinned one.
    .PARAMETER Path
        A binary (or a .ps1 stand-in) to use instead of the lookup.
    #>
    param($Upstream, $Program, [string] $TargetVersion, [string] $Path)
    if (-not $TargetVersion) { $TargetVersion = $Upstream.Version }
    if (-not $Path) { $Path = Get-GapReferencePath -Upstream $Upstream -Program $Program }
    if (-not $Path) { return $null }
    $run = Invoke-GapRun -Path $Path -Arguments @($Upstream.Profile.versionArguments) -Environment @{} -TimeoutSeconds 20
    $text = [System.Text.Encoding]::UTF8.GetString($run.Stdout)
    if (-not $text.Trim()) { $text = $run.Stderr }
    $versionLine = @(($text -split "`r?`n") | Where-Object { $_.Trim() } | Select-Object -First 1)
    $versionLine = if ($versionLine.Count) { $versionLine[0].Trim() } else { '' }
    $number = [regex]::Escape((Get-GapVersionNumber $TargetVersion))
    $isMatch = $versionLine -match "(?<![\d.])$number(?![\d.]*\d)"
    return [pscustomobject] @{ Path = $Path; VersionLine = $versionLine; Matches = [bool] $isMatch }
}

function Get-GapCandidateSnip {
    <#
    .SYNOPSIS
        The Snip.Console binary to probe: -Path when given, else the newest snip.exe (snip
        off Windows) under Hosts/Snip/Snip.Console/bin/Release. Throws, naming the build
        command, when there is none.
    #>
    param([string] $Path)
    if ($Path) { return $Path }
    $name = if ($script:GapIsWindows) { 'snip.exe' } else { 'snip' }
    $releaseDirectory = Join-Path $script:GapRepositoryRoot 'Hosts/Snip/Snip.Console/bin/Release'
    $newest = $null
    if (Test-Path -LiteralPath $releaseDirectory) {
        $newest = Get-ChildItem -LiteralPath $releaseDirectory -Recurse -File -Filter $name |
            Where-Object { $_.Name -ceq $name } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    }
    if ($null -eq $newest) { throw "No Snip.Console $name under $releaseDirectory; run: dotnet build Hosts/Snip/Snip.Console -c Release" }
    return $newest.FullName
}

function Invoke-GapRun {
    <#
    .SYNOPSIS
        Runs one binary once in the controlled environment and returns { ExitCode,
        Stdout (byte[]), Stderr (string), TimedOut }.
    .DESCRIPTION
        The environment holds only PATH, SystemRoot, TEMP, TMP and DOTNET_ROOT* (so
        Snip.Console's app host finds .NET), with HOME, USERPROFILE, APPDATA, LOCALAPPDATA,
        XDG_CONFIG_HOME and XDG_CACHE_HOME pointed at a fresh empty folder, so no real
        configuration file (an .fdignore, a bat config, a .jq, a .mlrrc) leaks in.
        -Environment adds or overrides variables; a $null value removes one. A run without
        -WorkingDirectory starts in a fresh empty folder, never the caller's.
    #>
    param(
        [string] $Path,
        [AllowEmptyString()] [string[]] $Arguments,
        [hashtable] $Environment,
        [string] $WorkingDirectory,
        [byte[]] $StandardInput,
        [int] $TimeoutSeconds
    )
    if ($null -eq $Environment) { $Environment = @{} }
    if ($TimeoutSeconds -le 0) { $TimeoutSeconds = 20 }
    $scratchDirectory = $null
    if (-not $WorkingDirectory) {
        $scratchDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-probe-cwd-' + [guid]::NewGuid().ToString('N'))
        [void] (New-Item -ItemType Directory -Path $scratchDirectory)
        $WorkingDirectory = $scratchDirectory
    }
    $emptyHome = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-probe-' + [guid]::NewGuid().ToString('N'))
    [void] (New-Item -ItemType Directory -Path $emptyHome)
    try {
        $launch = Get-GapLaunch -Path $Path
        $startInfo = New-Object System.Diagnostics.ProcessStartInfo
        $startInfo.FileName = $launch.FileName
        $startInfo.Arguments = (@(@($launch.Prefix) + @($Arguments) | ForEach-Object { ConvertTo-GapCommandLineArgument -Argument $_ }) -join ' ')
        $startInfo.UseShellExecute = $false
        $startInfo.RedirectStandardInput = $true
        $startInfo.RedirectStandardOutput = $true
        $startInfo.RedirectStandardError = $true
        $startInfo.CreateNoWindow = $true
        $startInfo.WorkingDirectory = $WorkingDirectory

        $kept = @{}
        foreach ($name in 'PATH', 'SystemRoot', 'TEMP', 'TMP', 'DOTNET_ROOT', 'DOTNET_ROOT_X64', 'DOTNET_ROOT_ARM64') {
            $value = [Environment]::GetEnvironmentVariable($name)
            if ($null -ne $value) { $kept[$name] = $value }
        }
        foreach ($name in 'HOME', 'USERPROFILE', 'APPDATA', 'LOCALAPPDATA', 'XDG_CONFIG_HOME', 'XDG_CACHE_HOME') { $kept[$name] = $emptyHome }
        foreach ($name in $Environment.Keys) { $kept[$name] = $Environment[$name] }
        $startInfo.EnvironmentVariables.Clear()
        foreach ($name in $kept.Keys) {
            if ($null -ne $kept[$name]) { $startInfo.EnvironmentVariables[$name] = [string] $kept[$name] }
        }

        # The standard input writer takes the console's input encoding, whose UTF-8 byte
        # order mark would reach the process ahead of StandardInput; Latin-1 has none.
        $consoleInputEncoding = [System.Console]::InputEncoding
        [System.Console]::InputEncoding = [System.Text.Encoding]::GetEncoding(28591)
        try {
            $process = [System.Diagnostics.Process]::Start($startInfo)
        } finally {
            [System.Console]::InputEncoding = $consoleInputEncoding
        }
        try {
            $stdout = New-Object System.IO.MemoryStream
            $stderr = New-Object System.IO.MemoryStream
            $stdoutCopy = $process.StandardOutput.BaseStream.CopyToAsync($stdout)
            $stderrCopy = $process.StandardError.BaseStream.CopyToAsync($stderr)
            try {
                if ($null -ne $StandardInput -and $StandardInput.Length -gt 0) {
                    $process.StandardInput.BaseStream.Write($StandardInput, 0, $StandardInput.Length)
                }
                $process.StandardInput.Close()
            } catch [System.IO.IOException] {
                # The process exited without reading its input.
            }
            $timedOut = -not $process.WaitForExit($TimeoutSeconds * 1000)
            if ($timedOut) {
                try { $process.Kill() } catch [System.InvalidOperationException] { }
            }
            $process.WaitForExit()
            [void] [System.Threading.Tasks.Task]::WaitAll(@($stdoutCopy, $stderrCopy), 5000)
            $exitCode = if ($timedOut) { $null } else { $process.ExitCode }
            return [pscustomobject] @{
                ExitCode = $exitCode
                Stdout   = [byte[]] $stdout.ToArray()
                Stderr   = [System.Text.Encoding]::UTF8.GetString($stderr.ToArray())
                TimedOut = $timedOut
            }
        } finally {
            $process.Dispose()
        }
    } finally {
        Remove-Item -LiteralPath $emptyHome -Recurse -Force -ErrorAction SilentlyContinue
        if ($scratchDirectory) { Remove-Item -LiteralPath $scratchDirectory -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

function Invoke-GapProbe {
    <#
    .SYNOPSIS
        Runs one command line through an upstream's pinned reference binary and through
        the snip subcommand that ports it.
    .DESCRIPTION
        The reference runs "<program> <Arguments>" only when its version line names the
        pinned (or -TargetVersion) version; the candidate runs "snip <candidate prefix>
        <Arguments>", for example "snip find --hidden" for "fd --hidden". Returns
        { Reference, Candidate, ReferenceLine }, each run { ExitCode, Stdout, Stderr,
        TimedOut }; Reference is $null when no matching reference is found.
    .PARAMETER BeforeEachRun
        Called before each binary's run, so the fixture both runs read starts the same.
    #>
    param(
        [Parameter(Mandatory = $true)] $Upstream,
        $Program,
        [Parameter(Mandatory = $true)] [AllowEmptyString()] [AllowEmptyCollection()] [string[]] $Arguments,
        [hashtable] $Environment = @{},
        [string] $WorkingDirectory,
        [byte[]] $StandardInput,
        [int] $TimeoutSeconds = 20,
        [string] $CandidatePath,
        [string] $ReferencePath,
        [string] $TargetVersion,
        [scriptblock] $BeforeEachRun
    )
    if ($null -eq $Program) { $Program = @($Upstream.Profile.programs)[0] }
    $run = @{ Environment = $Environment; WorkingDirectory = $WorkingDirectory; StandardInput = $StandardInput; TimeoutSeconds = $TimeoutSeconds }
    $referenceResult = $null
    $reference = Get-GapReference -Upstream $Upstream -Program $Program -TargetVersion $TargetVersion -Path $ReferencePath
    $referenceLine = $null
    if ($null -ne $reference -and $reference.Matches) {
        $referenceLine = $reference.VersionLine
        if ($BeforeEachRun) { & $BeforeEachRun }
        $referenceResult = Invoke-GapRun -Path $reference.Path -Arguments $Arguments @run
    }
    if ($BeforeEachRun) { & $BeforeEachRun }
    $candidateArguments = @(@($Program.candidate) + @($Arguments))
    $candidateResult = Invoke-GapRun -Path (Get-GapCandidateSnip -Path $CandidatePath) -Arguments $candidateArguments @run
    return [pscustomobject] @{ Reference = $referenceResult; Candidate = $candidateResult; ReferenceLine = $referenceLine }
}

function Get-GapRelease {
    <# .SYNOPSIS The extracted release source tree of one upstream (Get-UpstreamRelease.ps1's last line). #>
    param($Upstream, [string] $Version, [string] $CacheRoot)
    $arguments = @{ Upstream = $Upstream.Key }
    if ($Version) { $arguments.Version = $Version }
    if ($CacheRoot) { $arguments.CacheRoot = $CacheRoot }
    $lines = @(& (Join-Path $script:GapToolsDirectory 'Get-UpstreamRelease.ps1') @arguments)
    return [string] ($lines | Where-Object { "$_".Trim() } | Select-Object -Last 1)
}

function Get-GapDocumentMatches {
    <#
    .SYNOPSIS
        The distinct, ordinally sorted names -Pattern's group 1 finds in -Documents under
        -Root, with -Prefix put before each; roff's "\-" is read as "-" first. Throws when
        documents are named and none exists, so a moved document is noticed.
    #>
    param([string] $Root, [string[]] $Documents, [string] $Pattern, [string] $Prefix, [string] $ProgramName)
    $found = New-Object 'System.Collections.Generic.SortedSet[string]' ([System.StringComparer]::Ordinal)
    $documentList = @($Documents | Where-Object { $_ })
    if ($documentList.Count -eq 0 -or -not $Pattern) { return @() }
    $read = 0
    foreach ($document in $documentList) {
        $path = Join-Path $Root ($document.Replace('{program}', $ProgramName))
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { continue }
        $read++
        $text = [System.IO.File]::ReadAllText($path).Replace('\-', '-')
        foreach ($match in [regex]::Matches($text, $Pattern)) { [void] $found.Add($Prefix + $match.Groups[1].Value) }
    }
    if ($read -eq 0) { throw "None of $($documentList -join ', ') exists under $Root." }
    return @($found)
}

function Get-GapOptionInventory {
    <#
    .SYNOPSIS
        The options area's upstream inventory of one upstream release: one item per option
        its documents name, per program, keyed options:<prefix>:<option>.
    #>
    param($Upstream, [string] $Root)
    $items = New-Object System.Collections.Generic.List[object]
    $upstreamProfile = $Upstream.Profile
    $prefix = if ($upstreamProfile.PSObject.Properties['optionPrefix'] -and $upstreamProfile.optionPrefix) { [string] $upstreamProfile.optionPrefix } else { '' }
    foreach ($program in @($upstreamProfile.programs)) {
        $itemPrefix = Get-GapItemPrefix -Upstream $Upstream -Program $program
        foreach ($option in Get-GapDocumentMatches -Root $Root -Documents @($upstreamProfile.optionDocuments) -Pattern $upstreamProfile.optionPattern -Prefix $prefix -ProgramName $program.name) {
            $items.Add([pscustomobject] [ordered] @{ key = "options:${itemPrefix}:$option"; upstream = $Upstream.Key; program = $program.name; name = $option })
        }
    }
    return $items.ToArray()
}

function Get-GapEnvironmentInventory {
    <# .SYNOPSIS The environment variables one upstream release's documents name, keyed environment:<upstream>:<NAME>. #>
    param($Upstream, [string] $Root)
    $upstreamProfile = $Upstream.Profile
    $names = Get-GapDocumentMatches -Root $Root -Documents @($upstreamProfile.environmentDocuments) -Pattern $upstreamProfile.environmentPattern -Prefix '' -ProgramName ''
    return @($names | ForEach-Object { [pscustomobject] [ordered] @{ key = "environment:$($Upstream.Key):$_"; upstream = $Upstream.Key; name = $_ } })
}

function Format-GapAnswer {
    <# .SYNOPSIS "exit <code>[: <stderr on one line>]" for one run's { exitCode, stderr }, or $null. #>
    param($Answer)
    if ($null -eq $Answer) { return $null }
    $stderr = ([string] $Answer.stderr -replace "`r`n", "`n").TrimEnd()
    $code = if ($null -eq $Answer.exitCode) { 'timeout' } else { [string] $Answer.exitCode }
    if ($stderr) { return "exit ${code}: " + ($stderr -replace "`n", ' | ') }
    return "exit $code"
}

function Get-GapCounts {
    <# .SYNOPSIS The counts of a measurement's items: X is match, Y is match + gap + unmeasured. #>
    param([object[]] $Items)
    $c = [ordered] @{ match = 0; gap = 0; unmeasured = 0; excluded = 0; x = 0; y = 0 }
    foreach ($item in $Items) { $c[[string] $item.state]++ }
    $c.x = $c.match
    $c.y = $c.match + $c.gap + $c.unmeasured
    return [pscustomobject] $c
}

function Get-GapTargets {
    <# .SYNOPSIS The pinned versions of -Upstreams as an ordered { key: version } map. #>
    param([object[]] $Upstreams)
    $map = [ordered] @{}
    foreach ($upstream in $Upstreams) { $map[$upstream.Key] = $upstream.Version }
    return $map
}

function Write-GapJsonFile {
    <# .SYNOPSIS Writes -Value as JSON, UTF-8 without a byte order mark, creating the folder. #>
    param([string] $Path, $Value)
    $directory = Split-Path $Path -Parent
    if ($directory -and -not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory -Force | Out-Null }
    $json = ($Value | ConvertTo-Json -Depth 10) + "`n"
    [System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($Path), $json, (New-Object System.Text.UTF8Encoding($false)))
}

function Get-GapCandidateCommit {
    <# .SYNOPSIS The commit of the tree holding -Candidate, else of this repository; '' outside git. #>
    param([string] $Candidate)
    $root = if ($Candidate -and (Test-Path -LiteralPath $Candidate)) { Split-Path -Parent $Candidate } else { $script:GapRepositoryRoot }
    $saved = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $commit = "$(& git -C $root rev-parse HEAD 2>$null)".Trim() } finally { $ErrorActionPreference = $saved }
    return $commit
}

function Invoke-GapProbeSelfTest {
    <#
    .SYNOPSIS
        Runs the self-test against Gap/Tools/Fixtures/probe/Write-ProbeEcho.ps1 and the
        shipped UpstreamVersions.json and GapUpstreams.json; one PASS or FAIL line per check.
    #>
    $echo = Join-Path $script:GapToolsDirectory 'Fixtures/probe/Write-ProbeEcho.ps1'
    $report = {
        param([string] $Name, [bool] $Passed, [string] $Detail)
        if ($Passed) { "PASS $Name" } else { "FAIL $Name - $Detail" }
    }
    $upstreams = @(Get-GapUpstreams)
    $keys = @($upstreams | ForEach-Object { $_.Key }) -join ','
    & $report 'every upstream UpstreamVersions.json pins has a profile and a GitHub repository' ($upstreams.Count -eq 10 -and @($upstreams | Where-Object { -not $_.Owner -or -not $_.Name -or @($_.Profile.programs).Count -eq 0 }).Count -eq 0) $keys
    $fd = Get-GapUpstream -Name 'FD' -Upstreams $upstreams
    $csvkit = Get-GapUpstream -Name 'csvkit' -Upstreams $upstreams
    & $report 'an upstream is found in any case, and a program prefix names the program only when there are several' ($fd.Key -ceq 'fd' -and (Get-GapItemPrefix $fd @($fd.Profile.programs)[0]) -ceq 'fd' -and (Get-GapItemPrefix $csvkit @($csvkit.Profile.programs)[1]) -ceq 'csvkit:csvcut') ''
    $threw = $false; try { Get-GapUpstream -Name 'nosuch' -Upstreams $upstreams | Out-Null } catch { $threw = $_.Exception.Message -match 'fd' }
    & $report 'an unknown upstream is refused, naming the pinned ones' $threw ''
    & $report 'a tag''s version number drops its v or jq- prefix' ((Get-GapVersionNumber 'v10.5.2') -ceq '10.5.2' -and (Get-GapVersionNumber 'jq-1.8.2') -ceq '1.8.2' -and (Get-GapVersionNumber '16.0.0') -ceq '16.0.0') ''

    $tricky = 'a b "c" \d\'
    $probe = Invoke-GapProbe -Upstream $fd -Arguments @($tricky, '') -CandidatePath $echo -ReferencePath $echo -TargetVersion 'v0.0.1' -Environment @{ GAP_PROBE_ADDED = 'yes'; GAP_PROBE_REMOVED = $null }
    $echoed = [System.Text.Encoding]::UTF8.GetString($probe.Candidate.Stdout) | ConvertFrom-Json
    $received = @($echoed.Arguments)
    & $report 'the candidate runs snip''s subcommand, and an argument with a space and a double quote arrives as one argument' ($received.Count -eq 3 -and $received[0] -ceq 'find' -and $received[1] -ceq $tricky -and $received[2] -eq '') ("received: " + ($received -join ' | '))
    $referenceEchoed = [System.Text.Encoding]::UTF8.GetString($probe.Reference.Stdout) | ConvertFrom-Json
    & $report 'the reference runs the upstream''s arguments alone' (@($referenceEchoed.Arguments).Count -eq 2 -and @($referenceEchoed.Arguments)[0] -ceq $tricky) ("received: " + (@($referenceEchoed.Arguments) -join ' | '))

    $homes = @('HOME', 'USERPROFILE', 'APPDATA', 'LOCALAPPDATA', 'XDG_CONFIG_HOME', 'XDG_CACHE_HOME' | ForEach-Object { $echoed.Environment.$_ })
    $hostCreated = @('AppData', 'Microsoft')
    $oneFolder = @($homes | Select-Object -Unique).Count -eq 1 -and $homes[0] -and $homes[0] -ne $env:USERPROFILE -and $homes[0] -ne $env:HOME
    & $report 'HOME, USERPROFILE, APPDATA, LOCALAPPDATA, XDG_CONFIG_HOME and XDG_CACHE_HOME point at one empty folder' ($oneFolder -and @($echoed.HomeItems | Where-Object { $_ -and $_ -notin $hostCreated }).Count -eq 0) ("folders: " + ($homes -join ' | ') + "; items: " + (@($echoed.HomeItems) -join ' | '))

    [Environment]::SetEnvironmentVariable('GAP_PROBE_REMOVED', 'leaked')
    try {
        $removal = Invoke-GapProbe -Upstream $fd -Arguments @('x') -CandidatePath $echo -ReferencePath $echo -TargetVersion '0.0.1' -Environment @{ GAP_PROBE_ADDED = 'yes'; HOME = 'override'; GAP_PROBE_REMOVED = $null }
    } finally {
        [Environment]::SetEnvironmentVariable('GAP_PROBE_REMOVED', $null)
    }
    $both = @($removal.Reference, $removal.Candidate | ForEach-Object { [System.Text.Encoding]::UTF8.GetString($_.Stdout) | ConvertFrom-Json })
    $environmentPassed = @($both | Where-Object { $_.Environment.GAP_PROBE_ADDED -eq 'yes' -and $_.Environment.HOME -eq 'override' -and $null -eq $_.Environment.GAP_PROBE_REMOVED }).Count -eq 2
    & $report 'an -Environment entry is passed and a $null entry removes the variable' $environmentPassed ("candidate stdout: " + [System.Text.Encoding]::UTF8.GetString($removal.Candidate.Stdout))

    $script:BeforeEachRunCalls = 0
    [void] (Invoke-GapProbe -Upstream $fd -Arguments @('x') -CandidatePath $echo -ReferencePath $echo -TargetVersion '0.0.1' -BeforeEachRun { $script:BeforeEachRunCalls++ })
    $withReference = $script:BeforeEachRunCalls
    $script:BeforeEachRunCalls = 0
    [void] (Invoke-GapProbe -Upstream $fd -Arguments @('x') -CandidatePath $echo -ReferencePath $echo -TargetVersion '9.9.9' -BeforeEachRun { $script:BeforeEachRunCalls++ })
    & $report '-BeforeEachRun runs before each binary: twice with a matching reference, once without' ($withReference -eq 2 -and $script:BeforeEachRunCalls -eq 1) ("calls: $withReference, then $($script:BeforeEachRunCalls)")

    $slow = Invoke-GapProbe -Upstream $fd -Arguments @('--probe-sleep', '30') -CandidatePath $echo -ReferencePath $echo -TargetVersion '9.9.9' -TimeoutSeconds 2
    $callerDirectory = (Get-Location).ProviderPath
    $startedIn = $echoed.WorkingDirectory
    & $report 'a run without -WorkingDirectory starts in a fresh folder, not the caller''s, deleted afterwards' ($startedIn -and $startedIn -ne $callerDirectory -and (Split-Path $startedIn -Leaf) -like 'gap-probe-cwd-*' -and -not (Test-Path -LiteralPath $startedIn)) ('started in: ' + $startedIn)
    & $report 'a run past -TimeoutSeconds reports TimedOut' ($slow.Candidate.TimedOut -and $null -eq $slow.Candidate.ExitCode) ("TimedOut=$($slow.Candidate.TimedOut) ExitCode=$($slow.Candidate.ExitCode)")

    $other = Get-GapReference -Upstream $fd -Program @($fd.Profile.programs)[0] -Path $echo -TargetVersion '0.0.11'
    $matched = Get-GapReference -Upstream $fd -Program @($fd.Profile.programs)[0] -Path $echo -TargetVersion 'v0.0.1'
    $versionPassed = (-not $other.Matches) -and $matched.Matches -and $null -eq $slow.Reference -and $null -ne $probe.Reference -and $probe.Candidate.ExitCode -eq 7
    & $report 'a reference whose version line names another version is reported as not matching' $versionPassed ("line: $($other.VersionLine)")

    $savedReference = $env:SNIP_UPSTREAM_FD
    $folder = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-probe-folder-' + [guid]::NewGuid().ToString('N'))
    try {
        $env:SNIP_UPSTREAM_FD = $echo
        $overridden = Get-GapReferencePath -Upstream $fd -Program @($fd.Profile.programs)[0]
        New-Item -ItemType Directory -Path $folder | Out-Null
        [System.IO.File]::WriteAllText((Join-Path $folder 'csvcut'), '')
        $savedCsvkit = $env:SNIP_UPSTREAM_CSVKIT
        $env:SNIP_UPSTREAM_CSVKIT = $folder
        $inFolder = Get-GapReferencePath -Upstream $csvkit -Program @($csvkit.Profile.programs)[1]
        $env:SNIP_UPSTREAM_CSVKIT = $savedCsvkit
    } finally { $env:SNIP_UPSTREAM_FD = $savedReference; Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue }
    & $report 'SNIP_UPSTREAM_<KEY> names the reference binary, or the folder its programs are found in' ($overridden -eq $echo -and $inFolder -eq (Join-Path $folder 'csvcut')) ("found: $overridden, $inFolder")

    $docs = Join-Path ([System.IO.Path]::GetTempPath()) ('gap-probe-docs-' + [guid]::NewGuid().ToString('N'))
    try {
        New-Item -ItemType Directory -Path (Join-Path $docs 'doc') -Force | Out-Null
        [System.IO.File]::WriteAllText((Join-Path $docs 'doc/fd.1'), ".TP`n.B \-H, \-\-hidden`nSee --no-hidden and --hidden.`n.B NO_COLOR`nand LS_COLORS, not a--b.`n")
        $options = @(Get-GapOptionInventory -Upstream $fd -Root $docs | ForEach-Object { $_.key }) -join ','
        $environment = @(Get-GapEnvironmentInventory -Upstream $fd -Root $docs | ForEach-Object { $_.key }) -join ','
        & $report 'the inventories read roff''s \- as -, keep each name once and sort them ordinally' ($options -ceq 'options:fd:--hidden,options:fd:--no-hidden' -and $environment -ceq 'environment:fd:LS_COLORS,environment:fd:NO_COLOR') "$options / $environment"
        $threw = $false; try { Get-GapOptionInventory -Upstream $csvkit -Root $docs | Out-Null } catch { $threw = $true }
        & $report 'an inventory whose documents are all missing throws' $threw ''
    } finally { Remove-Item -LiteralPath $docs -Recurse -Force -ErrorAction SilentlyContinue }
}
