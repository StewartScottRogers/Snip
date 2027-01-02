---
id: AF-0036
title: snip json accepts an empty, blank, comment-only or definitions-only program with exit 0 where jq exits 3
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:json:empty-program:exit-code
reproduction: none
task: BL-1101
tasks: BL-1101
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0036 - snip json accepts an empty, blank, comment-only or definitions-only program with exit 0 where jq exits 3

## Summary

High finding from the conformance auditor at `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs:92`: snip json accepts an empty, blank, comment-only or definitions-only program with exit 0 where jq exits 3.

## Evidence

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs:92`

Against jq 1.8.2 (jq-1.8.2), hand-written probe. For the programs '', ' ', '#x', 'def f: 1;' and an empty -f file, jq prints 'jq: error: Top-level program not given (try ".")' and 'jq: 1 compile error' and exits 3. snip treats the program as . and exits 0: null with -n, the whole document with a file. Cause: program.Body is null ? [input]. A script whose filter variable is empty sees success. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\jq.exe -n '#x'; "exit $LASTEXITCODE"; & $s json -n '#x'; "exit $LASTEXITCODE"
```

- Expected: jq: error: Top-level program not given (try ".") / jq: 1 compile error / exit 3, from both.
- Actual: snip prints null and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
