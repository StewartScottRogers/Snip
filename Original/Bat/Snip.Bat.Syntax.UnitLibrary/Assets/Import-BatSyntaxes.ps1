<#
.SYNOPSIS
Fetches the .sublime-syntax files of one of bat's syntax submodules at its pinned commit,
applies bat's own patches to them, and copies the submodule's licence files.

.DESCRIPTION
bat 0.27.0 builds its syntax set from every .sublime-syntax file under assets/syntaxes,
after its assets/create.sh applies each assets/patches/*.patch with `patch --strip=0`
from the assets folder. This script does the same for one submodule:

1. Reads the submodule's tree at the pinned commit (gh api git/trees, recursive).
2. Downloads each .sublime-syntax blob under -SourcePath byte for byte (gh api git/blobs,
   base64) and checks its git blob SHA-1 against the tree's, so nothing is re-encoded.
3. Downloads bat's patches at -BatTag and applies, with `git apply -p0`, every patch whose
   target lies under syntaxes/<Submodule>/, in a staging folder laid out like bat's assets.
   --unidiff-zero accepts the hunks bat wrote with no context lines, which `patch` applies
   at an offset (Rust.sublime-syntax.patch's first hunk names line 139 for line 138).
4. Copies the patched files to -Destination, keeping their paths below -SourcePath, and
   every licence file of the submodule (a file named LICENSE with any extension, as bat's
   acknowledgements builder finds them, or a "-license" file, as sublimehq/Packages' LICENSE
   names its exceptions) to -AcknowledgementsDestination.

Files named by -Exclude (paths below -SourcePath) are left out: a file that carries its own
licence with no right to redistribute is excluded this way.

Needs gh (signed in) and git on the PATH. Never touches the repository's own git state.

.EXAMPLE
./Import-BatSyntaxes.ps1 -Submodule 01_Packages -Repository sublimehq/Packages -Commit 759d6eed9b4beed87e602a23303a121c3a6c2fb3 -Destination ./Packages -AcknowledgementsDestination ./Acknowledgements/01_Packages
#>
[CmdletBinding()]
param(
    # The submodule's path below bat's assets/syntaxes, as bat's patches name it (01_Packages).
    [Parameter(Mandatory)] [string] $Submodule,
    # The submodule's GitHub repository, owner/name.
    [Parameter(Mandatory)] [string] $Repository,
    # The commit bat's tree at -BatTag pins the submodule to.
    [Parameter(Mandatory)] [string] $Commit,
    # The folder the patched .sublime-syntax files are written to.
    [Parameter(Mandatory)] [string] $Destination,
    # The folder the submodule's licence files are written to.
    [Parameter(Mandatory)] [string] $AcknowledgementsDestination,
    # Only files below this folder of the repository are taken ('' for the whole repository).
    [string] $SourcePath = '',
    # Paths below -SourcePath of .sublime-syntax files to leave out.
    [string[]] $Exclude = @(),
    # The bat release whose assets/patches are applied.
    [string] $BatTag = 'v0.27.0'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-GhApi([string] $Endpoint, [string] $Jq) {
    $output = & gh api $Endpoint --jq $Jq
    if ($LASTEXITCODE -ne 0) { throw "gh api $Endpoint failed with exit code $LASTEXITCODE." }
    return $output
}

function Get-BlobBytes([string] $Repo, [string] $Sha) {
    $base64 = (Invoke-GhApi "repos/$Repo/git/blobs/$Sha" '.content') -join ''
    return [Convert]::FromBase64String($base64)
}

function Get-GitBlobSha([byte[]] $Bytes) {
    $header = [Text.Encoding]::ASCII.GetBytes("blob $($Bytes.Length)$([char]0)")
    $sha1 = [Security.Cryptography.SHA1]::Create()
    try {
        $hash = $sha1.ComputeHash([byte[]]($header + $Bytes))
    }
    finally {
        $sha1.Dispose()
    }
    return -join ($hash | ForEach-Object { $_.ToString('x2') })
}

function Save-Bytes([string] $Path, [byte[]] $Bytes) {
    $folder = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null }
    [IO.File]::WriteAllBytes($Path, $Bytes)
}

function Test-LicenceFile([string] $Name) {
    $stem = [IO.Path]::GetFileNameWithoutExtension($Name)
    return ($stem -ieq 'LICENSE') -or ($stem -imatch '-license$')
}

$prefix = if ($SourcePath) { $SourcePath.TrimEnd('/') + '/' } else { '' }
$tree = (& gh api "repos/$Repository/git/trees/$($Commit)?recursive=1") | Out-String | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw "gh api could not read the tree of $Repository at $Commit." }
if ($tree.truncated) { throw "The tree of $Repository at $Commit is truncated." }

$blobs = @($tree.tree | Where-Object { $_.type -eq 'blob' -and $_.path.StartsWith($prefix, [StringComparison]::Ordinal) })
$syntaxes = @($blobs | Where-Object { $_.path.EndsWith('.sublime-syntax', [StringComparison]::Ordinal) -and ($Exclude -notcontains $_.path.Substring($prefix.Length)) })
$licences = @($blobs | Where-Object { Test-LicenceFile (Split-Path -Leaf $_.path) })
$rootLicences = @($tree.tree | Where-Object { $_.type -eq 'blob' -and $_.path -notmatch '/' -and (Test-LicenceFile $_.path) -and -not $_.path.StartsWith($prefix, [StringComparison]::Ordinal) })

$stage = Join-Path ([IO.Path]::GetTempPath()) ("Import-BatSyntaxes-" + [Guid]::NewGuid().ToString('N'))
$stagedRoot = Join-Path $stage "syntaxes/$Submodule"
try {
    foreach ($entry in $syntaxes) {
        $bytes = Get-BlobBytes $Repository $entry.sha
        if ((Get-GitBlobSha $bytes) -ne $entry.sha) { throw "$($entry.path) does not match its blob $($entry.sha)." }
        Save-Bytes (Join-Path $stagedRoot $entry.path) $bytes
    }

    $patches = @((& gh api "repos/sharkdp/bat/git/trees/$($BatTag):assets/patches") | Out-String | ConvertFrom-Json).tree
    foreach ($patch in $patches) {
        $bytes = Get-BlobBytes 'sharkdp/bat' $patch.sha
        $text = [Text.Encoding]::UTF8.GetString($bytes)
        $target = [regex]::Match($text, '(?m)^--- (?<path>[^\t\r\n]+)').Groups['path'].Value
        if (-not $target.StartsWith("syntaxes/$Submodule/$prefix", [StringComparison]::Ordinal)) { continue }
        if (-not (Test-Path -LiteralPath (Join-Path $stage $target))) {
            Write-Verbose "Skipping $($patch.path): $target is not imported."
            continue
        }
        $patchFile = Join-Path $stage $patch.path
        Save-Bytes $patchFile $bytes
        Push-Location $stage
        try {
            & git -c core.autocrlf=false apply -p0 --unidiff-zero $patchFile
            if ($LASTEXITCODE -ne 0) { throw "git apply failed for $($patch.path)." }
        }
        finally {
            Pop-Location
        }
        Remove-Item -LiteralPath $patchFile
        Write-Verbose "Applied $($patch.path) to $target."
    }

    foreach ($entry in $syntaxes) {
        $relative = $entry.path.Substring($prefix.Length)
        $bytes = [IO.File]::ReadAllBytes((Join-Path $stagedRoot $entry.path))
        Save-Bytes (Join-Path $Destination $relative) $bytes
    }

    foreach ($entry in @($rootLicences) + @($licences)) {
        $relative = if ($entry.path.StartsWith($prefix, [StringComparison]::Ordinal)) { $entry.path.Substring($prefix.Length) } else { $entry.path }
        Save-Bytes (Join-Path $AcknowledgementsDestination $relative) (Get-BlobBytes $Repository $entry.sha)
    }
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}

Write-Output "Imported $($syntaxes.Count) syntaxes and $(@($rootLicences).Count + @($licences).Count) licence files from $Repository at $Commit."
