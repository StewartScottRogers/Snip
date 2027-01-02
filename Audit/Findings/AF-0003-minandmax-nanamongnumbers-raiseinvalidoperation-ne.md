---
id: AF-0003
title: MinAndMax_NaNAmongNumbers_RaiseInvalidOperation never checks that the error is InvalidOperation
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs:MinAndMax_NaNAmongNumbers_RaiseInvalidOperation:name-lies
reproduction: none
task: BL-1070
tasks: BL-1070
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0003 - MinAndMax_NaNAmongNumbers_RaiseInvalidOperation never checks that the error is InvalidOperation

## Summary

Medium finding from the quality auditor at `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs:73`: MinAndMax_NaNAmongNumbers_RaiseInvalidOperation never checks that the error is InvalidOperation.

## Evidence

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs:73`

Lines 73 and 74 are the only assertions: Assert.ThrowsExactly<PythonException>(...) for AgateMin and AgateMax, with the exception discarded. PythonException carries every Python error type in TypeName, so any other Python error would pass. Variance_OneValue_RaisesInvalidOperation in the same file does assert "decimal.InvalidOperation".

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/AgateAggregationTests.cs -Pattern 'MinAndMax_NaNAmongNumbers_RaiseInvalidOperation' -Context 0,7
```

- Expected: Both exceptions' TypeName is asserted to be decimal.InvalidOperation.
- Actual: Only Assert.ThrowsExactly<PythonException>, twice; TypeName is never read.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
