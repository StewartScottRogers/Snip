---
id: AF-0007
title: ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables checks only that some zone was found
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs:ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables:weak-assertion
reproduction: none
task: BL-1074
tasks: BL-1074
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0007 - ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables checks only that some zone was found

## Summary

Low finding from the quality auditor at `Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs:39`: ForOneRun_TimeZones_ReadZoneInfoFromTheRunsVariables checks only that some zone was found.

## Evidence

Location: `Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs:39`

The test puts the Kolkata zone in a folder as Snip/Test and points the run's ZONEINFO at it. Its only assertion is Assert.IsNotNull(system.TimeZones.FindDatabaseZone("Snip/Test")). The name says where the zone is read from, but the zone's content is never compared, so a zone read wrongly would pass.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs -Pattern 'Assert\.IsNotNull\(system\.TimeZones'
```

- Expected: No match: the test asserts an offset or name of the Kolkata zone.
- Actual: MillerSystemTests.cs:39: Assert.IsNotNull(system.TimeZones.FindDatabaseZone("Snip/Test"));

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
