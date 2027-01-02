---
id: BL-1106
title: Fix AF-0041: snip find with several search paths prints them in the order given where fd sorts all results together
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1106 — Fix AF-0041: snip find with several search paths prints them in the order given where fd sorts all results together

## Goal

The defect the audit office reported as AF-0041 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0041 (Medium, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`

Location: `Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs:30`

Against fd v10.5.2 (fd 10.5.2), hand-written probe. fd . src docs printed docs/... before src/... in 8 of 8 runs and in 6 of 6 runs with -j1; snip printed src/... first every time. The same with --search-path src --search-path docs, with -t f and with -a. snip orders names inside each root but walks the roots one after the other and never sorts across them, while fd sorts its buffered results. Phase 2: partly explained by ADR-0024, which walks in name order because fd's order changes from run to run; for a small result set fd's order was stable here, and the ADR does not mention several roots.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $d=Join-Path $env:TEMP ([guid]::NewGuid()); [void](md "$d\src"); [void](md "$d\docs"); 'x' | Out-File "$d\src\m.rs"; 'x' | Out-File "$d\docs\r.md"; Push-Location $d; & $b\fd.exe -t f . src docs; '--'; & $s find -t f . src docs; Pop-Location
```

- Expected: docs/r.md then src/m.rs, from both.
- Actual: snip prints src/m.rs then docs/r.md.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
