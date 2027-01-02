---
id: AF-0042
title: snip fuzzy --filter ignores an unusable --history file where fzf exits 2
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:fuzzy:--history:exit-code
reproduction: none
task: BL-1107
tasks: BL-1107
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0042 - snip fuzzy --filter ignores an unusable --history file where fzf exits 2

## Summary

High finding from the conformance auditor at `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:69`: snip fuzzy --filter ignores an unusable --history file where fzf exits 2.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:69`

Against fzf v0.76.0 (0.76.0 (96b2a980)), seed 944196 case A85 and seed 944197 cases X16 and X34, reduced to --history with -f. With an empty path, a directory or a path in a missing directory, fzf prints 'invalid history file: ...' and exits 2; snip filters as usual and exits 0 or 1. Phase 2: KnownDifferences.txt line 96 records it (BL-471): --history is opened when the finder starts, so -f does not refuse a bad path. No ADR found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; 'alpha' | & $b\fzf.exe --history=nodir/h -f a; "exit $LASTEXITCODE"; 'alpha' | & $s fuzzy --history=nodir/h -f a; "exit $LASTEXITCODE"
```

- Expected: invalid history file: open nodir/h: The system cannot find the path specified., exit 2, from both.
- Actual: snip prints alpha and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
