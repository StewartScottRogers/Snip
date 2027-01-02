---
id: AF-0047
title: snip diff refuses -H / --speed-large-files with exit 2 where GNU diff compares the files
auditor: conformance
severity: High
status: deferred
reason: Deliberate difference (ADR-0597) (Snippy Cookbook Author)
key: conformance:diff:--speed-large-files:refused-option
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
# AF-0047 - snip diff refuses -H / --speed-large-files with exit 2 where GNU diff compares the files

## Summary

High finding from the conformance auditor at `Original/Diff/Snip.Diff.UnitLibrary/DiffOptionParser.cs:294`: snip diff refuses -H / --speed-large-files with exit 2 where GNU diff compares the files.

## Evidence

Location: `Original/Diff/Snip.Diff.UnitLibrary/DiffOptionParser.cs:294`

Against GNU diff 3.12 (diff (GNU diffutils) 3.12), hand-written probe; the differential tool does not cover diff. diff -H on two differing files exits 1 with its usual output; snip prints "snip diff: the option '-H' is not yet ported from GNU diff." and exits 2. 126 probes of other options showed no further difference beyond program name, quote style, --help and --version. Phase 2: explained by ADR-0597: the option stays refused because it can change the output and its rules were not measured.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\diffutils\diff.exe -H -q README.md CLAUDE.md; "exit $LASTEXITCODE"; & $s diff -H -q README.md CLAUDE.md; "exit $LASTEXITCODE"
```

- Expected: Files README.md and CLAUDE.md differ, exit 1, from both.
- Actual: snip diff: the option '-H' is not yet ported from GNU diff., exit 2.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Deliberate difference (ADR-0597). Decided by the Snippy Cookbook Author.
