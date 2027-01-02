---
id: AF-0041
title: snip find with several search paths prints them in the order given where fd sorts all results together
auditor: conformance
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:find:search-path-order:stdout
reproduction: none
task: BL-1106
tasks: BL-1106
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0041 - snip find with several search paths prints them in the order given where fd sorts all results together

## Summary

Medium finding from the conformance auditor at `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`: snip find with several search paths prints them in the order given where fd sorts all results together.

## Evidence

Location: `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`

Against fd v10.5.2 (fd 10.5.2), hand-written probe. fd . src docs printed docs/... before src/... in 8 of 8 runs and in 6 of 6 runs with -j1; snip printed src/... first every time. The same with --search-path src --search-path docs, with -t f and with -a. snip orders names inside each root but walks the roots one after the other and never sorts across them, while fd sorts its buffered results. Phase 2: partly explained by ADR-0024, which walks in name order because fd's order changes from run to run; for a small result set fd's order was stable here, and the ADR does not mention several roots.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $d=Join-Path $env:TEMP ([guid]::NewGuid()); [void](md "$d\src"); [void](md "$d\docs"); 'x' | Out-File "$d\src\m.rs"; 'x' | Out-File "$d\docs\r.md"; Push-Location $d; & $b\fd.exe -t f . src docs; '--'; & $s find -t f . src docs; Pop-Location
```

- Expected: docs/r.md then src/m.rs, from both.
- Actual: snip prints src/m.rs then docs/r.md.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
