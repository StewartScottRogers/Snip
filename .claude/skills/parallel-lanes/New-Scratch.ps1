# Makes a test folder inside <checkout>.scratch, with the marker file that lets Clear-Scratch.ps1 delete it later, and prints its path.
# A folder that already exists with its marker is reused. Name it after its task (BL-698), or anything else for work without one.
# Exit codes: 0 ready, 1 refused (the message says why).
param([Parameter(Mandatory = $true)][string]$Name, [string]$Root)
. "$PSScriptRoot/LanePaths.ps1"
if (-not $Root) { $Root = $ScratchRoot }
$ErrorActionPreference = 'Stop'
if ($Name -notmatch '\A[A-Za-z0-9]([A-Za-z0-9._-]{0,60}[A-Za-z0-9])?\z') { "Refused: '$Name' is not a plain folder name."; exit 1 }
if (-not (Test-Path -LiteralPath $Root)) { New-Item -ItemType Directory $Root | Out-Null }
if ((Get-Item -LiteralPath $Root -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { "Refused: $Root is a link."; exit 1 }
$folder = Join-Path $Root $Name
$marker = Join-Path $folder '.snip-scratch.json'
if (Test-Path -LiteralPath $folder) {
    if (Test-Path -LiteralPath $marker -PathType Leaf) { $folder; exit 0 }
    "Refused: $folder exists without a marker file, so something else made it."; exit 1
}
New-Item -ItemType Directory $folder | Out-Null
$text = [ordered]@{ name = $Name; madeBy = 'Claude Code'; created = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ') } | ConvertTo-Json
[IO.File]::WriteAllText($marker, $text, (New-Object Text.UTF8Encoding($false)))
$folder
exit 0
