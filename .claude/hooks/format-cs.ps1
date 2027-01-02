# PostToolUse hook: format a C# file right after Claude edits or writes it.
# Claude Code passes a JavaScript Object Notation payload on standard input;
# tool_input.file_path is the file that was just touched.
# Always exits 0 so a formatting hiccup never blocks Claude: when it cannot format, it says so and gets out of the way.
# The file that turns all our tools off (Standards/Compatibility.md, point 3) turns it off too.

. "$PSScriptRoot/ToolsOff.ps1"
if ((Test-ToolsOff) -or (Test-HookOffLine $PSCommandPath)) { exit 0 }

try {
    $raw = [Console]::In.ReadToEnd() -replace '^[\uFEFF\u00EF\u00BB\u00BF\u2229\u2557\u2510]+', ''  # strip any byte-order mark
    $payload = $raw.Trim() | ConvertFrom-Json
    $file = $payload.tool_input.file_path
    if (-not $file -or $file -notmatch '\.cs$') { exit 0 }

    $root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Get-Location).Path }
    Set-Location $root

    $relative = (Resolve-Path -LiteralPath $file -Relative -ErrorAction Stop) -replace '^\.[\\/]', ''

    # Whitespace-only folder mode: fast, and works even before a solution file exists.
    # Its own time limit (point 3), in seconds; the variable is for Test-HookCompatibility.ps1.
    $seconds = if ($env:SNIP_FORMAT_HOOK_SECONDS) { [int]$env:SNIP_FORMAT_HOOK_SECONDS } else { 60 }
    $start = New-Object System.Diagnostics.ProcessStartInfo 'dotnet', "format whitespace --folder --include `"$relative`" --verbosity quiet"
    $start.UseShellExecute = $false
    $start.WorkingDirectory = (Get-Location).ProviderPath
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $format = [System.Diagnostics.Process]::Start($start)
    $null = $format.StandardOutput.ReadToEndAsync()
    $null = $format.StandardError.ReadToEndAsync()
    if (-not $format.WaitForExit($seconds * 1000)) { $format.Kill(); throw "dotnet format had not ended after $seconds seconds" }
    if ($format.ExitCode -ne 0) { throw "dotnet format ended with exit code $($format.ExitCode)" }
    Reset-HookFailure $PSCommandPath
}
catch {
    # Formatting is best-effort: say that it did not happen, and why, and carry on.
    $why = "Snip's format hook is off line: $($_.Exception.Message). Claude works as normal; run dotnet format yourself, or create $(Get-ToolsOffPath) to turn our tools off."
    Add-HookFailure $PSCommandPath
    if (Test-HookOffLine $PSCommandPath) {
        $why += " That is three times in a row: it stays off until it changes or you delete $(Get-HookFailurePath $PSCommandPath)."
    }
    @{ systemMessage = $why } | ConvertTo-Json -Compress
}
exit 0


