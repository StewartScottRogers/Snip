<#
.SYNOPSIS
  Fails when the Windows install of the Snippy.Snip tool changes or runs any of its arguments.

.DESCRIPTION
  Installs Snippy.Snip from -PackageDirectory into a temporary folder, as `dotnet tool install`
  does for a user, and checks that the install is snip.exe and not the batch file snip.cmd,
  whose arguments cmd.exe would parse again (what follows an & would run as a command). Then it
  passes arguments that cmd.exe would change or run as snip's command name and checks that
  snip's "unknown command" message names each one byte for byte. Snip never touches the
  network, so nothing here does either.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$PackageDirectory,
    [Parameter(Mandatory)][string]$Version
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$work = Join-Path ([IO.Path]::GetTempPath()) ("snip-tool-" + [guid]::NewGuid().ToString('N'))
$tools = Join-Path $work 'tools'
New-Item -ItemType Directory -Path $work | Out-Null
$previousPackages = $env:NUGET_PACKAGES
try {
    # A configuration of its own, so the install can only come from -PackageDirectory.
    $source = (Resolve-Path -LiteralPath $PackageDirectory).Path
    $config = Join-Path $work 'nuget.config'
    Set-Content -LiteralPath $config -Value "<configuration><packageSources><clear /><add key=`"packed`" value=`"$source`" /></packageSources></configuration>"
    $env:NUGET_PACKAGES = Join-Path $work 'packages'
    dotnet tool install Snippy.Snip --version $Version --tool-path $tools --configfile $config
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool install failed' }
    if (Test-Path (Join-Path $tools 'snip.cmd')) { throw 'the install is the batch file snip.cmd' }
    $snip = Join-Path $tools 'snip.exe'
    if (-not (Test-Path $snip)) { throw 'the install has no snip.exe' }

    $version = (& $snip --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $version -notlike 'snip *') { throw "snip --version gave exit $LASTEXITCODE and '$version'" }

    # Each argument is one that cmd.exe would split, expand or run if it parsed it again.
    $cases = @('a&ver', 'a&b=2', 'a%OS%b', 'a^b', 'a|more')
    $problems = @(foreach ($argument in $cases) {
        $expected = "snip: unknown command '$argument'."
        $answer = (& $snip $argument 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 2 -or -not $answer.StartsWith($expected, [StringComparison]::Ordinal)) {
            "snip $argument gave exit $LASTEXITCODE and '$answer', not exit 2 and '$expected ...'"
        }
    })
    if ($problems.Count -gt 0) { throw ($problems -join "`n") }
    Write-Host "The installed snip.exe passes all $($cases.Count) arguments on unchanged"
    # The last case leaves $LASTEXITCODE at snip's expected 2; clear it so the step reports success.
    $global:LASTEXITCODE = 0
}
finally {
    $env:NUGET_PACKAGES = $previousPackages
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
