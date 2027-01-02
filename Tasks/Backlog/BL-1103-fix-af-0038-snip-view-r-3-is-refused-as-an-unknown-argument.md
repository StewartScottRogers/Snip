---
id: BL-1103
title: Fix AF-0038: snip view -r -3: is refused as an unknown argument where bat prints the last three lines
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary/BatArgumentTables.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1103 — Fix AF-0038: snip view -r -3: is refused as an unknown argument where bat prints the last three lines

## Goal

The defect the audit office reported as AF-0038 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0038 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Bat/Snip.Bat.Options.UnitLibrary/BatArgumentTables.cs:46`

Location: `Original/Bat/Snip.Bat.Options.UnitLibrary/BatArgumentTables.cs:46`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), hand-written probe. bat -r -3: rows.txt prints the last 3 lines and exits 0; snip view prints "error: unexpected argument '-3' found" and exits 2. The same with --line-range -3: as two words. The one-word forms --line-range=-3: and -r-3: match. bat takes a value starting with a hyphen for this option; the line-range entry lacks AllowHyphenValues, which terminal-width has. Values bat itself rejects (-3, -3:-1, -3:+1) also differ: exit 1 in bat, 2 in snip. Phase 2: no ADR or KnownDifferences.txt line found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\bat.exe -r -3: global.json; "exit $LASTEXITCODE"; & $s view -r -3: global.json; "exit $LASTEXITCODE"
```

- Expected: The last three lines of the file and exit 0, from both.
- Actual: snip: error: unexpected argument '-3' found, exit 2.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
