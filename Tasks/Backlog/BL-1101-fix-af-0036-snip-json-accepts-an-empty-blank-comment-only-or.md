---
id: BL-1101
title: Fix AF-0036: snip json accepts an empty, blank, comment-only or definitions-only program with exit 0 where jq exits 3
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1101 — Fix AF-0036: snip json accepts an empty, blank, comment-only or definitions-only program with exit 0 where jq exits 3

## Goal

The defect the audit office reported as AF-0036 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0036 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs:92`

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs:92`

Against jq 1.8.2 (jq-1.8.2), hand-written probe. For the programs '', ' ', '#x', 'def f: 1;' and an empty -f file, jq prints 'jq: error: Top-level program not given (try ".")' and 'jq: 1 compile error' and exits 3. snip treats the program as . and exits 0: null with -n, the whole document with a file. Cause: program.Body is null ? [input]. A script whose filter variable is empty sees success. Phase 2: no ADR or KnownDifferences.txt line found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\jq.exe -n '#x'; "exit $LASTEXITCODE"; & $s json -n '#x'; "exit $LASTEXITCODE"
```

- Expected: jq: error: Top-level program not given (try ".") / jq: 1 compile error / exit 3, from both.
- Actual: snip prints null and exits 0.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
