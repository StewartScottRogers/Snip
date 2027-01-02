---
id: BL-1081
title: Fix AF-0014: FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never checks the reason
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1081 — Fix AF-0014: FindRefusal_DirectoryThatCannotBeListed_GivesTheReason never checks the reason

## Goal

The defect the audit office reported as AF-0014 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0014 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:51`

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs:51`

Lines 51 and 52 assert only IsNotNull on New().FindRefusal() and New().Empty(), although the name promises the reason. Any text passes. The test just above, FindRefusal_AFileInItsPlaceOrADirectoryInside_SaysWhy, asserts exact texts.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDirectoryTests.cs -Pattern 'FindRefusal_DirectoryThatCannotBeListed_GivesTheReason' -Context 0,6
```

- Expected: The reason's text is asserted.
- Actual: Assert.IsNotNull(New().FindRefusal()); and Assert.IsNotNull(New().Empty()); are the only checks.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
