<#
.SYNOPSIS
  Fails when a release's folder is missing a package, a symbol package or a native symbol asset,
  holds one it should not, or SHA256SUMS does not cover them (ADR-0122, BL-266).

.DESCRIPTION
  Run by release.yml's describe job on the merged artifacts (dist/) after SHA256SUMS is written.
  For -Version it requires, and allows nothing else matching the same patterns:

    snip archives           snip-<rid>.zip (Windows) or .tar.gz, one per RID                     6
    archive symbols         snip-<rid>-symbols.zip (Windows) or .tar.gz                           6
    packages (.nupkg)       Snippy.Snip, Snippy.Snip.<rid> x6, Snippy.Snip.Mcp,
                            Snippy.Snip.Mcp.<rid> x6, Snippy.Snip.Api, all at -Version          15
    symbol packages         Snippy.Snip.Api, Snippy.Snip.win-x64, Snippy.Snip.win-arm64           3
      (.snupkg)             (the managed packages; BL-265 measured that the two tool pointer
                            packages and the native AOT runtime packages make none)
    package native symbols  Snippy.Snip.<rid>-symbols.tar.gz for linux-x64, linux-arm64,
                            osx-x64, osx-arm64                                                     4
                            Snippy.Snip.Mcp.<rid>-symbols.zip (Windows) or .tar.gz, one per RID  6

  A .snupkg is never counted as a .nupkg. Every file above must be non-empty and listed in
  SHA256SUMS with its real SHA-256. Every failure is a line starting FAIL; the exit code is then 1.

  With -AllowMissingMac, for the rolling preview only (ADR-0273), a macOS build job that delivered
  nothing is a line starting NOTE instead. Each such job uploads its files together, so files of one
  job that arrive without the others still fail, and so does any missing Windows, Linux or
  platform-neutral file.

.PARAMETER DistDirectory
  The folder holding every release file.

.PARAMETER Version
  The version stamped into the packages.

.PARAMETER AllowMissingMac
  Accept a release without the files of one or more macOS build jobs.

.PARAMETER SelfTest
  Builds sample release folders in a temporary folder and checks the verdicts: a complete one, and
  one each of a missing, an extra and a wrong-version .nupkg, a missing and an unexpected .snupkg,
  a missing and an empty symbol asset, an unexpected symbol asset, a file missing from SHA256SUMS
  and a wrong checksum; and, with and without -AllowMissingMac, missing macOS and Linux builds.

.EXAMPLE
  ./.github/release/Test-ReleaseFiles.ps1 -DistDirectory dist -Version 0.1.0
#>
[CmdletBinding()]
param(
    [string]$DistDirectory,
    [string]$Version,
    [switch]$AllowMissingMac,
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'

$Rids = @('win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'osx-x64', 'osx-arm64')

function Get-ArchiveExtension([string]$Rid) { if ($Rid -like 'win-*') { return '.zip' } return '.tar.gz' }

function Get-ExpectedFiles([string]$Version) {
    # The release files by group: Nupkg, Snupkg, Symbols, Archives.
    $nupkg = @("Snippy.Snip.$Version.nupkg", "Snippy.Snip.Mcp.$Version.nupkg", "Snippy.Snip.Api.$Version.nupkg")
    $symbols = @()
    $archives = @()
    foreach ($rid in $Rids) {
        $ext = Get-ArchiveExtension $rid
        $nupkg += "Snippy.Snip.$rid.$Version.nupkg"
        $nupkg += "Snippy.Snip.Mcp.$rid.$Version.nupkg"
        $archives += "snip-$rid$ext"
        $symbols += "snip-$rid-symbols$ext"
        $symbols += "Snippy.Snip.Mcp.$rid-symbols$ext"
        if ($rid -notlike 'win-*') { $symbols += "Snippy.Snip.$rid-symbols$ext" }
    }
    $snupkg = @("Snippy.Snip.Api.$Version.snupkg", "Snippy.Snip.win-x64.$Version.snupkg", "Snippy.Snip.win-arm64.$Version.snupkg")
    return @{ Nupkg = $nupkg; Snupkg = $snupkg; Symbols = $symbols; Archives = $archives }
}

function Get-MacBuilds([string]$Version) {
    # The files each macOS build job uploads together: publish, pack-tool and pack-mcp, per RID.
    foreach ($rid in @($Rids | Where-Object { $_ -like 'osx-*' })) {
        @{ Name = "snip-$rid"; Files = @("snip-$rid.tar.gz", "snip-$rid-symbols.tar.gz") }
        @{ Name = "Snippy.Snip.$rid"; Files = @("Snippy.Snip.$rid.$Version.nupkg", "Snippy.Snip.$rid-symbols.tar.gz") }
        @{ Name = "Snippy.Snip.Mcp.$rid"; Files = @("Snippy.Snip.Mcp.$rid.$Version.nupkg", "Snippy.Snip.Mcp.$rid-symbols.tar.gz") }
    }
}

function Get-Sha256([string]$Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $stream = [System.IO.File]::OpenRead($Path)
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '').ToLowerInvariant() }
    finally { $stream.Dispose(); $sha.Dispose() }
}

function Test-Group([string]$What, [string[]]$Expected, [string[]]$Actual) {
    # FAIL lines for one group: its count, then each missing and each unexpected file.
    $lines = @()
    if ($Actual.Count -ne $Expected.Count) { $lines += "FAIL expected $($Expected.Count) $What, found $($Actual.Count)" }
    foreach ($name in $Expected) { if ($Actual -cnotcontains $name) { $lines += "FAIL $What`: $name is missing" } }
    foreach ($name in $Actual) { if ($Expected -cnotcontains $name) { $lines += "FAIL $What`: $name is not expected" } }
    return $lines
}

function Read-Checksums([string]$Path) {
    # File name to lowercase SHA-256, from sha256sum's "<sha256>  <file>" lines.
    $map = @{}
    foreach ($line in [System.IO.File]::ReadAllLines($Path)) {
        $match = [regex]::Match($line, '^(?<hash>[0-9a-fA-F]{64}) [ *](?<file>.+)$')
        if ($match.Success) { $map[$match.Groups['file'].Value] = $match.Groups['hash'].Value.ToLowerInvariant() }
    }
    return $map
}

function Test-ReleaseFolder([string]$Directory, [string]$Version, [bool]$AllowMissingMac) {
    # Output lines: FAIL lines, or one ok line; with $AllowMissingMac, a NOTE line per absent macOS build before it.
    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return @("FAIL $Directory is not a folder") }
    $expected = Get-ExpectedFiles $Version
    $names = @(Get-ChildItem -LiteralPath $Directory -File | ForEach-Object { $_.Name })
    $nupkg = @($names | Where-Object { $_.EndsWith('.nupkg') -and -not $_.EndsWith('.snupkg') })
    $snupkg = @($names | Where-Object { $_.EndsWith('.snupkg') })
    $symbols = @($names | Where-Object { $_ -match '-symbols\.(zip|tar\.gz)$' })
    $archives = @($names | Where-Object { $_ -match '^snip-[a-z0-9]+-[a-z0-9]+\.(zip|tar\.gz)$' })
    $notes = @()
    if ($AllowMissingMac) {
        foreach ($build in @(Get-MacBuilds $Version)) {
            if (@($build.Files | Where-Object { $names -ccontains $_ }).Count -gt 0) { continue }
            $notes += "NOTE the macOS build $($build.Name) is missing from this preview"
            foreach ($group in @('Nupkg', 'Symbols', 'Archives')) {
                $expected[$group] = @($expected[$group] | Where-Object { $build.Files -cnotcontains $_ })
            }
        }
    }
    $lines = @()
    $lines += Test-Group '.nupkg' $expected.Nupkg $nupkg
    $lines += Test-Group '.snupkg' $expected.Snupkg $snupkg
    $lines += Test-Group 'native symbol assets' $expected.Symbols $symbols
    $lines += Test-Group 'snip archives' $expected.Archives $archives
    $all = @($expected.Nupkg + $expected.Snupkg + $expected.Symbols + $expected.Archives | Where-Object { $names -ccontains $_ })
    foreach ($name in $all) {
        if ((Get-Item -LiteralPath (Join-Path $Directory $name)).Length -eq 0) { $lines += "FAIL $name is empty" }
    }
    $sums = Join-Path $Directory 'SHA256SUMS'
    if (-not (Test-Path -LiteralPath $sums -PathType Leaf)) { return @($lines + "FAIL SHA256SUMS is not in $Directory") }
    $listed = Read-Checksums $sums
    foreach ($name in $all) {
        if (-not $listed.ContainsKey($name)) { $lines += "FAIL $name is not listed in SHA256SUMS"; continue }
        if ($listed[$name] -ne (Get-Sha256 (Join-Path $Directory $name))) { $lines += "FAIL $name`: SHA256SUMS gives the wrong SHA-256" }
    }
    if ($lines.Count -gt 0) { return @($notes + $lines) }
    return @($notes + "ok   $($expected.Nupkg.Count) .nupkg, $($expected.Snupkg.Count) .snupkg, $($expected.Symbols.Count) native symbol assets and $($expected.Archives.Count) snip archives at $Version, each in SHA256SUMS")
}

# ---------------------------------------------------------------------------------------------
# Self-test: sample release folders.

function New-SampleRelease([string]$Directory, [string]$Version) {
    New-Item -ItemType Directory -Path $Directory -Force | Out-Null
    $expected = Get-ExpectedFiles $Version
    foreach ($name in ($expected.Nupkg + $expected.Snupkg + $expected.Symbols + $expected.Archives)) {
        [System.IO.File]::WriteAllText((Join-Path $Directory $name), "sample $name")
    }
    Write-SampleChecksums $Directory
}

function Write-SampleChecksums([string]$Directory) {
    $lines = Get-ChildItem -LiteralPath $Directory -File | Where-Object { $_.Name -ne 'SHA256SUMS' } | Sort-Object Name |
        ForEach-Object { "$(Get-Sha256 $_.FullName)  $($_.Name)" }
    [System.IO.File]::WriteAllText((Join-Path $Directory 'SHA256SUMS'), (($lines -join "`n") + "`n"))
}

function Invoke-SelfTest {
    $v = '1.2.3-preview.4'
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('Test-ReleaseFiles-' + [guid]::NewGuid().ToString('N'))
    $cases = @(
        @{ Name = 'complete release (3 .snupkg beside 15 .nupkg)'; Fail = @(); Change = { param($d) } },
        @{ Name = '14 .nupkg'; Fail = @('expected 15 .nupkg, found 14', "Snippy.Snip.Mcp.osx-x64.$v.nupkg is missing"); Change = {
                param($d) Remove-Item (Join-Path $d "Snippy.Snip.Mcp.osx-x64.$v.nupkg"); Write-SampleChecksums $d } },
        @{ Name = '16 .nupkg'; Fail = @('expected 15 .nupkg, found 16', "Snippy.Snip.linux-musl-x64.$v.nupkg is not expected"); Change = {
                param($d) [System.IO.File]::WriteAllText((Join-Path $d "Snippy.Snip.linux-musl-x64.$v.nupkg"), 'x'); Write-SampleChecksums $d } },
        @{ Name = 'a .nupkg at another version'; Fail = @("Snippy.Snip.Api.$v.nupkg is missing", 'Snippy.Snip.Api.9.9.9.nupkg is not expected'); Change = {
                param($d) Rename-Item (Join-Path $d "Snippy.Snip.Api.$v.nupkg") 'Snippy.Snip.Api.9.9.9.nupkg'; Write-SampleChecksums $d } },
        @{ Name = 'missing .snupkg'; Fail = @('expected 3 .snupkg, found 2', "Snippy.Snip.win-arm64.$v.snupkg is missing"); Change = {
                param($d) Remove-Item (Join-Path $d "Snippy.Snip.win-arm64.$v.snupkg"); Write-SampleChecksums $d } },
        @{ Name = 'unexpected .snupkg'; Fail = @('expected 3 .snupkg, found 4', "Snippy.Snip.Mcp.win-x64.$v.snupkg is not expected"); Change = {
                param($d) [System.IO.File]::WriteAllText((Join-Path $d "Snippy.Snip.Mcp.win-x64.$v.snupkg"), 'x'); Write-SampleChecksums $d } },
        @{ Name = 'missing symbol asset'; Fail = @('expected 16 native symbol assets, found 15', 'snip-osx-x64-symbols.tar.gz is missing'); Change = {
                param($d) Remove-Item (Join-Path $d 'snip-osx-x64-symbols.tar.gz'); Write-SampleChecksums $d } },
        @{ Name = 'empty symbol asset'; Fail = @('Snippy.Snip.Mcp.win-arm64-symbols.zip is empty'); Change = {
                param($d) [System.IO.File]::WriteAllBytes((Join-Path $d 'Snippy.Snip.Mcp.win-arm64-symbols.zip'), [byte[]]@()); Write-SampleChecksums $d } },
        @{ Name = 'unexpected symbol asset'; Fail = @('expected 16 native symbol assets, found 17', 'Snippy.Snip.win-x64-symbols.zip is not expected'); Change = {
                param($d) [System.IO.File]::WriteAllText((Join-Path $d 'Snippy.Snip.win-x64-symbols.zip'), 'x'); Write-SampleChecksums $d } },
        @{ Name = 'file missing from SHA256SUMS'; Fail = @("Snippy.Snip.Api.$v.snupkg is not listed in SHA256SUMS"); Change = {
                param($d)
                $p = Join-Path $d 'SHA256SUMS'
                [System.IO.File]::WriteAllLines($p, [string[]]@([System.IO.File]::ReadAllLines($p) | Where-Object { -not $_.EndsWith(" Snippy.Snip.Api.$v.snupkg") })) } },
        @{ Name = 'wrong checksum'; Fail = @('linux-arm64-symbols.tar.gz: SHA256SUMS gives the wrong SHA-256'); Change = {
                param($d) [System.IO.File]::WriteAllText((Join-Path $d 'Snippy.Snip.linux-arm64-symbols.tar.gz'), 'changed after the checksums') } },
        @{ Name = 'no SHA256SUMS'; Fail = @('SHA256SUMS is not in'); Change = { param($d) Remove-Item (Join-Path $d 'SHA256SUMS') } },
        @{ Name = 'complete preview'; Mac = $true; Fail = @(); Change = { param($d) } },
        @{ Name = 'preview without the Intel Mac archive'; Mac = $true; Fail = @(); Note = @('snip-osx-x64 is missing'); Change = {
                param($d) Remove-Item (Join-Path $d 'snip-osx-x64*'); Write-SampleChecksums $d } },
        @{ Name = 'preview without any macOS build'; Mac = $true; Fail = @(); Change = { param($d) Remove-Item (Join-Path $d '*osx-*'); Write-SampleChecksums $d }
            Note = @('snip-osx-x64 is', 'snip-osx-arm64 is', 'Snippy.Snip.osx-x64 is', 'Snippy.Snip.osx-arm64 is', 'Snippy.Snip.Mcp.osx-x64 is', 'Snippy.Snip.Mcp.osx-arm64 is') },
        @{ Name = 'numbered release without the Intel Mac archive'; Fail = @('expected 16 native symbol assets, found 15', 'snip-osx-x64-symbols.tar.gz is missing', 'expected 6 snip archives, found 5', 'snip-osx-x64.tar.gz is missing'); Change = {
                param($d) Remove-Item (Join-Path $d 'snip-osx-x64*'); Write-SampleChecksums $d } },
        @{ Name = 'preview with a macOS archive but not its symbols'; Mac = $true; Fail = @('expected 16 native symbol assets, found 15', 'snip-osx-x64-symbols.tar.gz is missing'); Change = {
                param($d) Remove-Item (Join-Path $d 'snip-osx-x64-symbols.tar.gz'); Write-SampleChecksums $d } },
        @{ Name = 'preview without a Linux archive'; Mac = $true; Fail = @('expected 16 native symbol assets, found 15', 'snip-linux-arm64-symbols.tar.gz is missing', 'expected 6 snip archives, found 5', 'snip-linux-arm64.tar.gz is missing'); Change = {
                param($d) Remove-Item (Join-Path $d 'snip-linux-arm64*'); Write-SampleChecksums $d } }
    )
    $failed = 0
    try {
        foreach ($case in $cases) {
            $dir = Join-Path $root ($case.Name -replace '[^\w]+', '-')
            New-SampleRelease $dir $v
            & $case.Change $dir
            $lines = @(Test-ReleaseFolder $dir $v ([bool]$case.Mac))
            $notes = @($lines | Where-Object { $_.StartsWith('NOTE') })
            $wantNotes = @($case.Note | Where-Object { $_ })
            $fails = @($lines | Where-Object { $_.StartsWith('FAIL') })
            $passed = $fails.Count -eq $case.Fail.Count -and $notes.Count -eq $wantNotes.Count
            foreach ($want in $wantNotes) { if (-not ($notes | Where-Object { $_.Contains($want) })) { $passed = $false } }
            foreach ($want in $case.Fail) { if (-not ($fails | Where-Object { $_.Contains($want) })) { $passed = $false } }
            if ($passed) { Write-Host "pass $($case.Name)" }
            else {
                $failed++
                Write-Host "FAIL self-test case '$($case.Name)': expected $(if ($case.Fail.Count) { "the failures $($case.Fail -join '; ')" } else { 'no failure' }), got:"
                $lines | ForEach-Object { Write-Host "       $_" }
            }
        }
    }
    finally { Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue }
    if ($failed -gt 0) { Write-Host "$failed of $($cases.Count) self-test cases failed."; return 1 }
    Write-Host "All $($cases.Count) self-test cases passed."
    return 0
}

if ($SelfTest) { exit (Invoke-SelfTest) }

if (-not $DistDirectory -or -not $Version) { Write-Host 'FAIL give -DistDirectory and -Version (or -SelfTest)'; exit 1 }
$result = @(Test-ReleaseFolder $DistDirectory $Version $AllowMissingMac.IsPresent)
$result | ForEach-Object { Write-Host $_ }
if (@($result | Where-Object { $_.StartsWith('FAIL') }).Count -gt 0) { exit 1 }
exit 0
