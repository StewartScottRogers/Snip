---
id: AF-0044
title: snip data reads the file when --skip-comments-with or --pass-comments-with is empty, where mlr refuses it for CSV
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:data:--skip-comments-with:exit-code
reproduction: none
task: BL-1109
tasks: BL-1109
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0044 - snip data reads the file when --skip-comments-with or --pass-comments-with is empty, where mlr refuses it for CSV

## Summary

High finding from the conformance auditor at `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:24`: snip data reads the file when --skip-comments-with or --pass-comments-with is empty, where mlr refuses it for CSV.

## Evidence

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:24`

Against Miller v6.24.0 (mlr 6.24.0), seed 944196 case A89, reduced to the flag with an empty value. With --icsv mlr prints 'mlr: for CSV, the comment prefix must be a single character' and exits 1; snip prints the records and exits 0. With --icsvlite, --itsv, --idkvp and --ijson mlr takes every line for a comment, and snip reads them as data. Phase 2: KnownDifferences.txt line 114 records it (BL-577). No ADR found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; "a`n1" | & $b\mlr.exe --icsv --ojson --skip-comments-with '""' cat; "exit $LASTEXITCODE"; "a`n1" | & $s data --icsv --ojson --skip-comments-with '""' cat; "exit $LASTEXITCODE"
```

- Expected: mlr: for CSV, the comment prefix must be a single character, exit 1, from both (Windows PowerShell 5.1 quoting).
- Actual: snip prints the record {"a": 1} and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
