---
id: BL-1070
title: Fix AF-0003: MinAndMax_NaNAmongNumbers_RaiseInvalidOperation never checks that the error is InvalidOperation
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1070 — Fix AF-0003: MinAndMax_NaNAmongNumbers_RaiseInvalidOperation never checks that the error is InvalidOperation

## Goal

The defect the audit office reported as AF-0003 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0003 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs:73`

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs:73`

Lines 73 and 74 are the only assertions: Assert.ThrowsExactly<PythonException>(...) for AgateMin and AgateMax, with the exception discarded. PythonException carries every Python error type in TypeName, so any other Python error would pass. Variance_OneValue_RaisesInvalidOperation in the same file does assert "decimal.InvalidOperation".

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs -Pattern 'MinAndMax_NaNAmongNumbers_RaiseInvalidOperation' -Context 0,7
```

- Expected: Both exceptions' TypeName is asserted to be decimal.InvalidOperation.
- Actual: Only Assert.ThrowsExactly<PythonException>, twice; TypeName is never read.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
