---
id: AF-0051
title: snip data exits 1 for an empty word where a flag or verb may stand, where mlr panics with exit 2
auditor: conformance
severity: Medium
status: deferred
reason: Deliberate difference (ADR-0124) (Snippy Cookbook Author)
key: conformance:data:empty-main-word:exit-code
reproduction: none
task: none
tasks:
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0051 - snip data exits 1 for an empty word where a flag or verb may stand, where mlr panics with exit 2

## Summary

Medium finding from the conformance auditor at `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptionMessages.cs:16`: snip data exits 1 for an empty word where a flag or verb may stand, where mlr panics with exit 2.

## Evidence

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptionMessages.cs:16`

Against Miller v6.24.0 (mlr 6.24.0), seed 944196 cases A8, A18, A34, A69, A90 and A97 and seed 944197 cases X5, X13, X46, X59, X62, X102, X249 and X261, reduced to mlr with one empty argument. mlr ends with 'panic: runtime error: index out of range [0] with length 0' and exit 2; snip prints 'mlr: verb "" not found. Please use "mlr -l" for a list.' and exits 1. Graded Medium because the upstream result is a crash. Phase 2: explained by ADR-0124, which KnownDifferences.txt line 176 cites for it (BL-858).

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\mlr.exe '""' 2>&1 | select -First 1 | %{"$_"}; "exit $LASTEXITCODE"; & $s data '""'; "exit $LASTEXITCODE"
```

- Expected: panic: runtime error: index out of range [0] with length 0, exit 2, from both (Windows PowerShell 5.1 quoting).
- Actual: snip: mlr: verb "" not found. Please use "mlr -l" for a list., exit 1.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Deliberate difference (ADR-0124). Decided by the Snippy Cookbook Author.
