<#
.SYNOPSIS
    Injects faults into this repository's helper hooks and checks that Claude Code would start and carry on
    (Standards/Compatibility.md, points 3, 5 and 6). It changes nothing outside a temporary folder it makes.
    Exit codes: 0 all passed, 1 something failed.
#>
$ErrorActionPreference = 'Stop'
$hooks = $PSScriptRoot
$claude = Split-Path $hooks -Parent
$shell = (Get-Process -Id $PID).Path
$script:failed = 0

function Assert-That([bool]$Condition, [string]$What) {
    if ($Condition) { "pass  $What" } else { $script:failed++; "FAIL  $What" }
}

# Runs a hook script as Claude Code does: its input on standard input, its answer on standard output.
function Invoke-Hook([string]$Script, [string]$In, [hashtable]$Environment = @{}) {
    $start = [Diagnostics.ProcessStartInfo]::new($shell)
    foreach ($argument in '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $Script) { $start.ArgumentList.Add($argument) }
    $start.RedirectStandardInput = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($name in $Environment.Keys) { $start.Environment[$name] = $Environment[$name] }
    $process = [Diagnostics.Process]::Start($start)
    $process.StandardInput.Write($In)
    $process.StandardInput.Close()
    $out = $process.StandardOutput.ReadToEndAsync()
    if (-not $process.WaitForExit(60000)) { $process.Kill(); return @{ Code = -1; Out = 'hung' } }
    return @{ Code = $process.ExitCode; Out = $out.Result }
}

$temp = Join-Path ([IO.Path]::GetTempPath()) "snip-hook-test-$PID"
New-Item -ItemType Directory -Path (Join-Path $temp 'darkfactory') -Force | Out-Null
$source = Join-Path $temp 'a.cs'
Set-Content -LiteralPath $source -Value 'class A { }'
$edit = @{ tool_input = @{ file_path = $source } } | ConvertTo-Json -Compress
$format = Join-Path $hooks 'format-cs.ps1'

foreach ($name in 'format-cs.ps1', 'whisper-milestone.ps1', 'guard-audit-paths.ps1') {
    $answer = Invoke-Hook (Join-Path $hooks $name) 'this is not JSON' @{ LOCALAPPDATA = $temp }
    Assert-That ($answer.Code -eq 0) "$name, garbage input: exit 0"
}

$answer = Invoke-Hook $format $edit @{ LOCALAPPDATA = $temp; PATH = $temp; CLAUDE_PROJECT_DIR = $temp }
Assert-That ($answer.Code -eq 0 -and $answer.Out -match 'format hook is off line') 'format-cs.ps1, no dotnet: exit 0 and says so'

$answer = Invoke-Hook $format $edit @{ LOCALAPPDATA = $temp; CLAUDE_PROJECT_DIR = $temp; SNIP_FORMAT_HOOK_SECONDS = '-0' }
Assert-That ($answer.Code -eq 0 -and $answer.Out -match 'had not ended') 'format-cs.ps1, a format that hangs: stopped at its limit, exit 0 and says so'

# Three failures in a row (the two above and one more) turn a helper off until it changes.
$faulty = @{ LOCALAPPDATA = $temp; PATH = $temp; CLAUDE_PROJECT_DIR = $temp }
$failures = Join-Path $temp 'darkfactory/failures'
$count = Join-Path $failures 'snip-format-cs.ps1'
$whisperCount = Join-Path $failures 'snip-whisper-milestone.ps1'
# The faults above counted; start again from none.
Remove-Item -LiteralPath $count
$answer = Invoke-Hook $format $edit $faulty
Assert-That ($answer.Out -notmatch 'three times') 'format-cs.ps1, first failure: still on'
$answer = Invoke-Hook $format $edit $faulty
$answer = Invoke-Hook $format $edit $faulty
Assert-That ($answer.Out -match 'three times in a row') 'format-cs.ps1, third failure: says it is now off'
$answer = Invoke-Hook $format $edit $faulty
Assert-That ($answer.Code -eq 0 -and -not $answer.Out.Trim()) 'format-cs.ps1, after three failures: does nothing'
Set-Content -LiteralPath $count -Value 'another-version 3'
$answer = Invoke-Hook $format $edit $faulty
Assert-That ($answer.Out -match 'off line') 'format-cs.ps1, changed since it failed: runs again'
# Each file by name: removing a folder that holds one would wait for a confirmation nobody gives.
foreach ($file in $count, $whisperCount) { if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file } }
Remove-Item -LiteralPath $failures

New-Item -ItemType File -Path (Join-Path $temp 'darkfactory/tools-off') | Out-Null
foreach ($script in $format, (Join-Path $hooks 'whisper-milestone.ps1'), (Join-Path $claude 'skills/parallel-lanes/Update-Checkout.ps1')) {
    $answer = Invoke-Hook $script $edit @{ LOCALAPPDATA = $temp; PATH = $temp }
    Assert-That ($answer.Code -eq 0 -and $answer.Out -notmatch 'off line') "$(Split-Path $script -Leaf), switched off: exit 0 and does nothing"
}

$settings = Get-Content -LiteralPath (Join-Path $claude 'settings.json') -Raw | ConvertFrom-Json
foreach ($event in $settings.hooks.PSObject.Properties) {
    foreach ($hook in $event.Value.hooks) {
        # The format hook keeps its limit itself: settings.json changes only through the audit branch.
        Assert-That ($hook.timeout -gt 0 -or $hook.command -match 'format-cs') "$($event.Name) hook has a time limit"
    }
}

# Missing program: the command line Claude Code runs, with neither PowerShell to be found.
$sh = (Get-Command sh -ErrorAction SilentlyContinue).Source
if ($sh) {
    foreach ($event in $settings.hooks.PSObject.Properties) {
        foreach ($hook in $event.Value.hooks) {
            $start = [Diagnostics.ProcessStartInfo]::new($sh)
            $start.ArgumentList.Add('-c')
            $start.ArgumentList.Add("PATH=/nowhere; $($hook.command)")
            $start.WorkingDirectory = Split-Path $claude -Parent
            $start.Environment.Remove('SNIP_DARK_FACTORY_LANE') | Out-Null
            $start.RedirectStandardInput = $true
            $start.RedirectStandardOutput = $true
            $process = [Diagnostics.Process]::Start($start)
            $process.StandardInput.Close()
            Assert-That ($process.WaitForExit(60000) -and $process.ExitCode -eq 0) "$($event.Name) hook, no PowerShell: exit 0"
        }
    }
}
else { 'skip  no sh, so the command lines were not run' }

Remove-Item -LiteralPath (Join-Path $temp 'darkfactory/tools-off'), $source
Remove-Item -LiteralPath (Join-Path $temp 'darkfactory')
Remove-Item -LiteralPath $temp
if ($script:failed) { "$($script:failed) failed"; exit 1 }
'all passed'
exit 0
