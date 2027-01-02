---
id: BL-1080
title: Fix AF-0013: Append_DirectoryGone_SaysWhy never checks the reason given
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1080 — Fix AF-0013: Append_DirectoryGone_SaysWhy never checks the reason given

## Goal

The defect the audit office reported as AF-0013 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0013 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs:114`

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs:114`

The name promises the reason. The only assertion is Assert.IsNotNull on the returned text, so an empty or unrelated message passes. Append_KeyTooLongForBadger_WritesNothing, just above, asserts its message exactly.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerDatabaseTests.cs -Pattern 'Append_DirectoryGone_SaysWhy' -Context 0,3
```

- Expected: The reason's text is asserted.
- Actual: Assert.IsNotNull(BadgerDatabaseWriter.Append(...)); is the only check.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
