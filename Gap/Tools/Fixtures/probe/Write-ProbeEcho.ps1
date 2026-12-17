<#
.SYNOPSIS
    Stand-in for both an upstream binary and snip in the gap tools' self-tests: echoes its
    arguments and environment as JSON.

.DESCRIPTION
    --version prints "probe-echo 0.0.1", a version no upstream pins.
    --probe-sleep <seconds> sleeps that long first, so a timeout can be tested.
    Otherwise it prints one JSON object on standard output: Arguments (each argument as
    received), Environment (the variables the probe controls, $null when unset), HomeItems
    (the names of the items in the folder HOME names; the PowerShell host itself creates an
    AppData or Microsoft folder there as it starts) and WorkingDirectory (the folder it
    started in), and exits 7.
#>
if ($args.Count -eq 1 -and $args[0] -eq '--version') {
    [Console]::Out.Write("probe-echo 0.0.1`n")
    exit 0
}
if ($args.Count -ge 2 -and $args[-2] -eq '--probe-sleep') {
    Start-Sleep -Seconds ([int] $args[-1])
}
$names = 'HOME', 'USERPROFILE', 'APPDATA', 'LOCALAPPDATA', 'XDG_CONFIG_HOME', 'XDG_CACHE_HOME', 'GAP_PROBE_ADDED', 'GAP_PROBE_REMOVED'
$environment = [ordered] @{}
foreach ($name in $names) { $environment[$name] = [Environment]::GetEnvironmentVariable($name) }
$homeItems = @()
if ($env:HOME -and (Test-Path -LiteralPath $env:HOME)) { $homeItems = @(Get-ChildItem -LiteralPath $env:HOME -Force | ForEach-Object { $_.Name }) }
$report = [ordered] @{ Arguments = @($args); Environment = $environment; HomeItems = $homeItems; WorkingDirectory = [Environment]::CurrentDirectory }
[Console]::Out.Write((ConvertTo-Json -InputObject $report -Depth 4 -Compress))
exit 7
