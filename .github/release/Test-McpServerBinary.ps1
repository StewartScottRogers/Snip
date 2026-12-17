<#
.SYNOPSIS
  Fails unless a packed snip-mcp binary starts and either answers MCP or says plainly that it
  is not implemented yet.

.DESCRIPTION
  Starts -Path with standard input, output and error redirected and sends an MCP initialize
  request. Two outcomes pass:
    * it answers initialize with serverInfo, then answers tools/list (with -ListTools, it must
      list at least one tool);
    * it exits 2 and its standard error says "not yet implemented": Snip.Mcp's server is not
      written yet, and saying so is its contract until it is. A ::notice:: says so in the run.
  Anything else (a crash, a hang, a silent exit, an answer without serverInfo) fails.
  Used by ci.yml's mcp-pack job and release.yml's pack-mcp job.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Path,
    [switch]$ListTools
)
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { chmod +x $Path }
$name = Split-Path -Leaf $Path

$start = [Diagnostics.ProcessStartInfo]::new($Path)
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$server = [Diagnostics.Process]::Start($start)
$errorText = $server.StandardError.ReadToEndAsync()
try {
    $server.StandardInput.WriteLine('{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"snip-ci","version":"1"}}}')
    $server.StandardInput.Flush()
} catch [System.IO.IOException] {
    # The process may already have exited (the not-implemented stub does); judged below.
}
$read = $server.StandardOutput.ReadLineAsync()
$answer = if ($read.Wait(60000)) { $read.Result } else { '' }

$tools = @()
if ("$answer" -like '*"serverInfo"*') {
    $server.StandardInput.WriteLine('{"jsonrpc":"2.0","method":"notifications/initialized"}')
    $server.StandardInput.WriteLine('{"jsonrpc":"2.0","id":2,"method":"tools/list"}')
    $server.StandardInput.Flush()
    $deadline = [DateTime]::UtcNow.AddSeconds(60)
    while ([DateTime]::UtcNow -lt $deadline) {
        $read = $server.StandardOutput.ReadLineAsync()
        if (-not $read.Wait(60000) -or $null -eq $read.Result) { break }
        $message = $read.Result | ConvertFrom-Json
        if ($message.id -eq 2) { $tools = @($message.result.tools | ForEach-Object { $_.name } | Sort-Object); break }
    }
}
try { $server.StandardInput.Close() } catch [System.IO.IOException] { }
if (-not $server.WaitForExit(10000)) { $server.Kill($true); $server.WaitForExit() }
$stderr = if ($errorText.Wait(10000)) { $errorText.Result } else { '' }

Write-Host "exit code: $($server.ExitCode)"
Write-Host "stdout: $answer"
Write-Host "stderr: $stderr"

if ("$answer" -like '*"serverInfo"*') {
    Write-Host "tools: $($tools -join ', ')"
    if ($ListTools -and $tools.Count -eq 0) { throw "$name answered initialize but listed no tools" }
    Write-Host "$name answers MCP initialize"
    return
}
if ($server.ExitCode -eq 2 -and $stderr -match 'not yet implemented') {
    Write-Host "::notice::$name starts and reports that the MCP server is not yet implemented (exit 2)."
    return
}
throw "$name neither answered initialize nor reported that it is not yet implemented"
