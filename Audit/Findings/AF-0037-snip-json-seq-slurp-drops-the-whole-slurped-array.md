---
id: AF-0037
title: snip json --seq --slurp drops the whole slurped array after a parse error that jq ignores
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:json:--seq--slurp:exit-code
reproduction: none
task: BL-1102
tasks: BL-1102
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0037 - snip json --seq --slurp drops the whole slurped array after a parse error that jq ignores

## Summary

High finding from the conformance auditor at `Original/Jq/Snip.Jq.Json.UnitLibrary/Reading/JqInputReader.cs:66`: snip json --seq --slurp drops the whole slurped array after a parse error that jq ignores.

## Evidence

Location: `Original/Jq/Snip.Jq.Json.UnitLibrary/Reading/JqInputReader.cs:66`

Against jq 1.8.2 (jq-1.8.2), seed 944197 case X147 (--slurp --seq --raw-output0 .a d.json), reduced to -s --seq. Under --seq a parse error is only a warning, and jq then runs the program on the array slurped so far. Slurp() returns the error instead of the array and has already set slurpTaken, so the program never runs. With .a jq exits 5 (Cannot index array with string) and snip exits 0. With . on a plain JSON file jq prints [] and snip prints nothing; with RS + '1', LF, RS + '2', LF jq prints [2] and snip prints nothing. Input without a parse error matches. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); '{}' | Out-File -Encoding ascii $f; & $b\jq.exe -s --seq .a $f; "exit $LASTEXITCODE"; & $s json -s --seq .a $f; "exit $LASTEXITCODE"
```

- Expected: The 'ignoring parse error' warning, then jq: error ... Cannot index array with string ("a"), exit 5, from both.
- Actual: snip prints only the warning and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
