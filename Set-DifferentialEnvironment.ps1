<#
.SYNOPSIS
Points the differential tests at the pinned upstream binaries, for the calling session, with no interaction.

.DESCRIPTION
Run it in your session, dot-sourced or with the call operator, so the variables stay set:
". .\Set-DifferentialEnvironment.ps1" or "& .\Set-DifferentialEnvironment.ps1". (powershell -File runs it
in a child process whose variables end with it.) It defines nothing in your session but the variables below.

For each upstream in UpstreamVersions.json it looks for the upstream's executable, runs its version
option, and compares the version it reports with the pinned one. When they match it sets, for the
current process only:

  SNIP_UPSTREAM_FD       fd (fd, or fdfind as Debian and Ubuntu name it)
  SNIP_UPSTREAM_RIPGREP  rg
  SNIP_UPSTREAM_FZF      fzf
  SNIP_UPSTREAM_DUFF     duff
  SNIP_UPSTREAM_GDU      gdu (or gdu-go, as some distributions name it)
  SNIP_UPSTREAM_EZA      eza
  SNIP_UPSTREAM_EZA_GNU  eza-gnu, the glibc build of eza, on Linux x86_64 only (ADR-0572)
  SNIP_UPSTREAM_BAT      bat (or batcat, as Debian and Ubuntu name it)
  SNIP_UPSTREAM_CSVKIT   the directory holding csvkit's tools (csvcut, csvgrep, csvjson, ...), found by csvcut
  SNIP_UPSTREAM_JQ       jq
  SNIP_UPSTREAM_MILLER   mlr
  SNIP_UPSTREAM_DIFFUTILS  GNU diff (diff), pinned under "oracles"

Each variable holds an absolute path. A variable whose upstream is missing, or reports another version,
is removed, so a differential test never compares Snip with the wrong release; such a test ends
Inconclusive. The script prints one line per upstream - found, wrong version or missing - and for each
one not found at its pinned version, where that release is published. It installs and downloads nothing.

The search order is -UpstreamDirectory (when given), then every folder on PATH.

.PARAMETER UpstreamDirectory
A folder holding the pinned upstream binaries (for example one you unpacked the release assets into),
searched before PATH. Its csvkit tools may sit in it or in its "csvkit" subfolder, and diff in its
"diffutils" subfolder, where Get-UpstreamBinaries.ps1 puts it.

.PARAMETER RequireAll
Fail with an error when any upstream is missing or reports another version, after setting the rest.

.EXAMPLE
. .\Set-DifferentialEnvironment.ps1

.EXAMPLE
. .\Set-DifferentialEnvironment.ps1 -UpstreamDirectory C:\Tools\snip-upstreams -RequireAll
#>
[CmdletBinding()]
param([string]$UpstreamDirectory, [switch]$RequireAll)

& {
    param([string]$UpstreamDirectory, [bool]$RequireAll, [string]$Root)

    $ErrorActionPreference = 'Stop'

    # Key in UpstreamVersions.json -> variable, executable names in search order, and the option that
    # prints the version. csvkit is located by csvcut, and its variable holds the folder.
    $upstreams = @(
        @{ Key = 'fd';      Variable = 'SNIP_UPSTREAM_FD';      Names = @('fd', 'fdfind');  VersionOption = '--version'; Folder = $false }
        @{ Key = 'ripgrep'; Variable = 'SNIP_UPSTREAM_RIPGREP'; Names = @('rg');            VersionOption = '--version'; Folder = $false }
        @{ Key = 'fzf';     Variable = 'SNIP_UPSTREAM_FZF';     Names = @('fzf');           VersionOption = '--version'; Folder = $false }
        @{ Key = 'duff';    Variable = 'SNIP_UPSTREAM_DUFF';    Names = @('duff');          VersionOption = '-v';        Folder = $false }
        @{ Key = 'gdu';     Variable = 'SNIP_UPSTREAM_GDU';     Names = @('gdu', 'gdu-go'); VersionOption = '--version'; Folder = $false }
        @{ Key = 'eza';     Variable = 'SNIP_UPSTREAM_EZA';     Names = @('eza');           VersionOption = '--version'; Folder = $false }
        @{ Key = 'bat';     Variable = 'SNIP_UPSTREAM_BAT';     Names = @('bat', 'batcat'); VersionOption = '--version'; Folder = $false }
        @{ Key = 'csvkit';  Variable = 'SNIP_UPSTREAM_CSVKIT';  Names = @('csvcut');        VersionOption = '--version'; Folder = $true }
        @{ Key = 'jq';      Variable = 'SNIP_UPSTREAM_JQ';      Names = @('jq');            VersionOption = '--version'; Folder = $false }
        @{ Key = 'Miller';  Variable = 'SNIP_UPSTREAM_MILLER';  Names = @('mlr');           VersionOption = '--version'; Folder = $false }
        @{ Key = 'diffutils'; Variable = 'SNIP_UPSTREAM_DIFFUTILS'; Names = @('diff');      VersionOption = '--version'; Folder = $false }
    )

    # The pinned Linux x86_64 eza is built with musl, which shows no time a file was made (ADR-0572).
    if ($PSVersionTable.PSVersion.Major -ge 6 -and $IsLinux -and "$(& uname -m)" -eq 'x86_64') {
        $upstreams += @{ Key = 'eza'; Variable = 'SNIP_UPSTREAM_EZA_GNU'; Names = @('eza-gnu'); VersionOption = '--version'; Folder = $false }
    }

    $pinsPath = Join-Path $Root 'UpstreamVersions.json'
    if (-not (Test-Path -LiteralPath $pinsPath -PathType Leaf)) { throw "Set-DifferentialEnvironment.ps1: '$pinsPath' does not exist." }
    $versions = Get-Content -LiteralPath $pinsPath -Raw | ConvertFrom-Json
    $pins = $versions.upstreams

    if ($UpstreamDirectory -and -not (Test-Path -LiteralPath $UpstreamDirectory -PathType Container)) {
        throw "Set-DifferentialEnvironment.ps1: the -UpstreamDirectory '$UpstreamDirectory' does not exist."
    }

    $folders = New-Object Collections.Generic.List[string]
    if ($UpstreamDirectory) {
        $folders.Add((Resolve-Path -LiteralPath $UpstreamDirectory).Path)
        $folders.Add((Join-Path $folders[0] 'csvkit'))
        $folders.Add((Join-Path $folders[0] 'diffutils'))
    }
    foreach ($entry in ($env:PATH -split [IO.Path]::PathSeparator)) { if ($entry -and -not $folders.Contains($entry)) { $folders.Add($entry) } }

    $isWindowsHost = [IO.Path]::DirectorySeparatorChar -eq '\'
    $suffixes = if ($isWindowsHost) { @('.exe', '.cmd', '.bat') } else { @('') }

    # The release tag's version number: v10.5.2 -> 10.5.2, jq-1.8.2 -> 1.8.2.
    function Get-VersionNumber([string]$Tag) { return ($Tag -replace '^(v|jq-)', '') }

    # Every candidate path for the given names, in search order.
    function Get-Candidates([string[]]$Names) {
        foreach ($folder in $folders) {
            foreach ($name in $Names) {
                foreach ($suffix in $suffixes) {
                    $candidate = Join-Path $folder "$name$suffix"
                    if (Test-Path -LiteralPath $candidate -PathType Leaf) { $candidate }
                }
            }
        }
    }

    # The text the executable prints for its version option, or $null when it would not run.
    function Get-VersionReport([string]$Path, [string]$Option) {
        $ErrorActionPreference = 'Continue'
        try { return ((& $Path $Option 2>&1) | ForEach-Object { "$_" }) -join "`n" } catch { return $null }
    }

    $failures = New-Object Collections.Generic.List[string]
    foreach ($upstream in $upstreams) {
        $pin = $pins.($upstream.Key)
        if ($null -eq $pin) { $pin = $versions.oracles.($upstream.Key) }
        if ($null -eq $pin) { throw "Set-DifferentialEnvironment.ps1: UpstreamVersions.json pins no '$($upstream.Key)'." }
        $wanted = Get-VersionNumber $pin.version
        $pattern = '(?<![\d.])' + [regex]::Escape($wanted) + '(?![\d.])'
        $found = $null
        $wrong = New-Object Collections.Generic.List[string]
        foreach ($candidate in @(Get-Candidates $upstream.Names)) {
            $report = Get-VersionReport $candidate $upstream.VersionOption
            if ($null -ne $report -and $report -match $pattern) { $found = $candidate; break }
            $firstLine = if ($report) { ($report -split "`n")[0].Trim() } else { 'no version report' }
            $wrong.Add("$candidate ($firstLine)")
        }

        $label = '{0,-8} {1,-9}' -f $upstream.Key, $pin.version
        if ($found) {
            $value = (Resolve-Path -LiteralPath $found).Path
            if ($upstream.Folder) { $value = Split-Path -Parent $value }
            Set-Item -Path "env:$($upstream.Variable)" -Value $value
            Write-Host "found    $label $($upstream.Variable)=$value"
            continue
        }

        Remove-Item -Path "env:$($upstream.Variable)" -ErrorAction SilentlyContinue
        $release = "$($pin.repository)/releases/tag/$($pin.version)"
        if ($wrong.Count) {
            Write-Host "wrong    $label $($upstream.Variable) unset: found only $($wrong -join '; ')" -ForegroundColor Yellow
        }
        else {
            Write-Host "missing  $label $($upstream.Variable) unset: no $($upstream.Names -join ' or ') on PATH$(if ($UpstreamDirectory) { ' or in -UpstreamDirectory' })" -ForegroundColor Yellow
        }
        if ($pin.PSObject.Properties['binaries']) { $release = 'its pinned address with Get-UpstreamBinaries.ps1' }
        Write-Host "         install the pinned release from $release and put it on PATH or in -UpstreamDirectory"
        $failures.Add($upstream.Key)
    }

    if ($RequireAll -and $failures.Count) {
        throw "Set-DifferentialEnvironment.ps1: not at the pinned version: $($failures -join ', ')."
    }
} -UpstreamDirectory $UpstreamDirectory -RequireAll $RequireAll.IsPresent -Root $PSScriptRoot
