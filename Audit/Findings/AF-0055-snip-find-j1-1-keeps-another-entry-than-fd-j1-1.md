---
id: AF-0055
title: snip find -j1 -1 keeps another entry than fd -j1 -1
auditor: conformance
severity: Low
status: deferred
reason: As ADR-0500 decided (Snippy Cookbook Author)
key: conformance:find:--max-results:stdout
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
# AF-0055 - snip find -j1 -1 keeps another entry than fd -j1 -1

## Summary

Low finding from the conformance auditor at `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`: snip find -j1 -1 keeps another entry than fd -j1 -1.

## Evidence

Location: `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`

Against fd v10.5.2 (fd 10.5.2), seed 944196 cases A6 and A90 and seed 944197 cases X44, X116, X153 and X229. With several threads fd's own answer changes: -1 gave b.txt 7 times and sub/ 3 times in 10 runs. With -j1 it was the same on every run (3 of 3 and 6 of 6 on two trees) and differs from snip, which keeps the first name in order. Phase 2: explained by ADR-0500: a limit keeps the first results in name order, one of the answers fd can give.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $d=Join-Path $env:TEMP ([guid]::NewGuid()); [void](md "$d\src"); [void](md "$d\docs"); 'x' | Out-File "$d\a.txt"; Push-Location $d; & $b\fd.exe -j1 -1; & $s find -j1 -1; Pop-Location
```

- Expected: src/ from both.
- Actual: fd prints src/, snip prints a.txt.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. As ADR-0500 decided. Decided by the Snippy Cookbook Author.
