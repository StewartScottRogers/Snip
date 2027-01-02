---
id: AF-0043
title: snip fuzzy accepts empty and non-ASCII --jump-labels where fzf exits 2
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:fuzzy:--jump-labels:exit-code
reproduction: none
task: BL-1108
tasks: BL-1108
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0043 - snip fuzzy accepts empty and non-ASCII --jump-labels where fzf exits 2

## Summary

High finding from the conformance auditor at `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:47`: snip fuzzy accepts empty and non-ASCII --jump-labels where fzf exits 2.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:47`

Against fzf v0.76.0 (0.76.0 (96b2a980)), hand-written probe. --jump-labels= gives 'empty jump labels' and a label outside ASCII gives 'non-ascii jump labels are not allowed', both exit 2; snip runs the filter and exits 0 or 1. The option table only requires a value and checks nothing about it. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; 'alpha' | & $b\fzf.exe --jump-labels= -f a; "exit $LASTEXITCODE"; 'alpha' | & $s fuzzy --jump-labels= -f a; "exit $LASTEXITCODE"
```

- Expected: empty jump labels, exit 2, from both.
- Actual: snip prints alpha and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
