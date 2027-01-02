---
id: AF-0004
title: Change_ToACursorItemThatIsGone_KeepsTheRow never looks at the row
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs:Change_ToACursorItemThatIsGone_KeepsTheRow:name-lies
reproduction: none
task: BL-1071
tasks: BL-1071
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0004 - Change_ToACursorItemThatIsGone_KeepsTheRow never looks at the row

## Summary

Medium finding from the quality auditor at `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs:121`: Change_ToACursorItemThatIsGone_KeepsTheRow never looks at the row.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs:121`

The last check is await run.SeesAsync("0/4"), the match counter of an empty list. Nothing asserts which row the cursor is on, so a change that moved it to another row would pass.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs -Pattern 'Change_ToACursorItemThatIsGone_KeepsTheRow' -Context 0,19
```

- Expected: The test checks the cursor's row after the change.
- Actual: The only check after the change is SeesAsync("0/4").

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
