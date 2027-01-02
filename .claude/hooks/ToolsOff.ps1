# The one file outside the host that turns all of Oh Really Media's tools off (Standards/Compatibility.md, point 3).
# Dot-source it. snip-mcp looks for the same file (ADR-0602).

function Get-ToolsOffPath {
    $data = if ($env:LOCALAPPDATA) { $env:LOCALAPPDATA } else { Join-Path (Join-Path $HOME '.local') 'share' }
    return Join-Path (Join-Path $data 'darkfactory') 'tools-off'
}

function Test-ToolsOff { return Test-Path -LiteralPath (Get-ToolsOffPath) }
