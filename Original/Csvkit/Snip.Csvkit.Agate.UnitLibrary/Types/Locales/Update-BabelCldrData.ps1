<#
.SYNOPSIS
    Regenerates BabelCldrData.cs from the CLDR 49 data Babel 2.19.0 imports (ADR-0162).

.DESCRIPTION
    Downloads, over HTTPS, the two CLDR 49 archives Babel 2.19.0's scripts/download_import_cldr.py
    names, checks them against the SHA-512 sums that script pins, and takes from them what Babel's
    scripts/import_cldr.py writes into its locale data and that Locale.parse and
    Locale.number_symbols read:

    - the locale files (common/main/*.xml of cldr-common-49.zip, plus the below-Basic locales of
      cldr-exemplars-delta-49.zip named by BELOW_BASIC_LOCALES in download_import_cldr.py), each with
      its own 'latn' group and decimal symbols as parse_number_symbols reads them (no draft, no alt);
    - parse_global's language, territory, script and variant aliases, likely subtags and parent
      exceptions.

    Nothing is computed beyond that: inheritance (localedata.load) and Locale.parse run in C#.

.PARAMETER WorkDirectory
    Where the archives are downloaded; created if missing.

.EXAMPLE
    powershell -NoProfile -File Update-BabelCldrData.ps1
#>
[CmdletBinding()]
param(
    [string]$WorkDirectory = (Join-Path ([System.IO.Path]::GetTempPath()) 'snip-babel-cldr-49')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$BabelScriptUrl = 'https://raw.githubusercontent.com/python-babel/babel/v2.19.0/scripts/download_import_cldr.py'
$Archives = @(
    @{ Name = 'cldr-common-49.zip'; Url = 'https://unicode.org/Public/cldr/49/cldr-common-49.zip'
       Sum = 'c704a2baf9ce4e28f40e242f8b2fbd0123579bb2c56daaaf8a92d72abd02485a1f60095c3cc4fe89eaf2d5c9f5fd07954c2eaee88839f97e18b1ff37cd62e2d8' },
    @{ Name = 'cldr-exemplars-delta-49.zip'; Url = 'https://unicode.org/Public/cldr/49/cldr-exemplars-delta-49.zip'
       Sum = '8c0331f4927833499d24a716e2d072a87ae169098d41886d3ae51028e4f5033f8c139339c2c8b073b59da8431663c91ed15d24a61aaa78305994e22326521836' }
)

function Get-Sha512([string]$Path) {
    $sha = [System.Security.Cryptography.SHA512]::Create()
    $stream = [System.IO.File]::OpenRead($Path)
    try { return ([System.BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '').ToLowerInvariant() }
    finally { $stream.Dispose(); $sha.Dispose() }
}

function Get-VerifiedArchive([hashtable]$Archive) {
    $path = Join-Path $WorkDirectory $Archive.Name
    if (-not (Test-Path $path) -or (Get-Sha512 $path) -ne $Archive.Sum) {
        Invoke-WebRequest -Uri $Archive.Url -OutFile $path -UseBasicParsing
    }
    $hash = (Get-Sha512 $path)
    if ($hash -ne $Archive.Sum) { throw "Checksum mismatch for $($Archive.Name): $hash" }
    return $path
}

function Read-ZipXml([System.IO.Compression.ZipArchiveEntry]$Entry) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Ignore
    $settings.XmlResolver = $null
    $stream = $Entry.Open()
    try {
        $reader = [System.Xml.XmlReader]::Create($stream, $settings)
        $document = New-Object System.Xml.XmlDocument
        $document.PreserveWhitespace = $true
        $document.Load($reader)
        return $document
    } finally { $stream.Dispose() }
}

function Format-CSharpString($Text) {
    if ($null -eq $Text) { return 'null' }
    $builder = New-Object System.Text.StringBuilder
    [void]$builder.Append('"')
    foreach ($character in $Text.ToCharArray()) {
        $code = [int]$character
        if ($code -lt 0x20 -or $code -gt 0x7E -or $character -eq '"' -or $character -eq '\') {
            [void]$builder.Append(('\u{0:X4}' -f $code))
        } else { [void]$builder.Append($character) }
    }
    [void]$builder.Append('"')
    return $builder.ToString()
}

function Format-Table([string]$Name, [string]$Summary, [System.Collections.Generic.List[string]]$Entries) {
    $lines = New-Object System.Collections.Generic.List[string]
    $line = ''
    foreach ($entry in $Entries) {
        if ($line.Length -gt 0 -and $line.Length + $entry.Length + 1 -gt 110) { $lines.Add($line); $line = '' }
        $line = if ($line.Length -eq 0) { $entry } else { "$line $entry" }
    }
    if ($line.Length -gt 0) { $lines.Add($line) }
    # One flat array of lines, never one string joined with '+': a chain of a thousand '+' is a
    # thousand-deep expression tree, and that overflows the trim analyzer's stack (AD0001) on CI.
    $text = "    /// <summary>$Summary</summary>`n    internal static readonly string[] $Name =`n    [`n"
    foreach ($line in $lines) { $text += "        `"$line`",`n" }
    $text += "    ];`n"
    return $text
}

New-Item -ItemType Directory -Force $WorkDirectory | Out-Null
$commonPath = Get-VerifiedArchive $Archives[0]
$exemplarsPath = Get-VerifiedArchive $Archives[1]

$babelScript = (Invoke-WebRequest -Uri $BabelScriptUrl -UseBasicParsing).Content
if ($babelScript -notmatch [regex]::Escape($Archives[0].Url)) { throw 'download_import_cldr.py no longer names CLDR 49.' }
$belowBasicBlock = [regex]::Match($babelScript, '(?s)BELOW_BASIC_LOCALES = frozenset\(\s*\[(.*?)\]').Groups[1].Value
$belowBasic = @([regex]::Matches($belowBasicBlock, "'([^']+)'") | ForEach-Object { $_.Groups[1].Value })
if ($belowBasic.Count -eq 0) { throw 'BELOW_BASIC_LOCALES not found.' }

# Locale files and their own 'latn' symbols (import_cldr.py, parse_number_symbols).
$localeEntries = @{}
function Add-LocaleFiles([System.IO.Compression.ZipArchive]$Zip, [scriptblock]$Wanted) {
    foreach ($entry in $Zip.Entries) {
        if ($entry.FullName -notmatch '^common/main/([^/]+)\.xml$') { continue }
        $stem = $Matches[1]
        if (-not (& $Wanted $stem)) { continue }
        $document = Read-ZipXml $entry
        $symbols = @{}
        foreach ($system in $document.SelectNodes('//numbers/symbols')) {
            if ($system.GetAttribute('numberSystem') -ne 'latn') { continue }
            foreach ($child in $system.ChildNodes) {
                if ($child.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
                if ($child.HasAttribute('draft') -or $child.HasAttribute('alt')) { continue }
                $firstText = ''
                foreach ($node in $child.ChildNodes) {
                    if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) { break }
                    if ($node.NodeType -eq [System.Xml.XmlNodeType]::Comment) { continue }
                    $firstText += $node.Value
                }
                # str(element.text): an element with no text gives the string None.
                $symbols[$child.LocalName] = if ($firstText.Length -eq 0) { 'None' } else { $firstText }
            }
        }
        $script:localeEntries[$stem] = $symbols
    }
}

$commonZip = [System.IO.Compression.ZipFile]::OpenRead($commonPath)
$exemplarsZip = [System.IO.Compression.ZipFile]::OpenRead($exemplarsPath)
try {
    Add-LocaleFiles $commonZip { param($stem) $true }
    Add-LocaleFiles $exemplarsZip { param($stem) $belowBasic -ccontains $stem }
    $supplemental = Read-ZipXml $commonZip.GetEntry('common/supplemental/supplementalData.xml')
    $metadata = Read-ZipXml $commonZip.GetEntry('common/supplemental/supplementalMetadata.xml')
    $likely = Read-ZipXml $commonZip.GetEntry('common/supplemental/likelySubtags.xml')
} finally {
    $commonZip.Dispose()
    $exemplarsZip.Dispose()
}

# parse_global: aliases, likely subtags and parent exceptions, in document order (a later entry wins).
function New-OrderedTable { return [ordered]@{} }
$languageAliases = New-OrderedTable
foreach ($alias in $metadata.SelectNodes('//alias/languageAlias')) {
    if ($alias.GetAttribute('type').Contains('_')) { continue }
    $languageAliases[$alias.GetAttribute('type')] = $alias.GetAttribute('replacement')
}
$territoryAliases = New-OrderedTable
foreach ($alias in $metadata.SelectNodes('//alias/territoryAlias')) {
    $territoryAliases[$alias.GetAttribute('type')] = @($alias.GetAttribute('replacement') -split '\s+' | Where-Object { $_ })[0]
}
$scriptAliases = New-OrderedTable
foreach ($alias in $metadata.SelectNodes('//alias/scriptAlias')) { $scriptAliases[$alias.GetAttribute('type')] = $alias.GetAttribute('replacement') }
$variantAliases = New-OrderedTable
foreach ($alias in $metadata.SelectNodes('//alias/variantAlias')) {
    if ($alias.GetAttribute('replacement')) { $variantAliases[$alias.GetAttribute('type')] = $alias.GetAttribute('replacement') }
}
$likelySubtags = New-OrderedTable
foreach ($subtag in $likely.SelectNodes('//likelySubtags/likelySubtag')) { $likelySubtags[$subtag.GetAttribute('from')] = $subtag.GetAttribute('to') }
$parentExceptions = New-OrderedTable
foreach ($block in $supplemental.SelectNodes('//parentLocales')) {
    if ($block.GetAttribute('component')) { continue }
    foreach ($paternity in $block.SelectNodes('parentLocale')) {
        $parent = $paternity.GetAttribute('parent')
        if ($parent -eq 'root') { continue }
        foreach ($child in ($paternity.GetAttribute('locales') -split '\s+' | Where-Object { $_ })) { $parentExceptions[$child] = $parent }
    }
}

function ConvertTo-Pairs([System.Collections.IDictionary]$Table) {
    $pairs = New-Object System.Collections.Generic.List[string]
    foreach ($key in $Table.Keys) {
        if ("$key$($Table[$key])" -match '[\s>]') { throw "Unexpected character in '$key' -> '$($Table[$key])'." }
        $pairs.Add("$key>$($Table[$key])")
    }
    return , $pairs
}

$output = New-Object System.Text.StringBuilder
[void]$output.Append(@"
// Generated by Update-BabelCldrData.ps1 from Unicode CLDR 49 (cldr-common-49.zip and the below-Basic
// locales of cldr-exemplars-delta-49.zip), as Babel 2.19.0's scripts/import_cldr.py reads it. Do not edit.
// Copyright (c) 2001-2026 Unicode, Inc., under the Unicode License v3 (see README.md in this folder).
namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>The CLDR 49 data Babel 2.19.0 imports and <c>Locale.parse</c> and <c>number_symbols</c> read (ADR-0162).</summary>
internal static class BabelCldrData
{
    /// <summary>
    /// Every <c>locale-data/*.dat</c> file Babel writes, <c>root</c> included, with the <c>latn</c> group and
    /// decimal symbols its own XML file gives (<c>parse_number_symbols</c>: no <c>draft</c>, no <c>alt</c>), or
    /// <see langword="null"/> where it gives none and inherits.
    /// </summary>
    internal static readonly (string Name, string? Group, string? Decimal)[] LocaleFiles =
    [

"@)
foreach ($stem in ($localeEntries.Keys | Sort-Object { $_ } -Culture ([System.Globalization.CultureInfo]::InvariantCulture))) {
    $symbols = $localeEntries[$stem]
    [void]$output.Append("        ($(Format-CSharpString $stem), $(Format-CSharpString $symbols['group']), $(Format-CSharpString $symbols['decimal'])),`n")
}
[void]$output.Append("    ];`n`n")
[void]$output.Append((Format-Table 'ParentExceptions' '<c>parent_exceptions</c>: <c>child&gt;parent</c> from <c>supplementalData.xml</c>''s unqualified <c>parentLocales</c>, <c>root</c> left out.' (ConvertTo-Pairs $parentExceptions)))
[void]$output.Append("`n")
[void]$output.Append((Format-Table 'LanguageAliases' '<c>language_aliases</c>: <c>type&gt;replacement</c> from <c>supplementalMetadata.xml</c>, types holding <c>_</c> left out.' (ConvertTo-Pairs $languageAliases)))
[void]$output.Append("`n")
[void]$output.Append((Format-Table 'TerritoryAliases' '<c>territory_aliases</c>: <c>type&gt;first replacement</c> from <c>supplementalMetadata.xml</c>.' (ConvertTo-Pairs $territoryAliases)))
[void]$output.Append("`n")
[void]$output.Append((Format-Table 'ScriptAliases' '<c>script_aliases</c>: <c>type&gt;replacement</c> from <c>supplementalMetadata.xml</c>.' (ConvertTo-Pairs $scriptAliases)))
[void]$output.Append("`n")
[void]$output.Append((Format-Table 'VariantAliases' '<c>variant_aliases</c>: <c>type&gt;replacement</c> from <c>supplementalMetadata.xml</c>.' (ConvertTo-Pairs $variantAliases)))
[void]$output.Append("`n")
[void]$output.Append((Format-Table 'LikelySubtags' '<c>likely_subtags</c>: <c>from&gt;to</c> from <c>likelySubtags.xml</c>.' (ConvertTo-Pairs $likelySubtags)))
[void]$output.Append("}`n")

$destination = Join-Path $PSScriptRoot 'BabelCldrData.cs'
[System.IO.File]::WriteAllText($destination, $output.ToString().Replace("`r`n", "`n"), (New-Object System.Text.UTF8Encoding $false))
Write-Output "Wrote $destination ($($localeEntries.Count) locale files, $($likelySubtags.Count) likely subtags)."
