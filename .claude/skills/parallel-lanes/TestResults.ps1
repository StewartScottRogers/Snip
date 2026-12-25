# Runs the fast tests of chosen test projects and says which of them gave no passed result. Dot-sourced by Integrate-Task.ps1 and
# Test-Affected.ps1 at their start, so a rebase that replaces this file while they run changes nothing for them.
# The results come from the .trx file of each project: projects run side by side, and the console can print two results on one line.

function Invoke-FastTests {
    # -Projects are full paths of .csproj files that are built already. Returns
    #   Code     the exit code of dotnet test
    #   Passed   the names of the projects in which a test passed and none failed
    #   NoTests  those with no test to run here: every test is skipped on this platform, or the source holds none
    #   Missing  every other one: a test failed, the test host ended early, or tests exist and none was run
    param([string[]]$Projects, [string]$Solution, [string]$Log, [string]$Results)
    $lines = @('<Solution>') + @($Projects | ForEach-Object { "<Project Path=`"$_`" />" }) + '</Solution>'
    [IO.File]::WriteAllLines($Solution, $lines)
    # Each run has a folder of its own, so a result left by an earlier one is never read.
    Get-ChildItem -LiteralPath $Results -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue }
    $run = Join-Path $Results "$([DateTime]::UtcNow.Ticks)"
    dotnet test $Solution --no-build --filter 'TestCategory!=Integration' --blame-hang-timeout 10m --logger trx --results-directory $run -nologo *> $Log
    $code = $LASTEXITCODE
    $passed = @(); $skipped = @()
    foreach ($file in @(Get-ChildItem -LiteralPath $run -Recurse -Filter *.trx -ErrorAction SilentlyContinue)) {
        $result = $null
        $result = ([xml][IO.File]::ReadAllText($file.FullName)).TestRun
        $tests = @($result.TestDefinitions.UnitTest)
        # A run without a test does not name its project; it is looked for below.
        if ($result.ResultSummary.outcome -ne 'Completed' -or -not $tests.Count -or -not $tests[0].storage) { continue }
        $counts = $result.ResultSummary.Counters; $name = [IO.Path]::GetFileNameWithoutExtension($tests[0].storage)
        if ([int]$counts.failed) { continue }
        if ([int]$counts.passed) { $passed += $name } elseif (-not [int]$counts.executed) { $skipped += $name }
    }
    $answer = [pscustomobject]@{ Code = $code; Passed = @(); NoTests = @(); Missing = @() }
    foreach ($project in $Projects) {
        $name = [IO.Path]::GetFileNameWithoutExtension($project)
        if ($name -in $passed) { $answer.Passed += $name; continue }
        if ($name -in $skipped) { $answer.NoTests += $name; continue }
        $source = Get-ChildItem -LiteralPath (Split-Path $project) -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
        if ($source | Select-String -Pattern 'TestMethod' -List) { $answer.Missing += $name } else { $answer.NoTests += $name }
    }
    $answer
}
