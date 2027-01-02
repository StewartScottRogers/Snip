---
id: AF-0015
title: Create_BelowAFile_SaysWhy never checks the reason given
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:Create_BelowAFile_SaysWhy:weak-assertion
reproduction: none
task: BL-1082
tasks: BL-1082
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0015 - Create_BelowAFile_SaysWhy never checks the reason given

## Summary

Low finding from the quality auditor at `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:91`: Create_BelowAFile_SaysWhy never checks the reason given.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:91`

The name promises the reason. The only assertion is Assert.IsNotNull on Create()'s result, so an empty or unrelated message passes.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs -Pattern 'Create_BelowAFile_SaysWhy' -Context 0,5
```

- Expected: The reason's text is asserted.
- Actual: Assert.IsNotNull(new BadgerDirectory(...).Create()); is the only check.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
