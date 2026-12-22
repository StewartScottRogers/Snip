<#
.SYNOPSIS
    Checks that a published release's native snip.exe can be debugged on Windows x64 (BL-271, Test B).

.DESCRIPTION
    Downloads the release's snip.exe and snip.pdb, verifies them against SHA256SUMS, and runs cdb (from
    WinDbg: winget install Microsoft.WinDbg) on them. cdb must stop in SnipCli.Run, show its source line,
    disassemble it, step, and fetch SnipCli.cs through Source Link. Prints one line per check and exits 1
    if any failed, after printing the transcript. Its files go in a temporary folder it deletes.

.PARAMETER Tag
    The release tag, e.g. v0.1.0-preview.2.
#>
param([Parameter(Mandatory)][string]$Tag)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$cdb = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\cdbX64.exe'
if (-not (Test-Path $cdb)) { throw 'cdb is missing: run "winget install Microsoft.WinDbg".' }

$work = Join-Path ([IO.Path]::GetTempPath()) "snip-cdb-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory "$work\bin", "$work\tree" | Out-Null
try {
    Set-Content "$work\tree\a.txt" 'x'
    $base = "https://github.com/StewartScottRogers/Snip/releases/download/$Tag"
    foreach ($file in 'SHA256SUMS', 'snip-win-x64.zip', 'snip-win-x64-symbols.zip') {
        Invoke-WebRequest "$base/$file" -OutFile "$work\$file" -UseBasicParsing
    }

    $sums = Get-Content "$work\SHA256SUMS"
    foreach ($file in 'snip-win-x64.zip', 'snip-win-x64-symbols.zip') {
        $hash = (Get-FileHash "$work\$file" -Algorithm SHA256).Hash
        if (-not ($sums -match "^$hash\s+\*?$([regex]::Escape($file))$")) { throw "$file does not match SHA256SUMS." }
        Expand-Archive "$work\$file" "$work\bin" -Force
    }

    # The source path is set inside cdb: "srv*" there turns Source Link on.
    @(
        '.srcpath srv*', '.srcnoisy 3', '.lines -e', 'l+t', 'bm snip!*SnipCli__Run', 'g', 'kn 3', 'u @rip L8', 'lsa .',
        'p', '.echo AFTER-STEP', 'kn 1', 'bc *', 'g', 'q'
    ) | Set-Content "$work\cdb.cmds" -Encoding ascii
    $arguments = "-y `"$work\bin`" -logo `"$work\cdb.txt`" -cf `"$work\cdb.cmds`" `"$work\bin\snip.exe`" find -e txt . `"$work\tree`""
    $process = Start-Process $cdb -ArgumentList $arguments -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit(90000)) { $process.Kill(); Write-Output 'cdb timed out after 90 s.' }
    $transcript = (Get-Content "$work\cdb.txt" -Raw) -replace "`r`n", "`n"

    $function = 'snip!Snip_Cli_UnitLibrary_Snip_Cli_SnipCli__Run'
    $checks = [ordered]@{
        'breakpoint hits in SnipCli.Run'             = "Breakpoint 0 hit\n$function"
        'the stack names the source line'            = "00 .*$function \[.*SnipCli\.cs @ \d+\]"
        'disassembles the function'                  = "$function \[.*\]:\n[0-9a-f``]+ [0-9a-f]+ +push"
        'Source Link fetches SnipCli.cs from GitHub' = 'Found source file using srcsrv\.\n(.*\n)*?> +\d+: '
        'steps to another source line'               = "AFTER-STEP\n(.*\n)*?00 .*$function\+0x[0-9a-f]+ \[.*SnipCli\.cs @ \d+\]"
        'runs on to the end'                         = 'ZwTerminateProcess'
    }
    $failures = 0
    foreach ($name in $checks.Keys) {
        if ($transcript -match $checks[$name]) { Write-Output "PASS  native cdb: $name" }
        else { Write-Output "FAIL  native cdb: $name"; $failures++ }
    }

    if ($failures -gt 0) { Write-Output $transcript; exit 1 }
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
