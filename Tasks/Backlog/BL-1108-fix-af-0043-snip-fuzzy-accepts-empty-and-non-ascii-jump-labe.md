---
id: BL-1108
title: Fix AF-0043: snip fuzzy accepts empty and non-ASCII --jump-labels where fzf exits 2
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1108 — Fix AF-0043: snip fuzzy accepts empty and non-ASCII --jump-labels where fzf exits 2

## Goal

The defect the audit office reported as AF-0043 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0043 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:47`

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:47`

Against fzf v0.76.0 (0.76.0 (96b2a980)), hand-written probe. --jump-labels= gives 'empty jump labels' and a label outside ASCII gives 'non-ascii jump labels are not allowed', both exit 2; snip runs the filter and exits 0 or 1. The option table only requires a value and checks nothing about it. Phase 2: no ADR or KnownDifferences.txt line found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; 'alpha' | & $b\fzf.exe --jump-labels= -f a; "exit $LASTEXITCODE"; 'alpha' | & $s fuzzy --jump-labels= -f a; "exit $LASTEXITCODE"
```

- Expected: empty jump labels, exit 2, from both.
- Actual: snip prints alpha and exits 0.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
