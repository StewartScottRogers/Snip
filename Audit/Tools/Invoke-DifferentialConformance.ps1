<#
.SYNOPSIS
    Runs generated command lines through a pinned upstream binary and through the matching snip
    subcommand on the same fixture, and reports every case where they differ.

.DESCRIPTION
    Differential conformance for the conformance auditor. Each port's oracle is its pinned
    upstream release (UpstreamVersions.json, CLAUDE.md "Ports"): `snip find` against fd,
    `snip search` against rg, `snip json` against jq, and so on. Each case runs the upstream as
    `<upstream> <args>` and snip as `snip <command> <args>` (for csvkit, `snip csv <tool> <args>`),
    each in its own fresh copy of the same fixture tree, with the same bytes on standard input,
    and compares exit code, stdout and stderr byte for byte.

    Generator. The option grammar comes from the upstream's own help text (`--help`; Miller's
    `mlr help flags`): each option's long name, short alias and argument placeholder. Each case
    picks 0 to 3 options with System.Random(-Seed), gives each that takes an argument a value
    from a small pool chosen by its placeholder (files and directories of the fixture, a missing
    file, numbers including 0, -1 and a huge one, patterns, the empty string), and ends with a
    positional tail drawn from the upstream's own pool (a pattern, a filter, a file). The same
    -Seed, -Count and upstream binary always give the same argument lists. Options that run
    other programs, open a terminal user interface, a pager or a network port, or print
    something that differs between two runs of the same binary are excluded; $Excluded below
    lists each with its reason.

    Error-path sweep. After the random cases every run adds the same fixed sweep, numbered on
    from them and marked "sweep": true: every option of the grammar that takes a file or
    directory, not excluded, given one that does not exist (missing.txt), then the upstream's
    fixed lines ($SweepFixed: a missing positional file, an unknown option). The sweep depends
    only on the grammar, never on -Seed. -NoSweep or -Options leaves it out.

    Fixture. Every run gets its own copy of the same small tree (text files, two identical files
    for duff, a CSV, a JSON document, a subdirectory, a hidden file and an .ignore file), every
    file and directory dated 2026-01-01 UTC so listings agree. Standard input is three lines.

    Comparison: byte for byte on exit code, stdout and stderr, after only these normalisations,
    which undo what differs between two runs of the same binary:
      fixture path     each run's own fixture folder (either slash) becomes FIXTURE
      program name     the upstream's executable name, `snip <command>` or `snip` at a line
                       start (or after "[") becomes PROGRAM
    State the upstream's version with every comparison: summary.json carries the pinned version
    and the binary's own `--version` first line.

.PARAMETER Upstream
    The upstream to compare against: a key of UpstreamVersions.json (fd, ripgrep, fzf, duff, gdu,
    eza, bat, csvkit, jq, Miller). Its `command` is the snip subcommand.

.PARAMETER Tool
    For csvkit only: the csvkit tool (csvcut, csvgrep, csvjson, ...). Default csvcut.

.PARAMETER UpstreamPath
    The pinned upstream binary. Default: SNIP_UPSTREAM_<KEY> (SNIP_UPSTREAM_FD,
    SNIP_UPSTREAM_RIPGREP, ..., SNIP_UPSTREAM_MILLER; for csvkit SNIP_UPSTREAM_CSVKIT names the
    directory that holds the tools), set by Set-DifferentialEnvironment.ps1 / .sh; a directory
    there is joined with the executable name. Else the executable on PATH (fd, rg, fzf, duff,
    gdu, eza, bat, the csvkit tool, jq, mlr; fdfind, gdu-go and batcat as Debian names them).

.PARAMETER SnipPath
    The snip executable under test (alias -Candidate). Default: Snip.Console of this repository,
    built first with `dotnet build Hosts/Snip/Snip.Console -c Release`.

.PARAMETER Count
    How many random cases to generate. Default 100. The error-path sweep comes on top.

.PARAMETER Seed
    The generator's seed. Default 0.

.PARAMETER Options
    Only generate cases from these option names (long without dashes, or a short letter). Leaves
    out the error-path sweep.

.PARAMETER NoSweep
    Leave out the error-path sweep: only the random cases run.

.PARAMETER ListExcluded
    Print, as JSON, the options the random cases never use, and exit: for one -Upstream,
    { command, long: [...], prefixes: [...], short: [ { alias, long } ] }; without -Upstream, one such
    object per upstream key. A conformance plant whose trigger needs one of them cannot be
    observed by this method.

.PARAMETER SelfTest
    Check, on sample help texts and without any upstream binary, that the grammar is read from
    each help style, that random cases never use an excluded option or its short alias, that the
    sweep holds exactly the cases described above and does not depend on the seed, that the
    normalisations and the command-line quoting hold, and that -ListExcluded names every
    upstream; print PASS or FAIL per check, and exit.

.PARAMETER OutDirectory
    Where the cases and summary.json go. Default: a new folder under the temp directory.

.PARAMETER TimeoutSeconds
    The limit for one run. Default 30. A run over it is killed and its exit code recorded as
    "timeout".

.PARAMETER MemoryLimitMB
    The memory limit for one run. Default 2048. A run over it is killed and its exit code recorded
    as "memory". A run that writes more than 64 MiB is killed the same way, recorded as "output".
    Standard input is always written and closed, so no run waits on a terminal.

.PARAMETER ListOnly
    Print the generated argument lists, one case per line, and exit without running anything.

.OUTPUTS
    <OutDirectory>/summary.json: { upstream, command, pinnedVersion, upstreamVersion, upstreamPath,
    snipPath, snipCommit, seed, count, randomCount, sweepCount, same, different, normalisations,
    cases: [ { n, args, sweep, differences: [ "exitcode" | "stdout" | "stderr" ] } ] }, and for
    each case case-<n>/upstream and case-<n>/snip (fixture copy, stdout.bin, stderr.bin,
    exitcode.txt) plus, when they differ, case-<n>/repro.ps1 with both exact command lines.

.EXAMPLE
    powershell -NoProfile -File Audit/Tools/Invoke-DifferentialConformance.ps1 -Upstream fd -Count 10 -Seed 1 -OutDirectory $env:TEMP\diff

.EXAMPLE
    pwsh -NoProfile -File Audit/Tools/Invoke-DifferentialConformance.ps1 -Upstream csvkit -Tool csvcut -UpstreamPath ~/venv/bin
#>
param(
    [string]$Upstream,
    [string]$Tool = 'csvcut',
    [string]$UpstreamPath,
    [Alias('Candidate')][string]$SnipPath,
    [int]$Count = 100,
    [int]$Seed = 0,
    [string[]]$Options = @(),
    [string]$OutDirectory,
    [int]$TimeoutSeconds = 30,
    [int]$MemoryLimitMB = 2048,
    [switch]$ListOnly,
    [switch]$NoSweep,
    [switch]$ListExcluded,
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'
# Windows PowerShell 5.1 on Windows, PowerShell 7 elsewhere.
$OnWindows = $PSVersionTable.PSVersion.Major -lt 6 -or $IsWindows
$PowerShellExe = if ($OnWindows) { 'powershell' } else { 'pwsh' }
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
# Through powershell -File, "-Options a,b" arrives as one string.
$Options = @($Options | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim().TrimStart('-') } | Where-Object { $_ })

# The executable each upstream installs, then the names some distributions give it instead.
$ExecutableNames = [ordered]@{
    'fd' = @('fd', 'fdfind'); 'ripgrep' = @('rg'); 'fzf' = @('fzf'); 'duff' = @('duff'); 'gdu' = @('gdu', 'gdu-go')
    'eza' = @('eza'); 'bat' = @('bat', 'batcat'); 'csvkit' = @(); 'jq' = @('jq'); 'Miller' = @('mlr')
}

# Arguments always given to both, before the generated ones: what keeps a run non-interactive.
$BaseArguments = @{
    'gdu' = @('--non-interactive', '--no-progress'); 'bat' = @('--paging=never')
}

# The positional tail each case ends with, drawn from per upstream.
$TailPool = @{
    'fd'      = @(@(), @('a'), @('\.txt$'), @('-', 'sub'), @('e', 'sub'))
    'ripgrep' = @(@('alpha'), @('alpha', 'a.txt'), @('^b'), @('zzz'), @('[', 'a.txt'))
    'fzf'     = @(@('--filter=a'), @('--filter=gam'), @('--filter='), @('--filter=zzz'))
    'duff'    = @(@('a.txt', 'b.txt'), @('-r', '.'), @('c.csv'))
    'gdu'     = @(@('.'), @('sub'))
    'eza'     = @(@(), @('.'), @('sub'), @('a.txt', 'c.csv'))
    'bat'     = @(@('a.txt'), @('c.csv'), @('sub/e.md'), @('-'))
    'csvkit'  = @(@('c.csv'), @('-c', '1', 'c.csv'), @('-n', 'c.csv'), @('-'))
    'jq'      = @(@('.', 'd.json'), @('.a', 'd.json'), @('keys', 'd.json'), @('.b[]', 'd.json'), @('.['), @('-n', '1+1'))
    'Miller'  = @(@('--icsv', '--ojson', 'cat', 'c.csv'), @('--icsv', '--opprint', 'sort', '-f', 'name', 'c.csv'), @('--c2j', 'head', '-n', '1', 'c.csv'), @('--icsv', '--ojson', 'put', '$z = $size * 2', 'c.csv'))
}

# The fixed lines of the error-path sweep.
$SweepFixed = @{
    'fd'      = @(@('a', 'missing'), @('--snip-no-such-option'))
    'ripgrep' = @(@('alpha', 'missing.txt'), @('--snip-no-such-option', 'alpha'))
    'fzf'     = @(@('--snip-no-such-option'))
    'duff'    = @(@('missing.txt'), @('-r', 'missing'))
    'gdu'     = @(@('missing'), @('--snip-no-such-option'))
    'eza'     = @(@('missing'), @('--snip-no-such-option'))
    'bat'     = @(@('missing.txt'), @('--snip-no-such-option', 'a.txt'))
    'csvkit'  = @(@('missing.csv'), @('--snip-no-such-option', 'c.csv'))
    'jq'      = @(@('.', 'missing.json'), @('--snip-no-such-option', '.'), @('.[', 'd.json'))
    'Miller'  = @(@('--icsv', '--ojson', 'cat', 'missing.csv'), @('--snip-no-such-option'), @('--icsv', '--ojson', 'no-such-verb', 'c.csv'))
}

# Excluded options, each with why: compared separately (help, version), or a run would start
# another program, wait on a terminal, open a pager or a port, or print what differs between
# two runs of the same binary.
$CommonExcluded = [ordered]@{
    'help'    = 'prints the help text, compared separately'
    'version' = 'prints the version, compared separately'
}
$Excluded = @{
    'fd'      = [ordered]@{ 'exec' = 'runs another program'; 'exec-batch' = 'runs another program'; 'batch-size' = 'only with --exec-batch'; 'threads' = 'changes output order between runs' }
    'ripgrep' = [ordered]@{ 'pre' = 'runs another program'; 'pre-glob' = 'only with --pre'; 'search-zip' = 'runs a decompression program'; 'hostname-bin' = 'runs another program'; 'debug' = 'prints internal state'; 'trace' = 'prints internal state'; 'threads' = 'changes output order between runs'; 'pcre2-version' = 'prints the build, compared separately'; 'type-list' = 'prints the build''s type table, compared separately' }
    'fzf'     = [ordered]@{ 'preview' = 'runs another program'; 'bind' = 'can run another program'; 'listen' = 'opens a network port'; 'listen-unsafe' = 'opens a network port'; 'tmux' = 'opens a terminal multiplexer'; 'with-shell' = 'runs another program'; 'walker-root' = 'walks the user''s own files' }
    'duff'    = [ordered]@{}
    'gdu'     = [ordered]@{ 'interactive' = 'opens a terminal user interface'; 'show-disks' = 'lists this machine''s disks'; 'storage-path' = 'writes outside the fixture'; 'read-from-storage' = 'reads outside the fixture'; 'profiling' = 'opens a network port'; 'config-file' = 'reads the user''s own configuration'; 'write-config' = 'writes the user''s own configuration' }
    'eza'     = [ordered]@{ 'inode' = 'differs between two copies of the fixture'; 'git' = 'reads the enclosing repository'; 'git-repos' = 'reads the enclosing repository'; 'git-repos-no-status' = 'reads the enclosing repository'; 'git-ignore' = 'reads the enclosing repository' }
    'bat'     = [ordered]@{ 'pager' = 'starts a pager'; 'paging' = 'starts a pager'; 'config-file' = 'prints the user''s own configuration path'; 'config-dir' = 'prints the user''s own configuration path'; 'cache-dir' = 'prints the user''s own cache path'; 'diagnostic' = 'prints this machine''s environment'; 'acknowledgements' = 'prints the build''s acknowledgements' }
    'csvkit'  = [ordered]@{}
    'jq'      = [ordered]@{ 'run-tests' = 'runs a test file, compared separately'; 'build-configuration' = 'prints the build, compared separately' }
    'Miller'  = [ordered]@{ 'prepipe' = 'runs another program'; 'prepipex' = 'runs another program'; 'load' = 'reads a DSL file of the generator''s choosing'; 'mload' = 'reads DSL files of the generator''s choosing'; 'nr-progress-mod' = 'prints progress' }
}
# A long option starting with one of these is excluded too (Test-ExcludedOption).
$ExcludedPrefixes = @{ 'fzf' = @('preview', 'listen'); 'Miller' = @('prepipe') }
# Excluded options' short aliases, so a trigger written -x is known to be --exec. Pairs, not a
# hashtable: aliases can differ only in case.
$ExcludedShort = @{
    'fd'      = @(@('h', 'help'), @('V', 'version'), @('x', 'exec'), @('X', 'exec-batch'), @('j', 'threads'))
    'ripgrep' = @(@('h', 'help'), @('V', 'version'), @('z', 'search-zip'), @('j', 'threads'))
    'fzf'     = @(@('h', 'help'))
    'duff'    = @(@('h', 'help'), @('v', 'version'))
    'gdu'     = @(@('h', 'help'), @('v', 'version'), @('d', 'show-disks'))
    'eza'     = @(@('?', 'help'), @('v', 'version'))
    'bat'     = @(@('h', 'help'), @('V', 'version'))
    'csvkit'  = @(@('h', 'help'))
    'jq'      = @(@('h', 'help'), @('V', 'version'))
    'Miller'  = @(@('h', 'help'))
}

$Normalisations = @(
    'each run''s own fixture folder (either slash) -> FIXTURE',
    'the upstream executable name, "snip <command>" or "snip" at a line start or after "[" -> PROGRAM'
)

function Get-UpstreamTable {
    # UpstreamVersions.json's upstreams, keyed by name.
    $path = Join-Path $repo 'UpstreamVersions.json'
    if (-not (Test-Path -LiteralPath $path)) { throw "UpstreamVersions.json was not found at $path." }
    return (Get-Content -LiteralPath $path -Raw | ConvertFrom-Json).upstreams
}

function Get-ExcludedLong([string]$Key) {
    $all = [ordered]@{}
    foreach ($k in $CommonExcluded.Keys) { $all[$k] = $CommonExcluded[$k] }
    if ($Excluded.ContainsKey($Key)) { foreach ($k in $Excluded[$Key].Keys) { $all[$k] = $Excluded[$Key][$k] } }
    return $all
}

function Get-ExcludedShort([string]$Key) {
    if (-not $ExcludedShort.ContainsKey($Key)) { return @() }
    return @($ExcludedShort[$Key] | ForEach-Object { [pscustomobject]@{ alias = $_[0]; long = $_[1] } })
}

function Get-ExcludedPrefixes([string]$Key) {
    if ($ExcludedPrefixes.ContainsKey($Key)) { return @($ExcludedPrefixes[$Key]) }
    return @()
}

function Test-ExcludedOption($Option, [string]$Key) {
    $long = Get-ExcludedLong $Key
    if ($Option.Long -and $long.Contains($Option.Long)) { return $true }
    foreach ($prefix in @(Get-ExcludedPrefixes $Key)) { if ($Option.Long -and $Option.Long -like "$prefix*") { return $true } }
    if ($Option.Short -and @(Get-ExcludedShort $Key | Where-Object { $_.alias -ceq $Option.Short }).Count) { return $true }
    return $false
}

function Read-OptionGrammar([string[]]$HelpLines) {
    # One entry per option line of a help text: Long ('' for a short-only option), Short and
    # Placeholder ('' for a flag). Reads clap (fd, rg, bat: "-e, --extension <ext>"), getopt and
    # jq ("-n, --null-input"), argparse (csvkit: "-c COLUMNS, --columns COLUMNS"), cobra (gdu:
    # "-i, --ignore-dirs strings"), eza ("-s, --sort=(field)"), fzf ("--height=HEIGHT[%]"), duff
    # ("-f FORMAT") and Miller ("--ifs {string}").
    $grammar = @()
    $seen = @{}
    $placeholder = '(<[^>]+>|\[[^\]]+\]|\([^)]+\)|\{[^}]+\}|[A-Z][A-Z0-9_-]*(?:\[[^\]]*\])?|(?:string|strings|int|uint|float|duration|stringArray|stringSlice)\b)'
    foreach ($line in $HelpLines) {
        $text = "$line"
        $long = ''; $short = ''; $arg = ''
        if ($text -match "^\s*(?:-([A-Za-z0-9?])(?:[ =]$placeholder)?,\s+)?--([A-Za-z0-9][A-Za-z0-9-]*)(?:[ =]$placeholder)?(?:\.\.\.)?(?:\s|,|$)") {
            $short = "$($Matches[1])"; $long = $Matches[3]
            $arg = if ($Matches[4]) { $Matches[4] } elseif ($Matches[2]) { $Matches[2] } else { '' }
        } elseif ($text -match "^\s*-([A-Za-z0-9?])(?:[ =]$placeholder)?(?:\s{2,}|\s*$)") {
            $short = $Matches[1]; $arg = "$($Matches[2])"
        } else { continue }
        $id = if ($long) { "--$long" } else { "-$short" }
        if ($seen.ContainsKey($id)) { continue }
        $seen[$id] = $true
        $grammar += [pscustomobject]@{ Long = $long; Short = $short; Placeholder = $arg }
    }
    return $grammar
}

function Get-HelpArguments([string]$Key) {
    if ($Key -eq 'Miller') { return @('help', 'flags') }
    return @('--help')
}

function Test-TakesFile([string]$Placeholder, [string]$Long) {
    # A placeholder naming a file, path or directory, or an option whose name ends in one.
    if (-not $Placeholder) { return $false }
    return ($Placeholder.ToLowerInvariant() -match 'file|path|dir') -or ($Long.ToLowerInvariant() -match '(^|-)(file|path|dir|directory)s?$')
}

function Get-ValuePool([string]$Placeholder, [string]$Long) {
    $p = "$Placeholder $Long".ToLowerInvariant()
    if (Test-TakesFile $Placeholder $Long) { return @('a.txt', 'sub', 'missing.txt', '') }
    if ($p -match 'column') { return @('1', 'name', '1,2', 'x', '') }
    if ($p -match 'num|int|depth|count|size|limit|max|min|width|lines|height|threads|level|bytes|seconds|time') { return @('0', '-1', '1', '2', '99999999999999999999', '3.5') }
    if ($p -match 'pattern|regex|glob|ext|query|filter|match|string') { return @('a', '*.txt', 'txt', '[', '') }
    if ($p -match 'format|field|style|sort|when|colou?r|theme|language|type|mode|sep|delim|char') { return @('auto', 'never', 'name', 'json', ',', 'x') }
    return @('', 'x', '1', '-', 'a.txt')
}

function Get-OptionText($Option, [System.Random]$Random) {
    if ($Option.Long -and $Option.Short -and $Random.Next(2) -eq 0) { return "-$($Option.Short)" }
    if ($Option.Long) { return "--$($Option.Long)" }
    return "-$($Option.Short)"
}

function New-Cases([object[]]$Grammar, [string]$Key, [int]$HowMany, [int]$RandomSeed) {
    $pool = @($Grammar | Where-Object { -not (Test-ExcludedOption $_ $Key) })
    if ($Options.Count) { $pool = @($pool | Where-Object { ($_.Long -and $Options -contains $_.Long) -or ($_.Short -and $Options -ccontains $_.Short) }) }
    if (-not $pool.Count) { throw 'No option is left to generate cases from.' }
    $tails = @($TailPool[$Key])
    $random = New-Object System.Random $RandomSeed
    $cases = @()
    for ($n = 1; $n -le $HowMany; $n++) {
        $arguments = @()
        $picks = $random.Next(4)
        if ($Options.Count -and $picks -eq 0) { $picks = 1 }
        for ($k = 0; $k -lt $picks; $k++) {
            $option = $pool[$random.Next($pool.Count)]
            $arguments += Get-OptionText $option $random
            if ($option.Placeholder) {
                $values = @(Get-ValuePool $option.Placeholder $option.Long)
                $arguments += $values[$random.Next($values.Count)]
            }
        }
        $arguments += @($tails[$random.Next($tails.Count)])
        $cases += , @($arguments)
    }
    return $cases
}

function New-SweepCases([object[]]$Grammar, [string]$Key) {
    # The fixed error-path sweep: every file-taking option with a missing file, then $SweepFixed.
    $cases = @()
    $tail = @(@($TailPool[$Key])[0])
    foreach ($option in @($Grammar | Where-Object { (Test-TakesFile $_.Placeholder $_.Long) -and -not (Test-ExcludedOption $_ $Key) })) {
        $name = if ($option.Long) { "--$($option.Long)" } else { "-$($option.Short)" }
        $cases += , @(@($name, 'missing.txt') + $tail)
    }
    foreach ($fixed in @($SweepFixed[$Key])) { $cases += , @($fixed) }
    return $cases
}

function ConvertTo-CommandLineArgument([string]$Text) {
    # One argument quoted for CommandLineToArgvW and the C runtime's parser (what .NET's
    # ArgumentList does), so Windows PowerShell 5.1, which has no ArgumentList, passes it intact.
    if ($Text.Length -gt 0 -and $Text -notmatch '[\s"]') { return $Text }
    $builder = New-Object System.Text.StringBuilder
    [void]$builder.Append('"')
    $backslashes = 0
    foreach ($c in $Text.ToCharArray()) {
        if ($c -eq '\') { $backslashes++; continue }
        if ($c -eq '"') { [void]$builder.Append('\', 2 * $backslashes + 1); $backslashes = 0; [void]$builder.Append('"'); continue }
        if ($backslashes) { [void]$builder.Append('\', $backslashes); $backslashes = 0 }
        [void]$builder.Append($c)
    }
    if ($backslashes) { [void]$builder.Append('\', 2 * $backslashes) }
    [void]$builder.Append('"')
    return $builder.ToString()
}

function ConvertTo-Quoted([string]$Text) { return "'" + $Text.Replace("'", "''") + "'" }

$FixtureFiles = [ordered]@{
    'a.txt'     = "alpha`nbeta`n"
    'b.txt'     = "alpha`nbeta`n"
    'c.csv'     = "name,size`nalpha,1`nbeta,2`n"
    'd.json'    = "{`"a`":1,`"b`":[1,2],`"c`":`"x`"}`n"
    'sub/e.md'  = "# Title`n`nalpha`n"
    '.hidden'   = "hidden`n"
    '.ignore'   = "*.log`n"
    'x.log'     = "alpha log`n"
}
$StandardInput = "alpha`nbeta`ngamma`n"

function New-Fixture([string]$Folder) {
    # The same tree for every run, dated 2026-01-01 UTC so listings agree.
    New-Item -ItemType Directory -Force (Join-Path $Folder 'sub') | Out-Null
    foreach ($name in $FixtureFiles.Keys) {
        [IO.File]::WriteAllText((Join-Path $Folder $name), $FixtureFiles[$name], (New-Object System.Text.UTF8Encoding $false))
    }
    $date = [datetime]::new(2026, 1, 1, 0, 0, 0, [DateTimeKind]::Utc)
    foreach ($item in @(Get-ChildItem -LiteralPath $Folder -Recurse -Force) + @(Get-Item -LiteralPath $Folder)) { $item.LastWriteTimeUtc = $date }
}

function Invoke-Run([string]$Exe, [string[]]$Arguments, [string]$Folder, [int]$Seconds, [int]$MemoryMB) {
    # Runs $Exe with $Arguments in a fresh fixture under $Folder\fixture, standard input
    # $StandardInput; writes stdout.bin, stderr.bin and exitcode.txt into $Folder.
    $fixture = Join-Path $Folder 'fixture'
    New-Fixture $fixture
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    $info.Arguments = ($Arguments | ForEach-Object { ConvertTo-CommandLineArgument $_ }) -join ' '
    $info.WorkingDirectory = $fixture
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.CreateNoWindow = $true
    $info.EnvironmentVariables['NO_COLOR'] = '1'
    $info.EnvironmentVariables['TERM'] = 'dumb'
    $process = [System.Diagnostics.Process]::Start($info)
    $stdout = New-Object System.IO.MemoryStream
    $stderr = New-Object System.IO.MemoryStream
    $outTask = $process.StandardOutput.BaseStream.CopyToAsync($stdout)
    $errTask = $process.StandardError.BaseStream.CopyToAsync($stderr)
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes($StandardInput)
        $process.StandardInput.BaseStream.Write($bytes, 0, $bytes.Length)
        $process.StandardInput.Close()
    } catch { }
    $exit = ''
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    while (-not $process.WaitForExit(50)) {
        $process.Refresh()
        if ([Math]::Max($process.WorkingSet64, $process.PrivateMemorySize64) -gt $MemoryMB * 1MB) { $exit = 'memory' }
        elseif ($stdout.Length + $stderr.Length -gt 64MB) { $exit = 'output' }
        elseif ($clock.Elapsed.TotalSeconds -ge $Seconds) { $exit = 'timeout' }
        if ($exit) {
            if ($OnWindows) { & taskkill /PID $process.Id /T /F 2>&1 | Out-Null } else { try { $process.Kill() } catch { } }
            break
        }
    }
    if (-not $exit) {
        $process.WaitForExit()
        $exit = "$($process.ExitCode)"
    }
    [void]$outTask.Wait(5000); [void]$errTask.Wait(5000)
    [IO.File]::WriteAllBytes((Join-Path $Folder 'stdout.bin'), $stdout.ToArray())
    [IO.File]::WriteAllBytes((Join-Path $Folder 'stderr.bin'), $stderr.ToArray())
    [IO.File]::WriteAllText((Join-Path $Folder 'exitcode.txt'), $exit)
    return $fixture
}

function Get-Normalised([string]$Path, [string]$Fixture, [string[]]$ProgramNames) {
    if (-not (Test-Path -LiteralPath $Path)) { return '<missing>' }
    $latin1 = [Text.Encoding]::GetEncoding(28591)
    $text = $latin1.GetString([IO.File]::ReadAllBytes($Path))
    if ($Fixture) {
        foreach ($form in @($Fixture, $Fixture.Replace('\', '/'), $Fixture.Replace('/', '\')) | Select-Object -Unique) {
            $text = $text.Replace($form, 'FIXTURE')
        }
    }
    foreach ($name in @($ProgramNames | Where-Object { $_ } | Sort-Object Length -Descending)) {
        $text = [regex]::Replace($text, "(?m)^(\[?)$([regex]::Escape($name))(?=[\s:\]])", '${1}PROGRAM')
    }
    return $text
}

function Resolve-UpstreamExecutable([string]$Key) {
    $names = if ($Key -eq 'csvkit') { @($Tool) } else { @($ExecutableNames[$Key]) }
    $fromPath = {
        param([string]$Path)
        if (Test-Path -LiteralPath $Path -PathType Container) {
            foreach ($name in $names) {
                foreach ($file in @($name, "$name.exe")) {
                    $candidate = Join-Path $Path $file
                    if (Test-Path -LiteralPath $candidate -PathType Leaf) { return (Resolve-Path -LiteralPath $candidate).Path }
                }
            }
            return $null
        }
        if (Test-Path -LiteralPath $Path -PathType Leaf) { return (Resolve-Path -LiteralPath $Path).Path }
        return $null
    }
    if ($UpstreamPath) {
        $found = & $fromPath $UpstreamPath
        if (-not $found) { throw "-UpstreamPath $UpstreamPath holds no $($names -join ' or ')." }
        return $found
    }
    $variable = "SNIP_UPSTREAM_$($Key.ToUpperInvariant())"
    $value = [Environment]::GetEnvironmentVariable($variable)
    if ($value) {
        $found = & $fromPath $value
        if ($found) { return $found }
        Write-Warning "$variable is $value, which holds no $($names -join ' or '); looking on PATH."
    }
    foreach ($name in $names) {
        $onPath = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($onPath) { return $onPath.Source }
    }
    throw "The pinned $Key binary was not found: pass -UpstreamPath, set $variable (Set-DifferentialEnvironment.ps1 / .sh describes how), or put $($names -join ' or ') on PATH."
}

if ($ListExcluded) {
    $describe = {
        param([string]$Key)
        $entry = (Get-UpstreamTable).PSObject.Properties | Where-Object { $_.Name -eq $Key } | Select-Object -First 1
        [pscustomobject]@{ command = "$(if ($entry) { $entry.Value.command })"; long = @((Get-ExcludedLong $Key).Keys); prefixes = @(Get-ExcludedPrefixes $Key); short = @(Get-ExcludedShort $Key) }
    }
    if ($Upstream) {
        Write-Output (& $describe $Upstream | ConvertTo-Json -Depth 4)
    } else {
        $all = [ordered]@{}
        foreach ($key in $ExecutableNames.Keys) { $all[$key] = & $describe $key }
        Write-Output ([pscustomobject]$all | ConvertTo-Json -Depth 5)
    }
    exit 0
}

if ($SelfTest) {
    $failed = 0
    function Check([string]$Name, [bool]$Ok, [string]$Detail) { if (-not $Ok) { $script:failed++ }; Write-Host "$(if ($Ok) { 'PASS' } else { 'FAIL' }) ${Name}: $Detail" }
    $fdHelp = @(
        'Usage: fd [OPTIONS] [pattern] [path]...',
        '  -H, --hidden                     Search hidden files and directories',
        '  -e, --extension <ext>            Filter by file extension',
        '  -x, --exec <cmd>...              Execute a command for each search result',
        '  -X, --exec-batch <cmd>...        Execute a command with all search results at once',
        '      --ignore-file <path>         Add a custom ignore-file in .gitignore format',
        '  -d, --max-depth <depth>          Set maximum search depth',
        '  -h, --help                       Print help')
    $grammar = @(Read-OptionGrammar $fdHelp)
    Check 'a clap help text gives each option once' ((@($grammar | ForEach-Object { "$($_.Short)|$($_.Long)|$($_.Placeholder)" }) -join ' ') -eq 'H|hidden| e|extension|<ext> x|exec|<cmd> X|exec-batch|<cmd> |ignore-file|<path> d|max-depth|<depth> h|help|') (@($grammar | ForEach-Object { "$($_.Short)|$($_.Long)|$($_.Placeholder)" }) -join ' ')
    $styles = @(Read-OptionGrammar @(
        '  -c COLUMNS, --columns COLUMNS',
        '  -i, --ignore-dirs strings   Paths to ignore',
        '  -s, --sort=(field)          which field to sort by',
        '  -n, --null-input            use `null` as the single input value',
        '  -f FORMAT  Output format',
        '  -r         Recurse'))
    Check 'argparse, cobra, eza, jq and duff help lines are read' ((@($styles | ForEach-Object { "$($_.Short)|$($_.Long)|$($_.Placeholder)" }) -join ' ') -eq 'c|columns|COLUMNS i|ignore-dirs|strings s|sort|(field) n|null-input| f||FORMAT r||') (@($styles | ForEach-Object { "$($_.Short)|$($_.Long)|$($_.Placeholder)" }) -join ' ')
    $random = @(New-Cases $grammar 'fd' 400 5 | ForEach-Object { $_ -join ' ' })
    $usesExcluded = @($random | Where-Object { $_ -cmatch '(^|\s)(--exec|--exec-batch|-x|-X|--help|-h)(\s|$)' })
    Check 'random cases never use an excluded option or its short alias' ($random.Count -eq 400 -and -not $usesExcluded.Count) "$($usesExcluded.Count) of $($random.Count)"
    Check 'the same seed gives the same cases' (((New-Cases $grammar 'fd' 400 5 | ForEach-Object { $_ -join ' ' }) -join '|') -eq ($random -join '|')) "$($random.Count) cases"
    $sweep = @(New-SweepCases $grammar 'fd' | ForEach-Object { $_ -join ' ' })
    $want = @('--ignore-file missing.txt', 'a missing', '--snip-no-such-option')
    Check 'the sweep is every file option with a missing file, then the fixed lines' (($sweep -join '|') -eq ($want -join '|')) ($sweep -join ' | ')
    Check 'every upstream has a tail pool and a sweep' (@($ExecutableNames.Keys | Where-Object { -not $TailPool.ContainsKey($_) -or -not $SweepFixed.ContainsKey($_) -or -not $Excluded.ContainsKey($_) }).Count -eq 0) ($ExecutableNames.Keys -join ', ')
    $keys = @((Get-UpstreamTable).PSObject.Properties.Name)
    Check 'the upstreams are UpstreamVersions.json''s' ((@($keys | Sort-Object) -join ',') -eq (@($ExecutableNames.Keys | Sort-Object) -join ',')) ($keys -join ', ')
    $work = Join-Path ([IO.Path]::GetTempPath()) "diffconf-selftest-$PID"
    try {
        New-Item -ItemType Directory -Force $work | Out-Null
        $sample = Join-Path $work 'stderr.bin'
        $fixture = Join-Path $work 'fixture'
        [IO.File]::WriteAllText($sample, "[fd error]: Search path '$fixture/x' is not a directory.`nfd: x`nsnip find: y`n[snip find error]: z`n")
        $normal = Get-Normalised $sample $fixture @('fd', 'snip find', 'snip')
        Check 'the fixture path and program names are normalised' ($normal -ceq "[PROGRAM error]: Search path 'FIXTURE/x' is not a directory.`nPROGRAM: x`nPROGRAM: y`n[PROGRAM error]: z`n") $normal
        New-Fixture $fixture
        $dates = @(Get-ChildItem -LiteralPath $fixture -Recurse -Force | Where-Object { $_.LastWriteTimeUtc -ne [datetime]::new(2026, 1, 1, 0, 0, 0, [DateTimeKind]::Utc) })
        Check 'the fixture holds every file, each dated 2026-01-01' (@(Get-ChildItem -LiteralPath $fixture -Recurse -Force -File).Count -eq $FixtureFiles.Count -and $dates.Count -eq 0) "$($dates.Count) misdated"
        foreach ($limit in @(
                @{ name = 'memory'; code = '$a = New-Object byte[] 400MB; for ($i = 0; $i -lt $a.Length; $i += 4096) { $a[$i] = 1 }; Start-Sleep 60'; seconds = 60; mb = 200 },
                @{ name = 'timeout'; code = 'Start-Sleep 60'; seconds = 2; mb = 2048 })) {
            $folder = Join-Path $work "limit-$($limit.name)"
            $null = Invoke-Run (Get-Process -Id $PID).Path @('-NoProfile', '-Command', $limit.code) $folder $limit.seconds $limit.mb
            $code = [IO.File]::ReadAllText((Join-Path $folder 'exitcode.txt'))
            Check "a run over the $($limit.name) limit is killed and recorded as such" ($code -eq $limit.name) $code
        }
    } finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
    $quoted = @('a', '', 'a b', 'say "hi"', 'c:\dir\', '$z = $size * 2' | ForEach-Object { ConvertTo-CommandLineArgument $_ }) -join ' '
    Check 'arguments are quoted for the C runtime' ($quoted -ceq 'a "" "a b" "say \"hi\"" c:\dir\ "$z = $size * 2"') $quoted
    $listed = & $PowerShellExe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -ListExcluded | Out-String | ConvertFrom-Json
    $fdListed = $listed.fd
    Check '-ListExcluded names every upstream, and fd''s --exec and -x' (@($listed.PSObject.Properties).Count -eq 10 -and @($fdListed.long) -contains 'exec' -and @($fdListed.short | Where-Object { $_.alias -ceq 'x' -and $_.long -eq 'exec' }).Count -eq 1) "$(@($listed.PSObject.Properties).Count) upstreams"
    exit $(if ($failed) { 1 } else { 0 })
}

if (-not $Upstream) { throw 'Give the upstream to compare against with -Upstream: one of fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit, jq, Miller.' }
$table = Get-UpstreamTable
$entry = $table.PSObject.Properties | Where-Object { $_.Name -eq $Upstream } | Select-Object -First 1
if (-not $entry) { throw "-Upstream $Upstream is not in UpstreamVersions.json; it has $(@($table.PSObject.Properties.Name) -join ', ')." }
$Upstream = $entry.Name
$command = $entry.Value.command
$pinned = $entry.Value.version
$upstreamExe = Resolve-UpstreamExecutable $Upstream
$upstreamName = [IO.Path]::GetFileNameWithoutExtension($upstreamExe)
$upstreamVersion = "$(& { $ErrorActionPreference = 'Continue'; & $upstreamExe --version 2>&1 } | Select-Object -First 1)".Trim()
$pinnedNumber = ($pinned -replace '^(v|jq-)', '')
if ($upstreamVersion -notmatch [regex]::Escape($pinnedNumber)) {
    Write-Warning "$upstreamExe says '$upstreamVersion', not the pinned ${pinned}: the comparison is against an unpinned oracle."
}

$helpLines = @(& { $ErrorActionPreference = 'Continue'; & $upstreamExe @(Get-HelpArguments $Upstream) 2>&1 } | ForEach-Object { "$_" })
$grammar = @(Read-OptionGrammar $helpLines)
if (-not $grammar.Count) { throw "No option was read from '$upstreamExe $(Get-HelpArguments $Upstream)'." }
$cases = @(New-Cases $grammar $Upstream $Count $Seed)
$randomCount = $cases.Count
if (-not $NoSweep -and -not $Options.Count) { $cases += @(New-SweepCases $grammar $Upstream) }
$base = if ($BaseArguments.ContainsKey($Upstream)) { @($BaseArguments[$Upstream]) } else { @() }
$snipPrefix = if ($Upstream -eq 'csvkit') { @($command, $Tool) } else { @($command) }

if ($ListOnly) {
    $n = 0
    foreach ($case in $cases) { $n++; Write-Output ("{0}: {1}" -f $n, (@($base + $case) -join ' ')) }
    exit 0
}

if (-not $SnipPath) {
    Write-Host 'building Snip.Console (Release) as the snip under test ...'
    $ErrorActionPreference = 'Continue'
    & dotnet build (Join-Path $repo 'Hosts/Snip/Snip.Console') -c Release -nologo -v q 2>&1 | Out-Null
    $ErrorActionPreference = 'Stop'
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build Hosts/Snip/Snip.Console -c Release failed.' }
    $SnipPath = @(Get-ChildItem (Join-Path $repo 'Hosts/Snip/Snip.Console/bin/Release') -Recurse -File -Filter $(if ($OnWindows) { 'snip.exe' } else { 'snip' }) | Sort-Object LastWriteTime -Descending)[0].FullName
}
$SnipPath = (Resolve-Path $SnipPath).Path
$snipCommit = "$(& { $ErrorActionPreference = 'Continue'; git -C $repo rev-parse HEAD 2>$null })".Trim()
if (-not $OutDirectory) { $OutDirectory = Join-Path ([IO.Path]::GetTempPath()) ('differential-' + $Upstream + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
New-Item -ItemType Directory -Force $OutDirectory | Out-Null
$OutDirectory = (Resolve-Path $OutDirectory).Path
$programNames = @($upstreamName, "snip $command", 'snip') + $(if ($Upstream -eq 'csvkit') { @("snip $command $Tool") } else { @() })

Write-Host "upstream: $Upstream $pinned ($upstreamVersion) at $upstreamExe"
Write-Host "snip:     $SnipPath $($snipPrefix -join ' ') at $snipCommit; $($cases.Count) cases"
$results = @()
$same = 0
$n = 0
foreach ($case in $cases) {
    $n++
    $arguments = @($base + $case)
    $caseDir = Join-Path $OutDirectory "case-$n"
    $upstreamDir = Join-Path $caseDir 'upstream'
    $snipDir = Join-Path $caseDir 'snip'
    $upstreamFixture = Invoke-Run $upstreamExe $arguments $upstreamDir $TimeoutSeconds $MemoryLimitMB
    $snipFixture = Invoke-Run $SnipPath (@($snipPrefix) + $arguments) $snipDir $TimeoutSeconds $MemoryLimitMB

    $differences = @()
    foreach ($pair in @(@('exitcode', 'exitcode.txt'), @('stdout', 'stdout.bin'), @('stderr', 'stderr.bin'))) {
        $a = Get-Normalised (Join-Path $upstreamDir $pair[1]) $upstreamFixture $programNames
        $b = Get-Normalised (Join-Path $snipDir $pair[1]) $snipFixture $programNames
        if ($a -cne $b) { $differences += $pair[0] }
    }
    if ($differences.Count) {
        $upstreamLine = "& $(ConvertTo-Quoted $upstreamExe) $(($arguments | ForEach-Object { ConvertTo-Quoted $_ }) -join ' ')"
        $snipLine = "& $(ConvertTo-Quoted $SnipPath) $((@($snipPrefix) + $arguments | ForEach-Object { ConvertTo-Quoted $_ }) -join ' ')"
        [IO.File]::WriteAllText((Join-Path $caseDir 'repro.ps1'),
            "# Case $n, seed ${Seed}: $($arguments -join ' ')`r`n# Differs in: $($differences -join ', ')`r`n# Run each from its own fixture folder (case-$n\upstream\fixture, case-$n\snip\fixture), standard input three lines: alpha, beta, gamma.`r`n$upstreamLine`r`n$snipLine`r`n")
    } else { $same++ }
    $results += [ordered]@{ n = $n; args = $arguments; sweep = $n -gt $randomCount; differences = $differences }
    Write-Host ("case {0,3}: {1,-24} {2}" -f $n, $(if ($differences.Count) { $differences -join ',' } else { 'same' }), ($arguments -join ' '))
}

$summary = [ordered]@{
    upstream = $Upstream; command = (@($snipPrefix) -join ' '); pinnedVersion = $pinned; upstreamVersion = $upstreamVersion; upstreamPath = $upstreamExe
    snipPath = $SnipPath; snipCommit = $snipCommit
    seed = $Seed; count = $cases.Count; randomCount = $randomCount; sweepCount = $cases.Count - $randomCount; same = $same; different = $cases.Count - $same
    normalisations = $Normalisations; cases = $results
}
$json = [pscustomobject]$summary | ConvertTo-Json -Depth 6
[IO.File]::WriteAllText((Join-Path $OutDirectory 'summary.json'), $json)
Write-Host "same $same, different $($cases.Count - $same); $(Join-Path $OutDirectory 'summary.json')"
