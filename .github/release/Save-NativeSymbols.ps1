<#
.SYNOPSIS
  Keeps the native debug symbols of one native AOT binary as a release asset (ADR-0122, BL-266).

.DESCRIPTION
  Run by release.yml in the job that published the binary, straight after the publish or pack,
  so the symbol file always comes from the compile that made the binary it describes.

  ILCompiler leaves the native symbols beside the binary in the publish folder:

    RID      binary        symbol file        asset (in -OutDirectory)
    win-*    <Name>.exe    <Name>.pdb         <AssetName>.zip     holding <Name>.pdb
    linux-*  <Name>        <Name>.dbg         <AssetName>.tar.gz  holding <Name>.dbg
    osx-*    <Name>        <Name>.dSYM/       <AssetName>.tar.gz  holding the <Name>.dSYM bundle

  Off Windows ILCompiler's StripSymbols (the default) writes the .dbg (objcopy --only-keep-debug,
  then --add-gnu-debuglink) or the .dSYM (dsymutil) before it strips the binary. This script fails
  (exit 1, a line starting FAIL) when the symbol file is missing, empty or not of its format (a
  native MSF PDB, an ELF file, a Mach-O DWARF file inside the bundle), so no stripped binary is
  released without its symbols. With -PackagePath it also fails unless the package's
  tools/any/<rid>/<binary> is byte-identical to the published binary, which proves the symbols in
  the publish folder belong to the binary that was packed. Matching each symbol file to its binary
  by PDB GUID, GNU build-id or Mach-O UUID is BL-268's check.

.PARAMETER PublishDirectory
  The folder holding the binary and its symbols: publish/ of `dotnet publish -o publish`, or
  bin/Release/net10.0/<rid>/publish of a `dotnet pack -r <rid>`.

.PARAMETER Name
  The binary's name without extension: snip, or Snip.Mcp.

.PARAMETER Rid
  The runtime identifier it was built for (win-x64, linux-arm64, osx-x64, ...).

.PARAMETER AssetName
  The asset's file name without extension, e.g. snip-linux-x64-symbols.

.PARAMETER OutDirectory
  Where the asset is written; made when missing.

.PARAMETER PackagePath
  Optional .nupkg whose tools/any/<rid>/<binary> must be the published binary.

.PARAMETER SelfTest
  Builds fake publish folders for the three platforms in a temporary folder and checks the verdicts.

.EXAMPLE
  ./.github/release/Save-NativeSymbols.ps1 -PublishDirectory publish -Name snip -Rid linux-x64 -AssetName snip-linux-x64-symbols -OutDirectory .
#>
[CmdletBinding()]
param(
    [string]$PublishDirectory,
    [string]$Name,
    [string]$Rid,
    [string]$AssetName,
    [string]$OutDirectory,
    [string]$PackagePath,
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# The first bytes of each symbol format. A native Windows PDB is an MSF file; a portable (managed)
# PDB starts BSJB and is not what a native debugger needs.
$MsfMagic = [System.Text.Encoding]::ASCII.GetBytes("Microsoft C/C++ MSF 7.00`r`n")
$ElfMagic = [byte[]](0x7F, 0x45, 0x4C, 0x46)
$MachOMagic = [byte[]](0xCF, 0xFA, 0xED, 0xFE)

function Get-Layout([string]$Name, [string]$Rid) {
    # Binary file name, symbol name, whether the symbol is a folder, the magic of the symbol data, and the asset extension.
    if ($Rid -like 'win-*') { return @{ Binary = "$Name.exe"; Symbol = "$Name.pdb"; IsFolder = $false; Magic = $MsfMagic; Format = 'a native MSF PDB'; Extension = '.zip' } }
    if ($Rid -like 'linux-*') { return @{ Binary = $Name; Symbol = "$Name.dbg"; IsFolder = $false; Magic = $ElfMagic; Format = 'an ELF file'; Extension = '.tar.gz' } }
    if ($Rid -like 'osx-*') { return @{ Binary = $Name; Symbol = "$Name.dSYM"; IsFolder = $true; Magic = $MachOMagic; Format = 'a Mach-O DWARF file'; Extension = '.tar.gz' } }
    return $null
}

function Test-StartsWith([string]$Path, [byte[]]$Magic) {
    $stream = [System.IO.File]::OpenRead($Path)
    try {
        $head = New-Object byte[] $Magic.Length
        $read = $stream.Read($head, 0, $head.Length)
        if ($read -ne $Magic.Length) { return $false }
        for ($i = 0; $i -lt $Magic.Length; $i++) { if ($head[$i] -ne $Magic[$i]) { return $false } }
        return $true
    }
    finally { $stream.Dispose() }
}

function Get-SymbolDataPath([string]$SymbolPath, [hashtable]$Layout, [string]$Name) {
    # The file whose bytes are the debug information: the symbol file, or the DWARF file inside a .dSYM bundle.
    if (-not $Layout.IsFolder) { return $SymbolPath }
    return [System.IO.Path]::Combine($SymbolPath, 'Contents', 'Resources', 'DWARF', $Name)
}

function Get-Sha256([System.IO.Stream]$Stream) {
    # Lowercase hex SHA-256 of a stream, which it closes. (Get-FileHash is not in every PowerShell.)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash($Stream)).Replace('-', '').ToLowerInvariant() }
    finally { $Stream.Dispose(); $sha.Dispose() }
}

function Test-PackedBinary([string]$PackagePath, [string]$Rid, [string]$BinaryFile, [string]$BinaryPath) {
    # A failure message, or $null when the package holds the very binary that was published.
    if (-not (Test-Path -LiteralPath $PackagePath -PathType Leaf)) { return "FAIL $PackagePath is not there" }
    $entryName = "tools/any/$Rid/$BinaryFile"
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $PackagePath).Path)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -eq $entryName } | Select-Object -First 1
        if ($null -eq $entry) { return "FAIL $([System.IO.Path]::GetFileName($PackagePath)) has no $entryName" }
        $packed = Get-Sha256 $entry.Open()
    }
    finally { $zip.Dispose() }
    $published = Get-Sha256 ([System.IO.File]::OpenRead($BinaryPath))
    if ($packed -ne $published) { return "FAIL $([System.IO.Path]::GetFileName($PackagePath)): its $entryName is not the published $BinaryFile, so the symbols beside that binary do not describe it" }
    return $null
}

function New-SymbolAsset([string]$PublishDirectory, [hashtable]$Layout, [string]$AssetPath) {
    if (Test-Path -LiteralPath $AssetPath) { Remove-Item -LiteralPath $AssetPath -Force }
    $source = Join-Path $PublishDirectory $Layout.Symbol
    if ($Layout.Extension -eq '.zip') {
        $zip = [System.IO.Compression.ZipFile]::Open($AssetPath, [System.IO.Compression.ZipArchiveMode]::Create)
        try { [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $source, $Layout.Symbol, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null }
        finally { $zip.Dispose() }
        return
    }
    # tar keeps the .dSYM bundle's folders. Run from the asset's folder with a relative archive name,
    # because GNU tar reads a colon in an archive path (C:\...) as a remote host.
    Push-Location -LiteralPath ([System.IO.Path]::GetDirectoryName($AssetPath))
    try {
        & tar -czf ([System.IO.Path]::GetFileName($AssetPath)) -C $PublishDirectory $Layout.Symbol
        if ($LASTEXITCODE -ne 0) { throw "tar exited $LASTEXITCODE writing $AssetPath" }
    }
    finally { Pop-Location }
}

function Save-NativeSymbols([string]$PublishDirectory, [string]$Name, [string]$Rid, [string]$AssetName, [string]$OutDirectory, [string]$PackagePath) {
    # Output lines: one ok line naming the asset, or FAIL lines.
    $layout = Get-Layout $Name $Rid
    if ($null -eq $layout) { return @("FAIL $Rid is not a runtime identifier this release builds (win-*, linux-*, osx-*)") }
    if (-not (Test-Path -LiteralPath $PublishDirectory -PathType Container)) { return @("FAIL $PublishDirectory is not a folder") }
    $publish = (Resolve-Path -LiteralPath $PublishDirectory).Path
    $binary = Join-Path $publish $layout.Binary
    if (-not (Test-Path -LiteralPath $binary -PathType Leaf)) { return @("FAIL $($layout.Binary) is not in $PublishDirectory") }
    $symbol = Join-Path $publish $layout.Symbol
    $exists = if ($layout.IsFolder) { Test-Path -LiteralPath $symbol -PathType Container } else { Test-Path -LiteralPath $symbol -PathType Leaf }
    if (-not $exists) { return @("FAIL $($layout.Symbol) is not beside $($layout.Binary) in $PublishDirectory`: the native symbols were not kept, so $($layout.Binary) must not be released") }
    $data = Get-SymbolDataPath $symbol $layout $Name
    if (-not (Test-Path -LiteralPath $data -PathType Leaf) -or (Get-Item -LiteralPath $data).Length -eq 0) { return @("FAIL $($layout.Symbol) holds no debug information ($data is missing or empty)") }
    if (-not (Test-StartsWith $data $layout.Magic)) { return @("FAIL $($layout.Symbol) is not $($layout.Format) ($data)") }
    if ($PackagePath) {
        $failure = Test-PackedBinary $PackagePath $Rid $layout.Binary $binary
        if ($null -ne $failure) { return @($failure) }
    }
    New-Item -ItemType Directory -Path $OutDirectory -Force | Out-Null
    $asset = Join-Path (Resolve-Path -LiteralPath $OutDirectory).Path ($AssetName + $layout.Extension)
    New-SymbolAsset $publish $layout $asset
    return @("ok   $([System.IO.Path]::GetFileName($asset)) ($((Get-Item -LiteralPath $asset).Length) bytes) holds $($layout.Symbol) of $($layout.Binary) ($Rid)")
}

# ---------------------------------------------------------------------------------------------
# Self-test: fake publish folders whose files start with the right (or wrong) magic.

function New-FakeFile([string]$Path, [byte[]]$Head) {
    New-Item -ItemType Directory -Path ([System.IO.Path]::GetDirectoryName($Path)) -Force | Out-Null
    [System.IO.File]::WriteAllBytes($Path, [byte[]]($Head + [byte[]](1, 2, 3, 4)))
}

function New-FakePackage([string]$Path, [string]$EntryName, [byte[]]$Bytes) {
    $zip = [System.IO.Compression.ZipFile]::Open($Path, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $stream = $zip.CreateEntry($EntryName).Open()
        try { $stream.Write($Bytes, 0, $Bytes.Length) } finally { $stream.Dispose() }
    }
    finally { $zip.Dispose() }
}

function Get-AssetEntries([string]$AssetPath) {
    if ($AssetPath.EndsWith('.zip')) {
        $zip = [System.IO.Compression.ZipFile]::OpenRead($AssetPath)
        try { return @($zip.Entries | ForEach-Object { $_.FullName }) } finally { $zip.Dispose() }
    }
    Push-Location -LiteralPath ([System.IO.Path]::GetDirectoryName($AssetPath))
    try { return @(& tar -tzf ([System.IO.Path]::GetFileName($AssetPath)) | ForEach-Object { $_.TrimEnd('/') }) } finally { Pop-Location }
}

function Invoke-SelfTest {
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('Save-NativeSymbols-' + [guid]::NewGuid().ToString('N'))
    $exe = [byte[]](0x4D, 0x5A, 0x90, 0)
    $cases = @(
        @{ Name = 'Windows pdb'; Rid = 'win-x64'; Bin = 'snip'; Expect = 'snip.pdb'; Build = { param($p) New-FakeFile "$p/snip.exe" $exe; New-FakeFile "$p/snip.pdb" $MsfMagic } },
        @{ Name = 'Linux dbg'; Rid = 'linux-arm64'; Bin = 'Snip.Mcp'; Expect = 'Snip.Mcp.dbg'; Build = { param($p) New-FakeFile "$p/Snip.Mcp" $ElfMagic; New-FakeFile "$p/Snip.Mcp.dbg" $ElfMagic } },
        @{ Name = 'macOS dSYM bundle'; Rid = 'osx-x64'; Bin = 'snip'; Expect = 'snip.dSYM/Contents/Resources/DWARF/snip'; Build = { param($p) New-FakeFile "$p/snip" $MachOMagic; New-FakeFile "$p/snip.dSYM/Contents/Info.plist" ([byte[]](0x3C)); New-FakeFile "$p/snip.dSYM/Contents/Resources/DWARF/snip" $MachOMagic } },
        @{ Name = 'packed binary is the published one'; Rid = 'linux-x64'; Bin = 'snip'; Expect = 'snip.dbg'; Package = 'same'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic; New-FakeFile "$p/snip.dbg" $ElfMagic } },
        @{ Name = 'missing pdb'; Rid = 'win-arm64'; Bin = 'Snip.Mcp'; Fail = 'Snip.Mcp.pdb is not beside Snip.Mcp.exe'; Build = { param($p) New-FakeFile "$p/Snip.Mcp.exe" $exe } },
        @{ Name = 'managed pdb instead of native'; Rid = 'win-x64'; Bin = 'snip'; Fail = 'snip.pdb is not a native MSF PDB'; Build = { param($p) New-FakeFile "$p/snip.exe" $exe; New-FakeFile "$p/snip.pdb" ([System.Text.Encoding]::ASCII.GetBytes('BSJB')) } },
        @{ Name = 'missing dbg'; Rid = 'linux-x64'; Bin = 'snip'; Fail = 'snip.dbg is not beside snip'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic } },
        @{ Name = 'empty dbg'; Rid = 'linux-x64'; Bin = 'snip'; Fail = 'snip.dbg holds no debug information'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic; New-Item -ItemType File -Path "$p/snip.dbg" | Out-Null } },
        @{ Name = 'dSYM with no DWARF'; Rid = 'osx-arm64'; Bin = 'Snip.Mcp'; Fail = 'Snip.Mcp.dSYM holds no debug information'; Build = { param($p) New-FakeFile "$p/Snip.Mcp" $MachOMagic; New-FakeFile "$p/Snip.Mcp.dSYM/Contents/Info.plist" ([byte[]](0x3C)) } },
        @{ Name = 'missing binary'; Rid = 'osx-arm64'; Bin = 'snip'; Fail = 'snip is not in'; Build = { param($p) New-FakeFile "$p/snip.dSYM/Contents/Resources/DWARF/snip" $MachOMagic } },
        @{ Name = 'packed binary differs'; Rid = 'linux-x64'; Bin = 'snip'; Package = 'other'; Fail = 'is not the published snip'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic; New-FakeFile "$p/snip.dbg" $ElfMagic } },
        @{ Name = 'package without the binary'; Rid = 'linux-x64'; Bin = 'snip'; Package = 'none'; Fail = 'has no tools/any/linux-x64/snip'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic; New-FakeFile "$p/snip.dbg" $ElfMagic } },
        @{ Name = 'unknown RID'; Rid = 'freebsd-x64'; Bin = 'snip'; Fail = 'freebsd-x64 is not a runtime identifier'; Build = { param($p) New-FakeFile "$p/snip" $ElfMagic } }
    )
    $failed = 0
    try {
        foreach ($case in $cases) {
            $dir = Join-Path $root ($case.Name -replace '[^\w]+', '-')
            $publish = Join-Path $dir 'publish'
            $out = Join-Path $dir 'out'
            New-Item -ItemType Directory -Path $publish -Force | Out-Null
            & $case.Build $publish
            $package = $null
            if ($case.Package) {
                $package = Join-Path $dir 'Fake.1.0.0.nupkg'
                $binaryFile = if ($case.Rid -like 'win-*') { "$($case.Bin).exe" } else { $case.Bin }
                $entry = if ($case.Package -eq 'none') { 'README.md' } else { "tools/any/$($case.Rid)/$binaryFile" }
                $bytes = if ($case.Package -eq 'same') { [System.IO.File]::ReadAllBytes((Join-Path $publish $binaryFile)) } else { [byte[]](9, 9, 9) }
                New-FakePackage $package $entry $bytes
            }
            $asset = "$($case.Bin)-$($case.Rid)-symbols"
            $lines = @(Save-NativeSymbols $publish $case.Bin $case.Rid $asset $out $package)
            $fails = @($lines | Where-Object { $_.StartsWith('FAIL') })
            if ($case.Fail) {
                $passed = $fails.Count -eq 1 -and $fails[0].Contains($case.Fail) -and -not (Test-Path -LiteralPath $out)
            }
            else {
                $file = @(Get-ChildItem -LiteralPath $out -File -ErrorAction SilentlyContinue)
                $passed = $fails.Count -eq 0 -and $file.Count -eq 1 -and ((Get-AssetEntries $file[0].FullName) -contains $case.Expect)
            }
            if ($passed) { Write-Host "pass $($case.Name)" }
            else {
                $failed++
                Write-Host "FAIL self-test case '$($case.Name)': expected $(if ($case.Fail) { "one failure containing '$($case.Fail)' and no asset" } else { "an asset holding $($case.Expect)" }), got:"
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

foreach ($required in 'PublishDirectory', 'Name', 'Rid', 'AssetName', 'OutDirectory') {
    if (-not $PSBoundParameters.ContainsKey($required)) { Write-Host "FAIL -$required is required (or -SelfTest)"; exit 1 }
}
$lines = @(Save-NativeSymbols $PublishDirectory $Name $Rid $AssetName $OutDirectory $PackagePath)
$lines | ForEach-Object { Write-Host $_ }
if (@($lines | Where-Object { $_.StartsWith('FAIL') }).Count -gt 0) { exit 1 }
exit 0
