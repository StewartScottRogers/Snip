---
id: BL-1069
title: Fix AF-0002: Subtract_EqualInfinities_RaisesInvalidOperation never checks that the error is InvalidOperation
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1069 — Fix AF-0002: Subtract_EqualInfinities_RaisesInvalidOperation never checks that the error is InvalidOperation

## Goal

The defect the audit office reported as AF-0002 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0002 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs:65`

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs:65`

The whole body is Assert.ThrowsExactly<PythonException>(...). PythonException stands for every Python error type, told apart by TypeName, so a decimal.Overflow or ValueError would pass too. The sibling Add_OppositeInfinities_RaisesInvalidOperation asserts Assert.AreEqual("decimal.InvalidOperation", error.TypeName).

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Aggregations/PythonDecimalArithmeticTests.cs -Pattern 'Subtract_EqualInfinities_RaisesInvalidOperation' -Context 0,4
```

- Expected: The test asserts error.TypeName is decimal.InvalidOperation.
- Actual: The body holds only Assert.ThrowsExactly<PythonException>; the result is discarded.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
