<#
.SYNOPSIS
    Reads the TRX files an Integration test run wrote and writes one platform's result:
    a JSON file for the README badge and, on a runner, a Markdown job summary.

.DESCRIPTION
    Counts every test result in every *.trx file under -ResultsDirectory as passed, failed
    or not run, and names each failed test with its project. The JSON goes to -JsonPath;
    when GITHUB_STEP_SUMMARY is set the same result is appended to it as Markdown. The output
    has one line of counts per project, the upstreams the differential tests compared Snip with
    (from the SNIP_UPSTREAM_* variables), and the name of every test that passed, which
    "dotnet test" leaves out. Exits 0
    whatever the tests did: whether a failure fails CI is the workflow's decision
    (INTEGRATION_FAILURES_FAIL_THE_RUN in .github/workflows/integration.yml), not this
    script's.

.EXAMPLE
    ./Write-IntegrationTestSummary.ps1 -ResultsDirectory TestResults -Platform Linux -JsonPath linux.json
#>
param(
    [Parameter(Mandatory)] [string] $ResultsDirectory,
    [Parameter(Mandatory)] [string] $Platform,
    [Parameter(Mandatory)] [string] $JsonPath,
    [string] $Commit = $env:GITHUB_SHA,
    [string] $RunUrl = $(if ($env:GITHUB_RUN_ID) { "$env:GITHUB_SERVER_URL/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID" } else { '' })
)
$ErrorActionPreference = 'Stop'

$passed = 0
$failed = 0
$notRun = 0
$failedTests = [System.Collections.Generic.List[string]]::new()
$projectsWithTests = 0
$projectLines = [System.Collections.Generic.List[string]]::new()
$passedTests = [System.Collections.Generic.List[string]]::new()
$trxFiles = @(if (Test-Path $ResultsDirectory) { Get-ChildItem $ResultsDirectory -Recurse -Filter '*.trx' })
foreach ($trx in $trxFiles) {
    [xml] $document = Get-Content -LiteralPath $trx.FullName -Raw
    $project = [System.IO.Path]::GetFileNameWithoutExtension(($document.TestRun.TestDefinitions.UnitTest | Select-Object -First 1).storage)
    $results = @($document.TestRun.Results.UnitTestResult | Where-Object { $_ })
    if ($results.Count -gt 0) { $projectsWithTests++ }
    $before = @($passed, $failed, $notRun)
    foreach ($result in $results) {
        switch ($result.outcome) {
            'Passed' { $passed++; $passedTests.Add("$project`: $($result.testName -replace '[\x00-\x1f]', ' ')") }
            'Failed' { $failed++; $failedTests.Add("$project`: $($result.testName)") }
            default { $notRun++ }
        }
    }
    if ($results.Count -gt 0) {
        $projectLines.Add("  ${project}: $($passed - $before[0]) passed, $($failed - $before[1]) failed, $($notRun - $before[2]) not run")
    }
}

$summary = [ordered]@{
    platform    = $Platform
    commit      = $Commit
    runUrl      = $RunUrl
    measuredAt  = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    resultFiles = $trxFiles.Count
    projects    = $projectsWithTests
    passed      = $passed
    failed      = $failed
    notRun      = $notRun
    failedTests = @($failedTests)
}
$summary | ConvertTo-Json -Depth 3 | Set-Content -Path $JsonPath -Encoding utf8

if ($env:GITHUB_STEP_SUMMARY) {
    $lines = @("### Integration tests on $Platform", '',
        "$passed passed, $failed failed, $notRun not run, across the $projectsWithTests test projects that have Integration tests.")
    if ($trxFiles.Count -eq 0) { $lines += '', 'No results: the run wrote no TRX file, so it did not get as far as running tests.' }
    if ($failed -gt 0) { $lines += '', 'Failed:', ''; $lines += $failedTests | ForEach-Object { "- ``$_``" } }
    if ($env:INTEGRATION_FAILURES_FAIL_THE_RUN -ne 'true') { $lines += '', '*These results do not fail the run (INTEGRATION_FAILURES_FAIL_THE_RUN is not true).*' }
    $lines | Add-Content -Path $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
$upstreams = @(Get-ChildItem env:SNIP_UPSTREAM_* | ForEach-Object { "$($_.Name)=$($_.Value)" })
"::group::The $passed tests that passed"
$passedTests | Sort-Object | ForEach-Object { "  passed $_" }
'::endgroup::'
"Upstreams the differential tests compared Snip with: $(if ($upstreams) { $upstreams -join ', ' } else { 'none' })"
$projectLines | Sort-Object
"Integration tests on ${Platform}: $passed passed, $failed failed, $notRun not run."
$failedTests | ForEach-Object { "  FAILED $_" }
exit 0
