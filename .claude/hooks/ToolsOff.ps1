# The one file outside the host that turns all of Oh Really Media's tools off (Standards/Compatibility.md, point 3).
# Dot-source it. snip-mcp looks for the same file (ADR-0602).

function Get-ToolsOffPath {
    $data = if ($env:LOCALAPPDATA) { $env:LOCALAPPDATA } else { Join-Path (Join-Path $HOME '.local') 'share' }
    return Join-Path (Join-Path $data 'darkfactory') 'tools-off'
}

function Test-ToolsOff { return Test-Path -LiteralPath (Get-ToolsOffPath) }

# A helper that failed three times in a row stays off until it changes or its count is deleted (point 3).
function Get-HookFailurePath([string]$Script) {
    return Join-Path (Join-Path (Split-Path (Get-ToolsOffPath) -Parent) 'failures') "snip-$(Split-Path $Script -Leaf)"
}

# The count for the script as it is now: one written for other content does not count.
function Get-HookFailures([string]$Script) {
    try {
        $hash, $count = (Get-Content -LiteralPath (Get-HookFailurePath $Script) -ErrorAction Stop | Select-Object -First 1) -split ' '
        if ($hash -eq (Get-FileHash -LiteralPath $Script).Hash) { return [int]$count }
    }
    catch { }
    return 0
}

function Test-HookOffLine([string]$Script) { return (Get-HookFailures $Script) -ge 3 }

function Add-HookFailure([string]$Script) {
    try {
        $path = Get-HookFailurePath $Script
        $count = (Get-HookFailures $Script) + 1
        New-Item -ItemType Directory -Path (Split-Path $path -Parent) -Force | Out-Null
        Set-Content -LiteralPath $path -Value "$((Get-FileHash -LiteralPath $Script).Hash) $count"
    }
    catch { }
}

function Reset-HookFailure([string]$Script) {
    $path = Get-HookFailurePath $Script
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -ErrorAction SilentlyContinue }
}
