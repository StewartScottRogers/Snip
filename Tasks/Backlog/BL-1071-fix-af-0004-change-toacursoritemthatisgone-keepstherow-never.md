---
id: BL-1071
title: Fix AF-0004: Change_ToACursorItemThatIsGone_KeepsTheRow never looks at the row
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1071 — Fix AF-0004: Change_ToACursorItemThatIsGone_KeepsTheRow never looks at the row

## Goal

The defect the audit office reported as AF-0004 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0004 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs:121`

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs:121`

The last check is await run.SeesAsync("0/4"), the match counter of an empty list. Nothing asserts which row the cursor is on, so a change that moved it to another row would pass.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs -Pattern 'Change_ToACursorItemThatIsGone_KeepsTheRow' -Context 0,19
```

- Expected: The test checks the cursor's row after the change.
- Actual: The only check after the change is SeesAsync("0/4").

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
