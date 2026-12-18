<#
.SYNOPSIS
    Checks that every managed Snip package in a folder can be debugged into: a .snupkg beside it,
    a PDB matching each assembly, and Source Link pointing at this repository on GitHub.

.DESCRIPTION
    ADR-0122 and BL-265. For every .nupkg in -PackageDirectory:

    - A package that holds a managed assembly (a .dll or .exe with .NET metadata) is managed. A
      pointer tool package (no assembly) and a native AOT runtime package (a native binary) are not,
      and are only listed: their symbols are native and ship as release assets.
    - A managed .nupkg needs a sibling .snupkg of the same name.
    - Every managed assembly needs its portable PDB: embedded in it, or in the .snupkg (or the
      .nupkg) in the assembly's folder under the name its CodeView debug directory entry gives. The
      PDB id (GUID and stamp) must be the one the assembly's CodeView entry records.
    - Every PDB carries Source Link custom debug information (GUID
      CC110556-A091-4D38-9FEC-25AB9A351A6A on the module), and every URL in it starts with
      https://raw.githubusercontent.com/<Repository>/<40-hex commit>/.
    - The .nuspec of a managed package names the repository and the same commit
      (<repository url="https://github.com/<Repository>" commit="...">).
    - A .snupkg with no .nupkg of the same name is an error.

    Every failure prints a line starting FAIL that names the package and, where there is one, the
    assembly; the exit code is then 1. Otherwise each package gets one ok or skip line and the exit
    code is 0. Reads the PDBs with System.Reflection.Metadata from the .NET runtime pwsh runs on,
    no package; under Windows PowerShell 5.1, which lacks it, the script runs itself again in pwsh.

.PARAMETER PackageDirectory
    The folder holding the .nupkg and .snupkg files, e.g. the -o folder of dotnet pack.

.PARAMETER Repository
    The GitHub owner/name the Source Link URLs and the nuspec must name. Default StewartScottRogers/Snip.

.PARAMETER SelfTest
    Builds small packages in a temporary folder (assemblies and PDBs written with
    System.Reflection.Metadata) and checks the verdicts: a good package, an embedded PDB, a package
    with no managed code, and one each of a missing .snupkg, a missing PDB, a mismatched PDB id, no
    Source Link, a Source Link URL off raw.githubusercontent.com, a nuspec commit that differs, and
    an orphan .snupkg.

.EXAMPLE
    pwsh -NoProfile -File Test-PackageSymbols.ps1 artifacts/packages

.EXAMPLE
    powershell -NoProfile -File Test-PackageSymbols.ps1 -SelfTest
#>
param(
    [Parameter(Position = 0)]
    [string]$PackageDirectory,
    [string]$Repository = 'StewartScottRogers/Snip',
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSEdition -eq 'Desktop') {
    # Windows PowerShell runs on .NET Framework, which has no System.Reflection.Metadata.
    $pwsh = Get-Command pwsh -ErrorAction SilentlyContinue
    if ($null -eq $pwsh) {
        Write-Host 'FAIL Test-PackageSymbols.ps1 needs PowerShell 7 (pwsh) for System.Reflection.Metadata, and pwsh is not on PATH.'
        exit 1
    }
    $arguments = @('-NoProfile', '-File', $PSCommandPath)
    if ($PackageDirectory) { $arguments += @('-PackageDirectory', $PackageDirectory) }
    $arguments += @('-Repository', $Repository)
    if ($SelfTest) { $arguments += '-SelfTest' }
    & $pwsh.Source @arguments
    exit $LASTEXITCODE
}

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Reflection.Metadata

$SourceLinkKind = [guid]'CC110556-A091-4D38-9FEC-25AB9A351A6A'

function Read-ZipEntryBytes([System.IO.Compression.ZipArchiveEntry]$Entry) {
    $stream = $Entry.Open()
    try {
        $memory = [System.IO.MemoryStream]::new()
        $stream.CopyTo($memory)
        return , $memory.ToArray()
    }
    finally { $stream.Dispose() }
}

function Get-ZipEntryMap([System.IO.Compression.ZipArchive]$Zip) {
    # Entry name (forward slashes, lower case) to entry.
    $map = @{}
    foreach ($entry in $Zip.Entries) { $map[$entry.FullName.Replace('\', '/').ToLowerInvariant()] = $entry }
    return $map
}

function Get-PdbFacts([byte[]]$PdbBytes) {
    # The PDB's id (GUID and stamp) and the URLs of its Source Link map, or an Error.
    $provider = [System.Reflection.Metadata.MetadataReaderProvider]::FromPortablePdbStream([System.IO.MemoryStream]::new($PdbBytes))
    try {
        $reader = $provider.GetMetadataReader()
        $id = [byte[]]@($reader.DebugMetadataHeader.Id)
        $facts = @{
            Guid  = [guid]::new([byte[]]$id[0..15])
            Stamp = [BitConverter]::ToUInt32($id, 16)
            Urls  = $null
        }
        $module = [System.Reflection.Metadata.Ecma335.MetadataTokens]::EntityHandle(1)
        foreach ($handle in $reader.GetCustomDebugInformation($module)) {
            $information = $reader.GetCustomDebugInformation($handle)
            if ($reader.GetGuid($information.Kind) -ne $SourceLinkKind) { continue }
            $json = [System.Text.Encoding]::UTF8.GetString($reader.GetBlobBytes($information.Value)) | ConvertFrom-Json
            $facts.Urls = @($json.documents.PSObject.Properties | ForEach-Object { [string]$_.Value })
        }
        return $facts
    }
    finally { $provider.Dispose() }
}

function Get-EmbeddedPdbBytes([byte[]]$AssemblyBytes) {
    # The embedded portable PDB, decompressed, or $null.
    $pe = [System.Reflection.PortableExecutable.PEReader]::new([System.IO.MemoryStream]::new($AssemblyBytes))
    try {
        foreach ($entry in $pe.ReadDebugDirectory()) {
            if ($entry.Type -ne [System.Reflection.PortableExecutable.DebugDirectoryEntryType]::EmbeddedPortablePdb) { continue }
            # The entry's data: 'MPDB', the uncompressed size, then the deflated PDB.
            $section = $pe.GetSectionData($entry.DataRelativeVirtualAddress)
            $raw = [byte[]]@($section.GetContent(0, $entry.DataSize))
            $deflate = [System.IO.Compression.DeflateStream]::new([System.IO.MemoryStream]::new($raw, 8, $raw.Length - 8), [System.IO.Compression.CompressionMode]::Decompress)
            $out = [System.IO.MemoryStream]::new()
            $deflate.CopyTo($out)
            return , $out.ToArray()
        }
        return $null
    }
    finally { $pe.Dispose() }
}

function Get-CodeViewEntries([byte[]]$AssemblyBytes) {
    # $null for a file that is not a managed assembly; otherwise its CodeView debug directory entries.
    $pe = [System.Reflection.PortableExecutable.PEReader]::new([System.IO.MemoryStream]::new($AssemblyBytes))
    try {
        try { if (-not $pe.HasMetadata) { return $null } } catch [System.BadImageFormatException] { return $null }
        $entries = [System.Collections.Generic.List[object]]::new()
        foreach ($entry in $pe.ReadDebugDirectory()) {
            if ($entry.Type -ne [System.Reflection.PortableExecutable.DebugDirectoryEntryType]::CodeView) { continue }
            $data = $pe.ReadCodeViewDebugDirectoryData($entry)
            $entries.Add([pscustomobject]@{ Guid = $data.Guid; Stamp = [uint32]$entry.Stamp; Path = $data.Path })
        }
        return , $entries
    }
    finally { $pe.Dispose() }
}

function Find-PdbBytes([string]$AssemblyEntry, [object[]]$CodeViews, [byte[]]$AssemblyBytes, [hashtable[]]$EntryMaps) {
    # The assembly's PDB: embedded first, then by its CodeView file name in the assembly's folder of each package.
    $embedded = Get-EmbeddedPdbBytes $AssemblyBytes
    if ($null -ne $embedded) { return @{ Bytes = $embedded; Where = 'embedded' } }
    $folder = ''
    $slash = $AssemblyEntry.LastIndexOf('/')
    if ($slash -ge 0) { $folder = $AssemblyEntry.Substring(0, $slash + 1) }
    foreach ($codeView in $CodeViews) {
        $name = [System.IO.Path]::GetFileName($codeView.Path.Replace('\', '/'))
        $key = ($folder + $name).ToLowerInvariant()
        foreach ($map in $EntryMaps) {
            if ($map.Map.ContainsKey($key)) { return @{ Bytes = (Read-ZipEntryBytes $map.Map[$key]); Where = $map.Name } }
        }
    }
    return $null
}

function Get-NuspecRepository([hashtable]$EntryMap) {
    # The nuspec's <repository> element's url and commit, or $null.
    foreach ($key in $EntryMap.Keys) {
        if ($key.Contains('/') -or -not $key.EndsWith('.nuspec')) { continue }
        [xml]$nuspec = [System.Text.Encoding]::UTF8.GetString((Read-ZipEntryBytes $EntryMap[$key])).TrimStart([char]0xFEFF)
        $element = $nuspec.package.metadata.repository
        if ($null -eq $element) { return $null }
        return @{ Url = [string]$element.url; Commit = [string]$element.commit }
    }
    return $null
}

function Test-SourceLinkUrls([string[]]$Urls, [string]$Repository) {
    # The commit every URL names, or an error message.
    if ($null -eq $Urls -or $Urls.Count -eq 0) { return @{ Error = 'has no Source Link custom debug information (CC110556-A091-4D38-9FEC-25AB9A351A6A)' } }
    $pattern = '^https://raw\.githubusercontent\.com/' + [regex]::Escape($Repository) + '/(?<commit>[0-9a-f]{40})/'
    $commits = @{}
    foreach ($url in $Urls) {
        $match = [regex]::Match($url, $pattern)
        if (-not $match.Success) { return @{ Error = "has a Source Link URL that is not https://raw.githubusercontent.com/$Repository/<commit>/: $url" } }
        $commits[$match.Groups['commit'].Value] = $true
    }
    if ($commits.Count -ne 1) { return @{ Error = "has Source Link URLs naming $($commits.Count) commits" } }
    return @{ Commit = @($commits.Keys)[0] }
}

function Test-Assembly([string]$Package, [string]$AssemblyEntry, [byte[]]$AssemblyBytes, [object[]]$CodeViews, [hashtable[]]$EntryMaps, [string]$Repository) {
    # Failure messages for one managed assembly, and the Source Link commit when it is good.
    $label = "$Package`: $AssemblyEntry"
    if ($CodeViews.Count -eq 0) { return @{ Failures = @("FAIL $label has no CodeView debug directory entry, so no PDB can match it") } }
    $found = Find-PdbBytes $AssemblyEntry $CodeViews $AssemblyBytes $EntryMaps
    if ($null -eq $found) {
        $names = ($CodeViews | ForEach-Object { [System.IO.Path]::GetFileName($_.Path.Replace('\', '/')) }) -join ', '
        return @{ Failures = @("FAIL $label has no PDB: $names is not embedded, nor beside it in the .snupkg or the .nupkg") }
    }
    $pdb = Get-PdbFacts $found.Bytes
    $matching = @($CodeViews | Where-Object { $_.Guid -eq $pdb.Guid -and $_.Stamp -eq $pdb.Stamp })
    if ($matching.Count -eq 0) {
        return @{ Failures = @("FAIL $label`: its PDB ($($found.Where)) has id $($pdb.Guid)/$('{0:X8}' -f $pdb.Stamp), but the assembly's debug directory records $(($CodeViews | ForEach-Object { "$($_.Guid)/$('{0:X8}' -f $_.Stamp)" }) -join ', ')") }
    }
    $sourceLink = Test-SourceLinkUrls $pdb.Urls $Repository
    if ($sourceLink.Error) { return @{ Failures = @("FAIL $label`: its PDB ($($found.Where)) $($sourceLink.Error)") } }
    return @{ Failures = @(); Commit = $sourceLink.Commit }
}

function Test-Package([System.IO.FileInfo]$Nupkg, [string]$Repository) {
    # Output lines for one .nupkg: one ok or skip line, or its FAIL lines.
    $snupkgPath = [System.IO.Path]::ChangeExtension($Nupkg.FullName, '.snupkg')
    $zip = [System.IO.Compression.ZipFile]::OpenRead($Nupkg.FullName)
    $symbols = $null
    try {
        $map = Get-ZipEntryMap $zip
        $managed = [System.Collections.Generic.List[object]]::new()
        foreach ($key in ($map.Keys | Sort-Object)) {
            if (-not ($key.EndsWith('.dll') -or $key.EndsWith('.exe'))) { continue }
            $bytes = Read-ZipEntryBytes $map[$key]
            $codeViews = Get-CodeViewEntries $bytes
            if ($null -ne $codeViews) { $managed.Add(@{ Entry = $map[$key].FullName.Replace('\', '/'); Bytes = $bytes; CodeViews = @($codeViews) }) }
        }
        if ($managed.Count -eq 0) { return @("skip $($Nupkg.Name): no managed assembly (a tool pointer or native package)") }
        if (-not (Test-Path -LiteralPath $snupkgPath)) { return @("FAIL $($Nupkg.Name) holds $($managed.Count) managed assemblies but has no $([System.IO.Path]::GetFileName($snupkgPath)) beside it") }
        $symbols = [System.IO.Compression.ZipFile]::OpenRead($snupkgPath)
        $maps = @(@{ Name = '.snupkg'; Map = (Get-ZipEntryMap $symbols) }, @{ Name = '.nupkg'; Map = $map })
        $failures = [System.Collections.Generic.List[string]]::new()
        $commits = @{}
        foreach ($assembly in $managed) {
            $result = Test-Assembly $Nupkg.Name $assembly.Entry $assembly.Bytes $assembly.CodeViews $maps $Repository
            foreach ($failure in $result.Failures) { $failures.Add($failure) }
            if ($result.Commit) { $commits[$result.Commit] = $true }
        }
        $nuspecRepository = Get-NuspecRepository $map
        $expectedUrl = "https://github.com/$Repository"
        if ($null -eq $nuspecRepository -or $nuspecRepository.Url -ne $expectedUrl -or -not $nuspecRepository.Commit) {
            $failures.Add("FAIL $($Nupkg.Name): its .nuspec has no <repository url=`"$expectedUrl`" commit=`"...`"> element")
        }
        elseif ($commits.Count -gt 0 -and -not $commits.ContainsKey($nuspecRepository.Commit)) {
            $failures.Add("FAIL $($Nupkg.Name): its .nuspec names commit $($nuspecRepository.Commit), but its PDBs' Source Link names $(@($commits.Keys) -join ', ')")
        }
        if ($failures.Count -gt 0) { return $failures.ToArray() }
        return @("ok   $($Nupkg.Name): $($managed.Count) managed assemblies, each with a matching PDB; Source Link https://raw.githubusercontent.com/$Repository/$($nuspecRepository.Commit)/*")
    }
    finally {
        $zip.Dispose()
        if ($null -ne $symbols) { $symbols.Dispose() }
    }
}

function Test-PackageFolder([string]$Directory, [string]$Repository) {
    # Every output line for a folder of packages.
    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return @("FAIL $Directory is not a folder") }
    $lines = [System.Collections.Generic.List[string]]::new()
    $nupkgs = @(Get-ChildItem -LiteralPath $Directory -File | Where-Object { $_.Name.EndsWith('.nupkg', [System.StringComparison]::OrdinalIgnoreCase) -and -not $_.Name.EndsWith('.snupkg', [System.StringComparison]::OrdinalIgnoreCase) } | Sort-Object Name)
    if ($nupkgs.Count -eq 0) { return @("FAIL $Directory holds no .nupkg") }
    foreach ($nupkg in $nupkgs) {
        try { foreach ($line in (Test-Package $nupkg $Repository)) { $lines.Add($line) } }
        catch { $lines.Add("FAIL $($nupkg.Name) could not be read: $($_.Exception.Message)") }
    }
    foreach ($snupkg in @(Get-ChildItem -LiteralPath $Directory -File -Filter '*.snupkg' | Sort-Object Name)) {
        if (-not (Test-Path -LiteralPath ([System.IO.Path]::ChangeExtension($snupkg.FullName, '.nupkg')))) {
            $lines.Add("FAIL $($snupkg.Name) has no $([System.IO.Path]::ChangeExtension($snupkg.Name, '.nupkg')) beside it")
        }
    }
    return $lines.ToArray()
}

# ---------------------------------------------------------------------------------------------
# Self-test fixtures: tiny assemblies and PDBs built with System.Reflection.Metadata.

function New-FixtureAssembly([string]$Name, [string[]]$SourceLinkUrls, [switch]$WrongId, [switch]$Embed) {
    # A library assembly and its portable PDB: @{ Dll = bytes; Pdb = bytes }.
    $md = [System.Reflection.Metadata.Ecma335.MetadataTokens]
    $tables = [System.Reflection.Metadata.Ecma335.MetadataBuilder]::new()
    $noGuid = [System.Reflection.Metadata.GuidHandle]::new()
    $tables.AddModule(0, $tables.GetOrAddString("$Name.dll"), $tables.GetOrAddGuid([guid]::NewGuid()), $noGuid, $noGuid) | Out-Null
    $tables.AddAssembly($tables.GetOrAddString($Name), [version]'1.0.0.0', [System.Reflection.Metadata.StringHandle]::new(), [System.Reflection.Metadata.BlobHandle]::new(), 0, [System.Reflection.AssemblyHashAlgorithm]::None) | Out-Null
    $tables.AddTypeDefinition(0, [System.Reflection.Metadata.StringHandle]::new(), $tables.GetOrAddString('<Module>'), [System.Reflection.Metadata.EntityHandle]::new(), $md::FieldDefinitionHandle(1), $md::MethodDefinitionHandle(1)) | Out-Null

    $debug = [System.Reflection.Metadata.Ecma335.MetadataBuilder]::new()
    if ($null -ne $SourceLinkUrls) {
        $documents = [ordered]@{}
        $index = 0
        foreach ($url in $SourceLinkUrls) { $documents["C:\\src\\$index\\*"] = $url; $index++ }
        $json = @{ documents = $documents } | ConvertTo-Json -Compress
        $debug.AddCustomDebugInformation($md::EntityHandle(1), $debug.GetOrAddGuid($SourceLinkKind), $debug.GetOrAddBlob([System.Text.Encoding]::UTF8.GetBytes($json))) | Out-Null
    }
    $pdbBuilder = [System.Reflection.Metadata.Ecma335.PortablePdbBuilder]::new($debug, $tables.GetRowCounts(), [System.Reflection.Metadata.MethodDefinitionHandle]::new())
    $pdbBlob = [System.Reflection.Metadata.BlobBuilder]::new()
    $pdbId = $pdbBuilder.Serialize($pdbBlob)
    $pdbBytes = $pdbBlob.ToArray()

    $recordedId = $pdbId
    if ($WrongId) { $recordedId = [System.Reflection.Metadata.BlobContentId]::new([guid]::NewGuid(), [uint32]12345) }
    $directory = [System.Reflection.PortableExecutable.DebugDirectoryBuilder]::new()
    $directory.AddCodeViewEntry("/_/obj/$Name.pdb", $recordedId, $pdbBuilder.FormatVersion)
    if ($Embed) {
        $embedded = [System.Reflection.Metadata.BlobBuilder]::new()
        $embedded.WriteBytes($pdbBytes)
        $directory.AddEmbeddedPortablePdbEntry($embedded, $pdbBuilder.FormatVersion)
    }
    $peBuilder = [System.Reflection.PortableExecutable.ManagedPEBuilder]::new(
        [System.Reflection.PortableExecutable.PEHeaderBuilder]::CreateLibraryHeader(),
        [System.Reflection.Metadata.Ecma335.MetadataRootBuilder]::new($tables),
        [System.Reflection.Metadata.BlobBuilder]::new(), $null, $null, $null, $directory)
    $peBlob = [System.Reflection.Metadata.BlobBuilder]::new()
    $peBuilder.Serialize($peBlob) | Out-Null
    return @{ Dll = $peBlob.ToArray(); Pdb = $pdbBytes }
}

function New-FixturePackage([string]$Path, [hashtable]$Entries) {
    # A zip at $Path holding $Entries (name to bytes or string).
    $zip = [System.IO.Compression.ZipFile]::Open($Path, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $Entries.Keys) {
            $value = $Entries[$name]
            if ($value -is [string]) { $value = [System.Text.Encoding]::UTF8.GetBytes($value) }
            $stream = $zip.CreateEntry($name).Open()
            try { $stream.Write([byte[]]$value, 0, $value.Length) } finally { $stream.Dispose() }
        }
    }
    finally { $zip.Dispose() }
}

function New-FixtureNuspec([string]$Commit) {
    return "<?xml version=`"1.0`"?><package xmlns=`"http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd`"><metadata><id>Fixture</id><version>1.0.0</version><repository type=`"git`" url=`"https://github.com/$Repository`" commit=`"$Commit`" /></metadata></package>"
}

function Invoke-SelfTest {
    $commit = '0123456789abcdef0123456789abcdef01234567'
    $raw = "https://raw.githubusercontent.com/$Repository/$commit/*"
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ("Test-PackageSymbols-" + [guid]::NewGuid().ToString('N'))
    $cases = @(
        @{ Name = 'good'; Fail = $null; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Good' @($raw)
                New-FixturePackage "$dir/Good.1.0.0.nupkg" @{ 'Good.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Good.dll' = $a.Dll }
                New-FixturePackage "$dir/Good.1.0.0.snupkg" @{ 'Good.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Good.pdb' = $a.Pdb } } },
        @{ Name = 'embedded PDB'; Fail = $null; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Embedded' @($raw) -Embed
                New-FixturePackage "$dir/Embedded.1.0.0.nupkg" @{ 'Embedded.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Embedded.dll' = $a.Dll }
                New-FixturePackage "$dir/Embedded.1.0.0.snupkg" @{ 'Embedded.nuspec' = (New-FixtureNuspec $commit) } } },
        @{ Name = 'no managed code'; Fail = $null; Build = {
                param($dir)
                New-FixturePackage "$dir/Native.1.0.0.nupkg" @{ 'Native.nuspec' = (New-FixtureNuspec $commit); 'tools/any/linux-x64/native.exe' = [byte[]](0x7F, 0x45, 0x4C, 0x46, 0, 0, 0, 0) } } },
        @{ Name = 'missing .snupkg'; Fail = 'Lonely.1.0.0.nupkg holds 1 managed assemblies but has no Lonely.1.0.0.snupkg'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Lonely' @($raw)
                New-FixturePackage "$dir/Lonely.1.0.0.nupkg" @{ 'Lonely.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Lonely.dll' = $a.Dll } } },
        @{ Name = 'missing PDB'; Fail = 'lib/net10.0/NoPdb.dll has no PDB'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'NoPdb' @($raw)
                New-FixturePackage "$dir/NoPdb.1.0.0.nupkg" @{ 'NoPdb.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/NoPdb.dll' = $a.Dll }
                New-FixturePackage "$dir/NoPdb.1.0.0.snupkg" @{ 'NoPdb.nuspec' = (New-FixtureNuspec $commit) } } },
        @{ Name = 'mismatched PDB id'; Fail = 'lib/net10.0/Stale.dll: its PDB (.snupkg) has id'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Stale' @($raw) -WrongId
                New-FixturePackage "$dir/Stale.1.0.0.nupkg" @{ 'Stale.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Stale.dll' = $a.Dll }
                New-FixturePackage "$dir/Stale.1.0.0.snupkg" @{ 'Stale.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Stale.pdb' = $a.Pdb } } },
        @{ Name = 'no Source Link'; Fail = 'lib/net10.0/Unlinked.dll: its PDB (.snupkg) has no Source Link'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Unlinked' $null
                New-FixturePackage "$dir/Unlinked.1.0.0.nupkg" @{ 'Unlinked.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Unlinked.dll' = $a.Dll }
                New-FixturePackage "$dir/Unlinked.1.0.0.snupkg" @{ 'Unlinked.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Unlinked.pdb' = $a.Pdb } } },
        @{ Name = 'Source Link off raw.githubusercontent.com'; Fail = 'has a Source Link URL that is not https://raw.githubusercontent.com/'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Elsewhere' @("https://github.com/$Repository/blob/$commit/*")
                New-FixturePackage "$dir/Elsewhere.1.0.0.nupkg" @{ 'Elsewhere.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Elsewhere.dll' = $a.Dll }
                New-FixturePackage "$dir/Elsewhere.1.0.0.snupkg" @{ 'Elsewhere.nuspec' = (New-FixtureNuspec $commit); 'lib/net10.0/Elsewhere.pdb' = $a.Pdb } } },
        @{ Name = 'nuspec commit differs'; Fail = 'Drifted.1.0.0.nupkg: its .nuspec names commit'; Build = {
                param($dir)
                $a = New-FixtureAssembly 'Drifted' @($raw)
                $other = 'fedcba9876543210fedcba9876543210fedcba98'
                New-FixturePackage "$dir/Drifted.1.0.0.nupkg" @{ 'Drifted.nuspec' = (New-FixtureNuspec $other); 'lib/net10.0/Drifted.dll' = $a.Dll }
                New-FixturePackage "$dir/Drifted.1.0.0.snupkg" @{ 'Drifted.nuspec' = (New-FixtureNuspec $other); 'lib/net10.0/Drifted.pdb' = $a.Pdb } } },
        @{ Name = 'orphan .snupkg'; Fail = 'Orphan.1.0.0.snupkg has no Orphan.1.0.0.nupkg beside it'; Build = {
                param($dir)
                New-FixturePackage "$dir/Native.1.0.0.nupkg" @{ 'Native.nuspec' = (New-FixtureNuspec $commit) }
                New-FixturePackage "$dir/Orphan.1.0.0.snupkg" @{ 'Orphan.nuspec' = (New-FixtureNuspec $commit) } } }
    )
    $failed = 0
    try {
        foreach ($case in $cases) {
            $dir = Join-Path $root ($case.Name -replace '[^\w]+', '-')
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
            & $case.Build $dir
            $lines = @(Test-PackageFolder $dir $Repository)
            $failLines = @($lines | Where-Object { $_.StartsWith('FAIL') })
            $passed = if ($null -eq $case.Fail) { $failLines.Count -eq 0 } else { $failLines.Count -eq 1 -and $failLines[0].Contains($case.Fail) }
            if ($passed) { Write-Host "pass $($case.Name)" }
            else {
                $failed++
                Write-Host "FAIL self-test case '$($case.Name)': expected $(if ($null -eq $case.Fail) { 'no failure' } else { "one failure containing '$($case.Fail)'" }), got:"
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

if (-not $PackageDirectory) {
    Write-Host 'FAIL give the folder of packages to check: Test-PackageSymbols.ps1 <folder>'
    exit 1
}
$lines = @(Test-PackageFolder $PackageDirectory $Repository)
$lines | ForEach-Object { Write-Host $_ }
if (@($lines | Where-Object { $_.StartsWith('FAIL') }).Count -gt 0) { exit 1 }
exit 0
