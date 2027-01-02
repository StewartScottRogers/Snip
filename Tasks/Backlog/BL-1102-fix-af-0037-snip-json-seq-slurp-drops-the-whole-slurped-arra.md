---
id: BL-1102
title: Fix AF-0037: snip json --seq --slurp drops the whole slurped array after a parse error that jq ignores
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Reading/JqInputReader.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1102 — Fix AF-0037: snip json --seq --slurp drops the whole slurped array after a parse error that jq ignores

## Goal

The defect the audit office reported as AF-0037 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0037 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Json.UnitLibrary/Reading/JqInputReader.cs:66`

Location: `Original/Jq/Snip.Jq.Json.UnitLibrary/Reading/JqInputReader.cs:66`

Against jq 1.8.2 (jq-1.8.2), seed 944197 case X147 (--slurp --seq --raw-output0 .a d.json), reduced to -s --seq. Under --seq a parse error is only a warning, and jq then runs the program on the array slurped so far. Slurp() returns the error instead of the array and has already set slurpTaken, so the program never runs. With .a jq exits 5 (Cannot index array with string) and snip exits 0. With . on a plain JSON file jq prints [] and snip prints nothing; with RS + '1', LF, RS + '2', LF jq prints [2] and snip prints nothing. Input without a parse error matches. Phase 2: no ADR or KnownDifferences.txt line found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); '{}' | Out-File -Encoding ascii $f; & $b\jq.exe -s --seq .a $f; "exit $LASTEXITCODE"; & $s json -s --seq .a $f; "exit $LASTEXITCODE"
```

- Expected: The 'ignoring parse error' warning, then jq: error ... Cannot index array with string ("a"), exit 5, from both.
- Actual: snip prints only the warning and exits 0.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
