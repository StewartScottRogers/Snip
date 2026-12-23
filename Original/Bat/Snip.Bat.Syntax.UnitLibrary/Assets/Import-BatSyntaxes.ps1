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
   every licence file of the submodule (a file named LICENSE or NOTICE with any extension, as bat's
   acknowledgements builder finds them, or a "-license" file, as sublimehq/Packages' LICENSE
   names its exceptions) to -AcknowledgementsDestination.

Files named by -Exclude (paths below -SourcePath) are left out: a file that carries its own
licence with no right to redistribute is excluded this way. Files named by -LicenceFiles
(paths in the repository) are copied to -AcknowledgementsDestination as well: a repository
that states its licence only in a README is acknowledged this way.

-PatchRoot is where bat's patches find the imported files, below bat's assets folder. It is
syntaxes/<Submodule>/<SourcePath> for a submodule; for the files in bat's own tree
(-Repository sharkdp/bat -SourcePath assets/syntaxes/02_Extra) it is syntaxes/02_Extra/.

-GitHost codeberg.org reads the repository through Codeberg's Gitea API (Invoke-RestMethod)
instead of gh, for the one submodule bat pins there (02_Extra/Zig).

Needs gh (signed in) and git on the PATH. Never touches the repository's own git state.

.EXAMPLE
./Import-BatSyntaxes.ps1 -Submodule 01_Packages -Repository sublimehq/Packages -Commit 759d6eed9b4beed87e602a23303a121c3a6c2fb3 -Destination ./Packages -AcknowledgementsDestination ./Acknowledgements/01_Packages

.EXAMPLE
./Import-BatSyntaxes.ps1 -Submodule 02_Extra -Repository sharkdp/bat -Commit a1a7917e6bdceb8ba0563254b339935df914c9db -SourcePath assets/syntaxes/02_Extra -PatchRoot syntaxes/02_Extra/ -Exclude 'INI.sublime-syntax' -Destination ./Extra -AcknowledgementsDestination ./Acknowledgements/02_Extra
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
    # Paths in the repository of further files to copy as licences (a README stating the licence).
    [string[]] $LicenceFiles = @(),
    # Where bat's patches find the imported files, below bat's assets folder ('' for syntaxes/<Submodule>/<SourcePath>).
    [string] $PatchRoot = '',
    # The host of -Repository: github.com (read with gh) or codeberg.org (read with its Gitea API).
    [ValidateSet('github.com', 'codeberg.org')] [string] $GitHost = 'github.com',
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
    if ($Repo -ne 'sharkdp/bat' -and $GitHost -eq 'codeberg.org') {
        $base64 = (Invoke-RestMethod "https://codeberg.org/api/v1/repos/$Repo/git/blobs/$Sha").content
    }
    else {
        $base64 = (Invoke-GhApi "repos/$Repo/git/blobs/$Sha" '.content') -join ''
    }
    return [Convert]::FromBase64String($base64)
}

function Get-RecursiveTree([string] $Repo, [string] $Sha) {
    if ($GitHost -eq 'codeberg.org') {
        return Invoke-RestMethod "https://codeberg.org/api/v1/repos/$Repo/git/trees/$($Sha)?recursive=true&per_page=10000"
    }
    $tree = (& gh api "repos/$Repo/git/trees/$($Sha)?recursive=1") | Out-String | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) { throw "gh api could not read the tree of $Repo at $Sha." }
    return $tree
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
    return ($stem -imatch '^licen[cs]e(-[a-z0-9]+)?$') -or ($stem -ceq 'NOTICE') -or ($stem -imatch '-license$')
}

$prefix = if ($SourcePath) { $SourcePath.TrimEnd('/') + '/' } else { '' }
if (-not $PatchRoot) { $PatchRoot = "syntaxes/$Submodule/$prefix" }
$tree = Get-RecursiveTree $Repository $Commit
if ($tree.truncated) { throw "The tree of $Repository at $Commit is truncated." }

$blobs = @($tree.tree | Where-Object { $_.type -eq 'blob' -and $_.path.StartsWith($prefix, [StringComparison]::Ordinal) })
$syntaxes = @($blobs | Where-Object { $_.path.EndsWith('.sublime-syntax', [StringComparison]::Ordinal) -and ($Exclude -notcontains $_.path.Substring($prefix.Length)) })
$licences = @($blobs | Where-Object { Test-LicenceFile (Split-Path -Leaf $_.path) })
$rootLicences = @($tree.tree | Where-Object { $_.type -eq 'blob' -and $_.path -notmatch '/' -and (Test-LicenceFile $_.path) -and -not $_.path.StartsWith($prefix, [StringComparison]::Ordinal) })
$namedLicences = @($tree.tree | Where-Object { $_.type -eq 'blob' -and $LicenceFiles -contains $_.path })
if ($namedLicences.Count -ne @($LicenceFiles).Count) { throw "Not every -LicenceFiles path is in $Repository at $Commit." }

$stage = Join-Path ([IO.Path]::GetTempPath()) ("Import-BatSyntaxes-" + [Guid]::NewGuid().ToString('N'))
$stagedRoot = Join-Path $stage $PatchRoot
try {
    foreach ($entry in $syntaxes) {
        $bytes = Get-BlobBytes $Repository $entry.sha
        if ((Get-GitBlobSha $bytes) -ne $entry.sha) { throw "$($entry.path) does not match its blob $($entry.sha)." }
        Save-Bytes (Join-Path $stagedRoot $entry.path.Substring($prefix.Length)) $bytes
    }

    $patches = @((& gh api "repos/sharkdp/bat/git/trees/$($BatTag):assets/patches") | Out-String | ConvertFrom-Json).tree
    foreach ($patch in $patches) {
        $bytes = Get-BlobBytes 'sharkdp/bat' $patch.sha
        $text = [Text.Encoding]::UTF8.GetString($bytes)
        $target = [regex]::Match($text, '(?m)^--- (?<path>[^\t\r\n]+)').Groups['path'].Value
        if (-not $target.StartsWith($PatchRoot, [StringComparison]::Ordinal)) { continue }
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
        $bytes = [IO.File]::ReadAllBytes((Join-Path $stagedRoot $relative))
        Save-Bytes (Join-Path $Destination $relative) $bytes
    }

    foreach ($entry in @($rootLicences) + @($licences) + @($namedLicences)) {
        $relative = if ($entry.path.StartsWith($prefix, [StringComparison]::Ordinal)) { $entry.path.Substring($prefix.Length) } else { $entry.path }
        Save-Bytes (Join-Path $AcknowledgementsDestination $relative) (Get-BlobBytes $Repository $entry.sha)
    }
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}

Write-Output "Imported $($syntaxes.Count) syntaxes and $(@($rootLicences).Count + @($licences).Count + @($namedLicences).Count) licence files from $Repository at $Commit."
