---
id: AF-0038
title: snip view -r -3: is refused as an unknown argument where bat prints the last three lines
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:view:--line-range:refused-option
reproduction: none
task: BL-1103
tasks: BL-1103
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0038 - snip view -r -3: is refused as an unknown argument where bat prints the last three lines

## Summary

High finding from the conformance auditor at `Original/Bat/Snip.Bat.Options.UnitLibrary/BatArgumentTables.cs:46`: snip view -r -3: is refused as an unknown argument where bat prints the last three lines.

## Evidence

Location: `Original/Bat/Snip.Bat.Options.UnitLibrary/BatArgumentTables.cs:46`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), hand-written probe. bat -r -3: rows.txt prints the last 3 lines and exits 0; snip view prints "error: unexpected argument '-3' found" and exits 2. The same with --line-range -3: as two words. The one-word forms --line-range=-3: and -r-3: match. bat takes a value starting with a hyphen for this option; the line-range entry lacks AllowHyphenValues, which terminal-width has. Values bat itself rejects (-3, -3:-1, -3:+1) also differ: exit 1 in bat, 2 in snip. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\bat.exe -r -3: global.json; "exit $LASTEXITCODE"; & $s view -r -3: global.json; "exit $LASTEXITCODE"
```

- Expected: The last three lines of the file and exit 0, from both.
- Actual: snip: error: unexpected argument '-3' found, exit 2.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
