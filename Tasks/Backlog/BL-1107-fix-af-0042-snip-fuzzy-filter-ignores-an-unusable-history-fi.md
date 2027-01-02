---
id: BL-1107
title: Fix AF-0042: snip fuzzy --filter ignores an unusable --history file where fzf exits 2
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1107 — Fix AF-0042: snip fuzzy --filter ignores an unusable --history file where fzf exits 2

## Goal

The defect the audit office reported as AF-0042 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0042 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:69`

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:69`

Against fzf v0.76.0 (0.76.0 (96b2a980)), seed 944196 case A85 and seed 944197 cases X16 and X34, reduced to --history with -f. With an empty path, a directory or a path in a missing directory, fzf prints 'invalid history file: ...' and exits 2; snip filters as usual and exits 0 or 1. Phase 2: KnownDifferences.txt line 96 records it (BL-471): --history is opened when the finder starts, so -f does not refuse a bad path. No ADR found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; 'alpha' | & $b\fzf.exe --history=nodir/h -f a; "exit $LASTEXITCODE"; 'alpha' | & $s fuzzy --history=nodir/h -f a; "exit $LASTEXITCODE"
```

- Expected: invalid history file: open nodir/h: The system cannot find the path specified., exit 2, from both.
- Actual: snip prints alpha and exits 0.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
