---
id: AF-0050
title: snip view colours its error and warning prefixes when NO_COLOR is set, where bat writes them plain
auditor: conformance
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:view:NO_COLOR:stderr
reproduction: none
task: BL-1110
tasks: BL-1110
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0050 - snip view colours its error and warning prefixes when NO_COLOR is set, where bat writes them plain

## Summary

Medium finding from the conformance auditor at `Original/Bat/Snip.Bat.UnitLibrary/BatErrorException.cs:11`: snip view colours its error and warning prefixes when NO_COLOR is set, where bat writes them plain.

## Evidence

Location: `Original/Bat/Snip.Bat.UnitLibrary/BatErrorException.cs:11`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), seed 944196 cases F8, F14, F21, F26, F60, F71, F79, F83 and F101, and 25 further cases at seed 944197, reduced to a missing file with NO_COLOR=1. bat writes [bat error]: plain; snip writes ESC[31m[bat error]ESC[0m:. Without NO_COLOR both colour it. The escape is a constant in Write, and WriteWarning has the same for [bat warning]. Phase 2: KnownDifferences.txt line 109 records it (BL-556). No ADR found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $env:NO_COLOR='1'; & $b\bat.exe missing.txt 2>&1 | %{"$_".Replace([string][char]27,'ESC')}; & $s view missing.txt 2>&1 | %{"$_".Replace([string][char]27,'ESC')}
```

- Expected: [bat error]: 'missing.txt': The system cannot find the file specified. (os error 2), from both.
- Actual: snip: ESC[31m[bat error]ESC[0m: 'missing.txt': ...

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
