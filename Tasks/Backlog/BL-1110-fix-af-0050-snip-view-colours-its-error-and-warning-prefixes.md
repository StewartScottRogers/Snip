---
id: BL-1110
title: Fix AF-0050: snip view colours its error and warning prefixes when NO_COLOR is set, where bat writes them plain
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatErrorException.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1110 — Fix AF-0050: snip view colours its error and warning prefixes when NO_COLOR is set, where bat writes them plain

## Goal

The defect the audit office reported as AF-0050 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0050 (Medium, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Bat/Snip.Bat.UnitLibrary/BatErrorException.cs:11`

Location: `Original/Bat/Snip.Bat.UnitLibrary/BatErrorException.cs:11`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), seed 944196 cases F8, F14, F21, F26, F60, F71, F79, F83 and F101, and 25 further cases at seed 944197, reduced to a missing file with NO_COLOR=1. bat writes [bat error]: plain; snip writes ESC[31m[bat error]ESC[0m:. Without NO_COLOR both colour it. The escape is a constant in Write, and WriteWarning has the same for [bat warning]. Phase 2: KnownDifferences.txt line 109 records it (BL-556). No ADR found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $env:NO_COLOR='1'; & $b\bat.exe missing.txt 2>&1 | %{"$_".Replace([string][char]27,'ESC')}; & $s view missing.txt 2>&1 | %{"$_".Replace([string][char]27,'ESC')}
```

- Expected: [bat error]: 'missing.txt': The system cannot find the file specified. (os error 2), from both.
- Actual: snip: ESC[31m[bat error]ESC[0m: 'missing.txt': ...

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
