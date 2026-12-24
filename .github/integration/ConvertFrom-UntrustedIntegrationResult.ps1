<#
.SYNOPSIS
    Checks the result a test job uploaded and writes a new result file that is safe to publish.

.DESCRIPTION
    The test job runs downloaded programs, so its artifact is untrusted (ADR-0347). It must be a
    zip file of at most 1 MiB that holds only integration.json, itself at most 1 MiB, with exactly
    the fields Write-IntegrationTestSummary.ps1 writes, each of its type and in its range, for this
    platform, commit and run. The zip file is read in memory and never unpacked.

    -JsonPath gets a new file: platform, commit and run URL are this job's own values, and the
    names of failed tests, the only free text, are written with HTML's special characters escaped.
    Anything unexpected throws before that file is written. A message never quotes the artifact, so
    it cannot put a workflow command in the log.
#>
param(
    [Parameter(Mandatory)] [string] $ArtifactZip,
    [Parameter(Mandatory)] [ValidateSet('Windows', 'Linux', 'macOS')] [string] $Platform,
    [Parameter(Mandatory)] [string] $JsonPath,
    [string] $Commit = $env:GITHUB_SHA,
    [string] $RunUrl = "$env:GITHUB_SERVER_URL/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID"
)
$ErrorActionPreference = 'Stop'
$maximumBytes = 1MB
$maximumCount = 1000000
$maximumNameLength = 4096

function Read-ResultStream {
    if ((Get-Item -LiteralPath $ArtifactZip).Length -gt $maximumBytes) { throw 'the artifact is too large' }
    try { $zip = [System.IO.Compression.ZipFile]::OpenRead((Convert-Path -LiteralPath $ArtifactZip)) }
    catch { throw 'the artifact is not a zip file' }
    try {
        if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne 'integration.json') { throw 'the artifact does not hold integration.json alone' }
        # Counts the bytes as they come: the length the zip file states is untrusted too.
        $buffer = [byte[]]::new($maximumBytes + 1)
        try {
            $stream = $zip.Entries[0].Open()
            $length = $stream.ReadAtLeast($buffer, $buffer.Length, $false)
        }
        catch { throw 'integration.json cannot be unpacked' }
        if ($length -gt $maximumBytes) { throw 'integration.json is too large' }
        return [System.IO.MemoryStream]::new($buffer, 0, $length)
    }
    finally { $zip.Dispose() }
}

function Get-Text([string] $name) {
    if ($fields[$name].ValueKind -ne 'String') { throw "$name is not a string" }
    try { return $fields[$name].GetString() } catch { throw "$name is not valid text" }
}

function Get-Count([string] $name) {
    [int] $count = 0
    if ($fields[$name].ValueKind -ne 'Number' -or -not $fields[$name].TryGetInt32([ref] $count)) { throw "$name is not a whole number" }
    if ($count -lt 0 -or $count -gt $maximumCount) { throw "$name is out of range" }
    return $count
}

$json = Read-ResultStream
try { $document = [System.Text.Json.JsonDocument]::Parse($json) }
catch { throw 'integration.json is not JSON' }
if ($document.RootElement.ValueKind -ne 'Object') { throw 'integration.json is not a JSON object' }

$expected = 'platform', 'commit', 'runUrl', 'measuredAt', 'resultFiles', 'projects', 'passed', 'failed', 'notRun', 'failedTests'
$fields = [System.Collections.Generic.Dictionary[string, System.Text.Json.JsonElement]]::new([StringComparer]::Ordinal)
foreach ($property in $document.RootElement.EnumerateObject()) {
    try { $name = $property.Name } catch { throw 'a field name is not valid text' }
    if ($expected -cnotcontains $name) { throw 'there is a field that is not expected' }
    if (-not $fields.TryAdd($name, $property.Value)) { throw "$name is there twice" }
}
foreach ($name in $expected) { if (-not $fields.ContainsKey($name)) { throw "$name is missing" } }

if ((Get-Text 'platform') -cne $Platform) { throw 'platform is not this platform' }
if ((Get-Text 'commit') -cne $Commit) { throw 'commit is not this commit' }
if ((Get-Text 'runUrl') -cne $RunUrl) { throw 'runUrl is not this run' }

$format = "yyyy-MM-dd'T'HH:mm:ss'Z'"
$invariant = [cultureinfo]::InvariantCulture
$measuredAt = [DateTime]::MinValue
if (-not [DateTime]::TryParseExact((Get-Text 'measuredAt'), $format, $invariant, 'AssumeUniversal, AdjustToUniversal', [ref] $measuredAt)) { throw 'measuredAt is not a UTC time' }
$now = [DateTime]::UtcNow
if ($measuredAt -lt $now.AddDays(-5) -or $measuredAt -gt $now.AddMinutes(10)) { throw 'measuredAt is out of range' }

if ($fields['failedTests'].ValueKind -ne 'Array') { throw 'failedTests is not an array' }
$failedTests = [System.Collections.Generic.List[string]]::new()
foreach ($element in $fields['failedTests'].EnumerateArray()) {
    if ($element.ValueKind -ne 'String') { throw 'failedTests holds something that is not a string' }
    try { $test = $element.GetString() } catch { throw 'failedTests holds text that is not valid' }
    if ($test.Length -gt $maximumNameLength) { throw 'failedTests holds a name that is too long' }
    $failedTests.Add($test)
}

$result = [ordered]@{
    platform    = $Platform
    commit      = $Commit
    runUrl      = $RunUrl
    measuredAt  = $measuredAt.ToString($format, $invariant)
    resultFiles = Get-Count 'resultFiles'
    projects    = Get-Count 'projects'
    passed      = Get-Count 'passed'
    failed      = Get-Count 'failed'
    notRun      = Get-Count 'notRun'
    failedTests = $failedTests.ToArray()
}
if ($result.failed -ne $failedTests.Count) { throw 'failed is not the number of failedTests' }
if ($result.projects -gt $result.resultFiles) { throw 'there are more projects than result files' }

$result | ConvertTo-Json -Depth 3 -EscapeHandling EscapeHtml | Set-Content -LiteralPath $JsonPath -Encoding utf8
"The $Platform results have the expected form."
