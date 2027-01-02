---
id: AF-0014
title: FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never checks the reason
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:FindRefusal_DirectoryThatCannotBeListed_GivesTheReason:weak-assertion
reproduction: none
task: BL-1081
tasks: BL-1081
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0014 - FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never checks the reason

## Summary

Low finding from the quality auditor at `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:51`: FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never checks the reason.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:51`

Lines 51 and 52 assert only IsNotNull on New().FindRefusal() and New().Empty(), although the name promises the reason. Any text passes. The test just above, FindRefusal_AFileInItsPlaceOrADirectoryInside_SaysWhy, asserts exact texts.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs -Pattern 'FindRefusal_DirectoryThatCannotBeListed_GivesTheReason' -Context 0,6
```

- Expected: The reason's text is asserted.
- Actual: Assert.IsNotNull(New().FindRefusal()); and Assert.IsNotNull(New().Empty()); are the only checks.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
