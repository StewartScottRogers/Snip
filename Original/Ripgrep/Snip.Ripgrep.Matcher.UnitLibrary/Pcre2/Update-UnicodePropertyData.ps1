<#
.SYNOPSIS
    Regenerates UnicodePropertyData.cs from the Unicode Character Database (ADR-0034).

.DESCRIPTION
    Downloads, over HTTPS, the data files of the Unicode version that PCRE2 10.45 has, which the pinned ripgrep matches
    with, checks them against the SHA-256 sums below, and writes the code points of each script, script extension,
    bidirectional class and binary property that PCRE2 names. The files are under the Unicode License V3, which
    THIRD-PARTY-NOTICES.txt carries. Surrogates are left out: no text holds them.

.PARAMETER WorkDirectory
    Where the files are downloaded; created if missing.

.EXAMPLE
    powershell -NoProfile -File Update-UnicodePropertyData.ps1
#>
[CmdletBinding()]
param(
    [string]$WorkDirectory = (Join-Path ([System.IO.Path]::GetTempPath()) 'snip-ucd-16.0.0')
)

$ErrorActionPreference = 'Stop'
$Version = '16.0.0'
$Sums = @{
    'PropertyAliases.txt'                  = '33a9f2266ad6b8e8de05c0ea3dfac411ac62cf8839ff1c94057471e4c5f6a2b3'
    'PropertyValueAliases.txt'             = '440fd3e5460b9bfe31da67b6f923992e1989d31fe2ed91e091c4b8f8e2620bf9'
    'Scripts.txt'                          = '9e88f0a677df47311106340be8ede2ecdacd9c1c931831218d2be6d5508e0039'
    'ScriptExtensions.txt'                 = '049117ce26b9769fe2749b06eef51a50a89faef4a97764dd2d81daa715980700'
    'PropList.txt'                         = '53d614508e2a0b2305a8aa21cd60d993de9326cdf65993660dfcce4503548583'
    'DerivedCoreProperties.txt'            = '39d35161f2954497f69e08bdb9e701493f476a3d30222de20028feda36c1dabd'
    'extracted/DerivedBidiClass.txt'       = '71ed943a49c58568d8d92e80ecc2ba2f06e62aee9c8ebb0e6e8bd2c3ed8b180e'
    'BidiMirroring.txt'                    = 'd7afdadd1bbd66f5a663ac0e8f7958f18fd9491fc0bc59ec5877cb82db71db7d'
    'emoji/emoji-data.txt'                 = 'f1365a5173eee18e1f98b240cdc492e84a25f1ce7e0c9d1094eb29c41a22696a'
}

# The binary properties PCRE2 10.45 knows, by their long names.
$BinaryProperties = -split @'
Alphabetic Bidi_Control Bidi_Mirrored Case_Ignorable Cased Changes_When_Casefolded Changes_When_Casemapped
Changes_When_Lowercased Changes_When_Titlecased Changes_When_Uppercased Dash Default_Ignorable_Code_Point Deprecated
Diacritic Emoji Emoji_Component Emoji_Modifier Emoji_Modifier_Base Emoji_Presentation Extended_Pictographic Extender
Grapheme_Base Grapheme_Extend Grapheme_Link ID_Compat_Math_Continue ID_Compat_Math_Start ID_Continue ID_Start
IDS_Binary_Operator IDS_Trinary_Operator IDS_Unary_Operator Ideographic InCB Join_Control Logical_Order_Exception
Lowercase Math Modifier_Combining_Mark Noncharacter_Code_Point Pattern_Syntax Pattern_White_Space
Prepended_Concatenation_Mark Quotation_Mark Radical Regional_Indicator Sentence_Terminal Soft_Dotted
Terminal_Punctuation Unified_Ideograph Uppercase Variation_Selector White_Space XID_Continue XID_Start
'@

function Read-VerifiedLine([string]$Name) {
    $path = Join-Path $WorkDirectory (Split-Path $Name -Leaf)
    if (-not (Test-Path $path)) {
        Invoke-WebRequest -Uri "https://www.unicode.org/Public/$Version/ucd/$Name" -OutFile $path -UseBasicParsing
    }
    $hash = (Get-FileHash -Algorithm SHA256 -Path $path).Hash.ToLowerInvariant()
    if ($hash -ne $Sums[$Name]) { throw "Checksum mismatch for ${Name}: $hash" }
    return [System.IO.File]::ReadAllLines($path)
}

# The data lines of a file as first code point, last code point and the fields after them.
function Read-Record([string]$Name) {
    foreach ($line in Read-VerifiedLine $Name) {
        $data = ($line -split '#')[0]
        if ($data -notmatch '^\s*([0-9A-F]{4,6})(?:\.\.([0-9A-F]{4,6}))?\s*;(.*)$') { continue }
        $first = [Convert]::ToInt32($Matches[1], 16)
        $last = if ($Matches[2]) { [Convert]::ToInt32($Matches[2], 16) } else { $first }
        [pscustomobject]@{ First = $first; Last = $last; Value = ($Matches[3] -split ';')[0].Trim() }
    }
}

# A name as snip looks it up: in lowercase, without underscores.
function ConvertTo-LookupName([string]$Name) { return $Name.ToLowerInvariant().Replace('_', '') }

# The values of one byte for every code point, as ranges of those that have the value, without surrogates.
function Get-RangeOfValue([byte[]]$Values) {
    $ranges = @{}
    $start = 0
    for ($next = 1; $next -le 0x110000; $next++) {
        if ($next -ne 0x110000 -and $next -ne 0xD800 -and $next -ne 0xE000 -and $Values[$next] -eq $Values[$start]) { continue }
        if ($start -ne 0xD800) {
            $value = [int]$Values[$start]
            if (-not $ranges.ContainsKey($value)) { $ranges[$value] = New-Object 'System.Collections.Generic.List[int]' }
            $ranges[$value].Add($start)
            $ranges[$value].Add($next - 1)
        }
        $start = $next
    }
    return $ranges
}

# The union of ranges, which may overlap and come in any order.
function Join-Range([System.Collections.Generic.List[int]]$Ranges) {
    $pairs = New-Object 'System.Collections.Generic.List[long]'
    for ($index = 0; $index -lt $Ranges.Count; $index += 2) { $pairs.Add([long]$Ranges[$index] * 0x200000 + $Ranges[$index + 1]) }
    $pairs.Sort()
    $joined = New-Object 'System.Collections.Generic.List[int]'
    foreach ($pair in $pairs) {
        $first = [int]($pair -shr 21)
        $last = [int]($pair -band 0x1FFFFF)
        if ($joined.Count -gt 0 -and $first -le $joined[$joined.Count - 1] + 1) {
            $joined[$joined.Count - 1] = [Math]::Max($joined[$joined.Count - 1], $last)
        }
        else {
            $joined.Add($first)
            $joined.Add($last)
        }
    }
    return , $joined
}

$bounds = New-Object 'System.Collections.Generic.List[int]'
$entries = New-Object 'System.Collections.Generic.List[string]'

function Add-Set([string]$Kind, [string[]]$Names, [System.Collections.Generic.List[int]]$Ranges) {
    $unique = @($Names | ForEach-Object { ConvertTo-LookupName $_ } | Select-Object -Unique)
    $entries.Add(('        (UnicodePropertyKind.{0}, "{1}", {2}, {3}),' -f $Kind, ($unique -join ' '), $bounds.Count, $Ranges.Count))
    $bounds.AddRange($Ranges)
}

[void](New-Item -ItemType Directory -Force -Path $WorkDirectory)

# The names of the values of the script and bidirectional class properties.
$scripts = New-Object 'System.Collections.Generic.List[object]'
$bidiClasses = New-Object 'System.Collections.Generic.List[object]'
foreach ($line in Read-VerifiedLine 'PropertyValueAliases.txt') {
    $fields = @((($line -split '#')[0] -split ';') | ForEach-Object { $_.Trim() })
    if ($fields[0] -eq 'sc') { $scripts.Add(@($fields[1..($fields.Count - 1)])) }
    if ($fields[0] -eq 'bc') { $bidiClasses.Add(@($fields[1..($fields.Count - 1)])) }
}

# Scripts, by their long names; what no line names has the script Unknown.
$scriptNumbers = @{}
for ($index = 0; $index -lt $scripts.Count; $index++) {
    foreach ($name in $scripts[$index]) { $scriptNumbers[$name] = $index }
}
$scriptOf = New-Object 'byte[]' 0x110000
for ($code = 0; $code -lt 0x110000; $code++) { $scriptOf[$code] = $scriptNumbers['Unknown'] }
foreach ($record in Read-Record 'Scripts.txt') {
    for ($code = $record.First; $code -le $record.Last; $code++) { $scriptOf[$code] = $scriptNumbers[$record.Value] }
}

# Script extensions: a character listed has those listed, and any other its script alone.
$listed = New-Object 'System.Collections.Generic.List[int]'
$extensions = @{}
foreach ($record in Read-Record 'ScriptExtensions.txt') {
    $listed.Add($record.First)
    $listed.Add($record.Last)
    foreach ($name in -split $record.Value) {
        $number = $scriptNumbers[$name]
        if (-not $extensions.ContainsKey($number)) { $extensions[$number] = New-Object 'System.Collections.Generic.List[int]' }
        $extensions[$number].Add($record.First)
        $extensions[$number].Add($record.Last)
    }
}
# 255 stands for a character that has its extensions listed.
$unlisted = [byte[]]$scriptOf.Clone()
for ($index = 0; $index -lt $listed.Count; $index += 2) {
    for ($code = $listed[$index]; $code -le $listed[$index + 1]; $code++) { $unlisted[$code] = 255 }
}

$byScript = Get-RangeOfValue $scriptOf
$byScriptAlone = Get-RangeOfValue $unlisted
for ($index = 0; $index -lt $scripts.Count; $index++) {
    if (-not $byScript.ContainsKey($index) -and -not $extensions.ContainsKey($index)) { continue }
    $own = New-Object 'System.Collections.Generic.List[int]'
    if ($byScript.ContainsKey($index)) { $own = $byScript[$index] }
    $extended = New-Object 'System.Collections.Generic.List[int]'
    if ($byScriptAlone.ContainsKey($index)) { $extended.AddRange($byScriptAlone[$index]) }
    if ($extensions.ContainsKey($index)) { $extended.AddRange($extensions[$index]) }
    Add-Set 'Script' $scripts[$index] $own
    # PCRE2 takes scx:Common and scx:Inherited for the scripts themselves, as was measured with rg.
    if ($scripts[$index] -contains 'Common' -or $scripts[$index] -contains 'Inherited') { continue }
    Add-Set 'ScriptExtensions' $scripts[$index] (Join-Range $extended)
}

# Bidirectional classes: the @missing lines give the class of what no line names, each over the ones before.
$bidiNumbers = @{}
for ($index = 0; $index -lt $bidiClasses.Count; $index++) {
    foreach ($name in $bidiClasses[$index]) { $bidiNumbers[$name] = $index }
}
$bidiOf = New-Object 'byte[]' 0x110000
foreach ($line in Read-VerifiedLine 'extracted/DerivedBidiClass.txt') {
    if ($line -notmatch '^# @missing: ([0-9A-F]+)\.\.([0-9A-F]+); (\w+)') { continue }
    $number = $bidiNumbers[$Matches[3]]
    $last = [Convert]::ToInt32($Matches[2], 16)
    for ($code = [Convert]::ToInt32($Matches[1], 16); $code -le $last; $code++) { $bidiOf[$code] = $number }
}
foreach ($record in Read-Record 'extracted/DerivedBidiClass.txt') {
    for ($code = $record.First; $code -le $record.Last; $code++) { $bidiOf[$code] = $bidiNumbers[$record.Value] }
}
$byBidiClass = Get-RangeOfValue $bidiOf
for ($index = 0; $index -lt $bidiClasses.Count; $index++) {
    Add-Set 'BidiClass' @($bidiClasses[$index][0]) $byBidiClass[$index]
}

# Binary properties, under every name PropertyAliases.txt gives them.
$aliases = @{}
foreach ($line in Read-VerifiedLine 'PropertyAliases.txt') {
    $fields = @((($line -split '#')[0] -split ';') | ForEach-Object { $_.Trim() })
    foreach ($name in $fields) {
        if ($BinaryProperties -ccontains $name) { $aliases[$name] = $fields }
    }
}
$binary = @{}
$files = 'PropList.txt', 'DerivedCoreProperties.txt', 'emoji/emoji-data.txt'
foreach ($file in $files) {
    foreach ($record in Read-Record $file) {
        if (-not $binary.ContainsKey($record.Value)) { $binary[$record.Value] = New-Object 'System.Collections.Generic.List[int]' }
        $binary[$record.Value].Add($record.First)
        $binary[$record.Value].Add($record.Last)
    }
}
# PCRE2 takes Bidi_Mirrored for the characters that have a mirrored one, which BidiMirroring.txt lists, not for all that
# Unicode says are mirrored: as was measured with rg.
$binary['Bidi_Mirrored'] = New-Object 'System.Collections.Generic.List[int]'
foreach ($record in Read-Record 'BidiMirroring.txt') {
    $binary['Bidi_Mirrored'].Add($record.First)
    $binary['Bidi_Mirrored'].Add($record.Last)
}
foreach ($property in $BinaryProperties) {
    if (-not $binary.ContainsKey($property) -or -not $aliases.ContainsKey($property)) { throw "No data or no names for $property" }
    Add-Set 'Binary' $aliases[$property] (Join-Range $binary[$property])
}

$rows = New-Object System.Text.StringBuilder
for ($index = 0; $index -lt $bounds.Count; $index += 14) {
    $row = $bounds.GetRange($index, [Math]::Min(14, $bounds.Count - $index)) | ForEach-Object { '0x{0:X}' -f $_ }
    [void]$rows.Append('        ' + ($row -join ', ') + ",`n")
}

$source = @"
namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// The code points of the scripts, script extensions, bidirectional classes and binary properties of the Unicode Character
/// Database $Version (Unicode License V3), without surrogates, generated by Update-UnicodePropertyData.ps1. Do not edit by hand.
/// </summary>
internal static class UnicodePropertyData
{
    /// <summary>The sets: their kind, their names in lowercase, and which part of <see cref="Bounds"/> is theirs.</summary>
    public static readonly (UnicodePropertyKind Kind, string Names, int Start, int Count)[] Sets =
    [
$($entries -join "`n")
    ];

    /// <summary>The ranges of all sets: a first and a last code point for each.</summary>
    public static ReadOnlySpan<int> Bounds =>
    [
$($rows.ToString().TrimEnd("`n"))
    ];
}

"@
$target = Join-Path $PSScriptRoot 'UnicodePropertyData.cs'
[System.IO.File]::WriteAllText($target, $source.Replace("`r`n", "`n"), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Wrote $($entries.Count) sets of $($bounds.Count / 2) ranges."
