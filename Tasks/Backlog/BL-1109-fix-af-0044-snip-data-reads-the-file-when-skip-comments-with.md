---
id: BL-1109
title: Fix AF-0044: snip data reads the file when --skip-comments-with or --pass-comments-with is empty, where mlr refuses it for CSV
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1109 — Fix AF-0044: snip data reads the file when --skip-comments-with or --pass-comments-with is empty, where mlr refuses it for CSV

## Goal

The defect the audit office reported as AF-0044 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0044 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:24`

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:24`

Against Miller v6.24.0 (mlr 6.24.0), seed 944196 case A89, reduced to the flag with an empty value. With --icsv mlr prints 'mlr: for CSV, the comment prefix must be a single character' and exits 1; snip prints the records and exits 0. With --icsvlite, --itsv, --idkvp and --ijson mlr takes every line for a comment, and snip reads them as data. Phase 2: KnownDifferences.txt line 114 records it (BL-577). No ADR found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; "a`n1" | & $b\mlr.exe --icsv --ojson --skip-comments-with '""' cat; "exit $LASTEXITCODE"; "a`n1" | & $s data --icsv --ojson --skip-comments-with '""' cat; "exit $LASTEXITCODE"
```

- Expected: mlr: for CSV, the comment prefix must be a single character, exit 1, from both (Windows PowerShell 5.1 quoting).
- Actual: snip prints the record {"a": 1} and exits 0.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
