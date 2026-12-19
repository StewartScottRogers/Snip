<#
.SYNOPSIS
  Fails unless every test of release.yml's gate passed: an Inconclusive, skipped, not executed or
  missing test is a failure, never a pass (ADR-0122, BL-270).

.DESCRIPTION
  Run by release.yml's gate job on the .trx files `dotnet test --logger trx` wrote for
  Snip.Api.AotConsumer.IntegrationTests and Snip.Api.Debugging.IntegrationTests. Those tests call
  Assert.Inconclusive when the machine lacks the Native AOT toolchain or cannot restore the
  ILCompiler pack, and `dotnet test` exits 0 for an Inconclusive test (measured with MSTest 4.5.2
  and SDK 10.0.405: it is reported Skipped and written to the .trx as outcome NotExecuted), so its
  exit code alone would let a release through that checked nothing. This script reads every UnitTestResult in
  every .trx under -ResultsDirectory and requires:

    - at least one .trx file;
    - every result's outcome is Passed (Inconclusive, NotExecuted, Failed, Timeout, Aborted and
      every other outcome is a failure);
    - each test named in -RequiredTest has at least one result, so a renamed, deleted or
      filtered-out gate test fails the gate instead of vanishing from it.

  A result matches a required name when its testName is the name, or ends with "." and the name,
  or starts with the name and " (" (a data row). Every failure is a line starting FAIL; the exit
  code is then 1. Otherwise one ok line and exit code 0.

.PARAMETER ResultsDirectory
  The folder (searched recursively) holding the .trx files.

.PARAMETER RequiredTest
  The tests that must each have passed. The default is the twelve tests release.yml's gate
  comment maps the requirement-8 checks to.

.PARAMETER SelfTest
  Writes sample .trx files in a temporary folder and checks the verdicts: all passed, one
  Inconclusive, one NotExecuted, one Failed, a required test missing, a non-gate test failing,
  a required test passed once and Inconclusive once, a data-row result, a fully qualified name,
  required tests spread over two files, and no .trx at all.

.EXAMPLE
  ./.github/release/Test-GateResults.ps1 -ResultsDirectory "$RUNNER_TEMP/gate-results"

.EXAMPLE
  powershell -NoProfile -File .github/release/Test-GateResults.ps1 -SelfTest
#>
[CmdletBinding()]
param(
    [string]$ResultsDirectory,
    [string[]]$RequiredTest = @(
        # Snip.Api.AotConsumer.IntegrationTests (BL-267, BL-268)
        'Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings',
        'Published_Binary_Runs_And_Finds_Files',
        'Published_Output_Is_Native',
        'Native_Symbols_Sit_Beside_The_Binary',
        'Native_Symbols_Match_The_Binary',
        'Symbol_Table_Exposes_A_Sized_Function_In_An_Executable_Section',
        'Debug_Info_Is_Not_Disabled_By_Aot',
        # Snip.Api.Debugging.IntegrationTests (BL-269)
        'Snupkg_Exists_And_Pdb_Id_Matches_Every_Assembly',
        'Source_Link_Maps_Documents_To_The_Repository',
        'Build_Is_Deterministic_And_Has_Repository_Metadata',
        'Managed_Disassembly_Is_Available',
        'Consumer_Builds_And_Runs'
    ),
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'

function Read-TrxResults([string]$Path) {
    # Every UnitTestResult in one .trx as { Name; Outcome }.
    [xml]$trx = [System.IO.File]::ReadAllText($Path)
    $results = @()
    foreach ($node in $trx.SelectNodes("//*[local-name()='UnitTestResult']")) {
        $results += [pscustomobject]@{ Name = [string]$node.GetAttribute('testName'); Outcome = [string]$node.GetAttribute('outcome') }
    }
    return $results
}

function Test-NameMatches([string]$TestName, [string]$Required) {
    return $TestName -ceq $Required -or $TestName.EndsWith(".$Required", [System.StringComparison]::Ordinal) -or
        $TestName.StartsWith("$Required (", [System.StringComparison]::Ordinal)
}

function Test-GateResults([string]$Directory, [string[]]$Required) {
    # Output lines: FAIL lines, or one ok line.
    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return @("FAIL $Directory is not a folder: no test results") }
    $files = @(Get-ChildItem -LiteralPath $Directory -Filter '*.trx' -File -Recurse)
    if ($files.Count -eq 0) { return @("FAIL no .trx file under ${Directory}: the gate's tests did not report") }
    $results = @()
    foreach ($file in $files) { $results += @(Read-TrxResults $file.FullName) }
    $lines = @()
    foreach ($result in $results) {
        if ($result.Outcome -cne 'Passed') { $lines += "FAIL $($result.Name) ended $($result.Outcome), not Passed: the gate needs every test to pass" }
    }
    foreach ($name in $Required) {
        if (-not ($results | Where-Object { Test-NameMatches $_.Name $name })) { $lines += "FAIL $name has no result: the gate test did not run" }
    }
    if ($lines.Count -gt 0) { return $lines }
    return @("ok   $($results.Count) tests passed in $($files.Count) .trx files, including all $($Required.Count) gate tests")
}

# ---------------------------------------------------------------------------------------------
# Self-test: sample .trx files.

function Write-SampleTrx([string]$Path, [object[]]$Results) {
    # $Results: @(name, outcome) pairs, written in the shape `dotnet test --logger trx` writes.
    $rows = foreach ($r in $Results) {
        $name = [System.Security.SecurityElement]::Escape($r[0])
        "    <UnitTestResult executionId=`"$([guid]::NewGuid())`" testId=`"$([guid]::NewGuid())`" testName=`"$name`" computerName=`"runner`" duration=`"00:00:01`" outcome=`"$($r[1])`" testListId=`"8c84fa94-04c1-424b-9868-57a2d4851a1d`" />"
    }
    $text = @(
        '<?xml version="1.0" encoding="utf-8"?>',
        '<TestRun id="00000000-0000-0000-0000-000000000000" name="sample" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">',
        '  <Results>'
    ) + @($rows) + @('  </Results>', '</TestRun>')
    New-Item -ItemType Directory -Path (Split-Path -Parent $Path) -Force | Out-Null
    [System.IO.File]::WriteAllText($Path, ($text -join "`n"))
}

function Invoke-SelfTest {
    $required = @('Alpha_Test', 'Beta_Test', 'Gamma_Test')
    $allPassed = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Passed'), @('Gamma_Test', 'Passed'), @('Fixture_Test', 'Passed'))
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ('Test-GateResults-' + [guid]::NewGuid().ToString('N'))
    $cases = @(
        @{ Name = 'every test passed'; Fail = @(); Files = @{ 'a.trx' = $allPassed } },
        @{ Name = 'a gate test Inconclusive'; Fail = @('Beta_Test ended Inconclusive'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Inconclusive'), @('Gamma_Test', 'Passed')) } },
        @{ Name = 'a gate test NotExecuted'; Fail = @('Gamma_Test ended NotExecuted'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Passed'), @('Gamma_Test', 'NotExecuted')) } },
        @{ Name = 'a gate test Failed'; Fail = @('Alpha_Test ended Failed'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Failed'), @('Beta_Test', 'Passed'), @('Gamma_Test', 'Passed')) } },
        @{ Name = 'a gate test missing'; Fail = @('Gamma_Test has no result'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Passed')) } },
        @{ Name = 'a fixture test failed'; Fail = @('Fixture_Test ended Failed'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Passed'), @('Gamma_Test', 'Passed'), @('Fixture_Test', 'Failed')) } },
        @{ Name = 'passed once and Inconclusive once'; Fail = @('Alpha_Test ended Inconclusive'); Files = @{ 'a.trx' = $allPassed; 'b.trx' = @(,@('Alpha_Test', 'Inconclusive')) } },
        @{ Name = 'data row and fully qualified names'; Fail = @(); Files = @{ 'a.trx' = @(@('Alpha_Test (x,True)', 'Passed'), @('Snip.Api.Tests.Beta_Test', 'Passed'), @('Gamma_Test', 'Passed')) } },
        @{ Name = 'a name that only starts like a gate test'; Fail = @('Gamma_Test has no result'); Files = @{ 'a.trx' = @(@('Alpha_Test', 'Passed'), @('Beta_Test', 'Passed'), @('Gamma_Test_Other', 'Passed')) } },
        @{ Name = 'gate tests over two files in subfolders'; Fail = @(); Files = @{ 'one/a.trx' = @(,@('Alpha_Test', 'Passed')); 'two/b.trx' = @(@('Beta_Test', 'Passed'), @('Gamma_Test', 'Passed')) } },
        @{ Name = 'no .trx file'; Fail = @('no .trx file under'); Files = @{} }
    )
    $failed = 0
    try {
        foreach ($case in $cases) {
            $dir = Join-Path $root ($case.Name -replace '[^\w]+', '-')
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
            foreach ($file in $case.Files.Keys) { Write-SampleTrx (Join-Path $dir $file) $case.Files[$file] }
            $lines = @(Test-GateResults $dir $required)
            $fails = @($lines | Where-Object { $_.StartsWith('FAIL') })
            $passed = $fails.Count -eq $case.Fail.Count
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

if (-not $ResultsDirectory) { Write-Host 'FAIL give -ResultsDirectory (or -SelfTest)'; exit 1 }
$result = @(Test-GateResults $ResultsDirectory $RequiredTest)
$result | ForEach-Object { Write-Host $_ }
if (@($result | Where-Object { $_.StartsWith('FAIL') }).Count -gt 0) { exit 1 }
exit 0
