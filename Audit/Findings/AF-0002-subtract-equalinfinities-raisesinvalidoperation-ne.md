---
id: AF-0002
title: Subtract_EqualInfinities_RaisesInvalidOperation never checks that the error is InvalidOperation
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs:Subtract_EqualInfinities_RaisesInvalidOperation:name-lies
reproduction: none
task: BL-1069
tasks: BL-1069
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0002 - Subtract_EqualInfinities_RaisesInvalidOperation never checks that the error is InvalidOperation

## Summary

Medium finding from the quality auditor at `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs:65`: Subtract_EqualInfinities_RaisesInvalidOperation never checks that the error is InvalidOperation.

## Evidence

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs:65`

The whole body is Assert.ThrowsExactly<PythonException>(...). PythonException stands for every Python error type, told apart by TypeName, so a decimal.Overflow or ValueError would pass too. The sibling Add_OppositeInfinities_RaisesInvalidOperation asserts Assert.AreEqual("decimal.InvalidOperation", error.TypeName).

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs -Pattern 'Subtract_EqualInfinities_RaisesInvalidOperation' -Context 0,4
```

- Expected: The test asserts error.TypeName is decimal.InvalidOperation.
- Actual: The body holds only Assert.ThrowsExactly<PythonException>; the result is discarded.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
