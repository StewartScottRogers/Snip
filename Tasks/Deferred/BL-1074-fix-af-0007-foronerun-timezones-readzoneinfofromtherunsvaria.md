---
id: BL-1074
title: Fix AF-0007: ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables checks only that some zone was found
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1074 — Fix AF-0007: ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables checks only that some zone was found

## Goal

The defect the audit office reported as AF-0007 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0007 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs:39`

Location: `Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs:39`

The test puts the Kolkata zone in a folder as Snip/Test and points the run's ZONEINFO at it. Its only assertion is Assert.IsNotNull(system.TimeZones.FindDatabaseZone("Snip/Test")). The name says where the zone is read from, but the zone's content is never compared, so a zone read wrongly would pass.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs -Pattern 'Assert\.IsNotNull\(system\.TimeZones'
```

- Expected: No match: the test asserts an offset or name of the Kolkata zone.
- Actual: MillerSystemTests.cs:39: Assert.IsNotNull(system.TimeZones.FindDatabaseZone("Snip/Test"));

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
