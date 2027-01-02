---
id: BL-1112
title: Fix AF-0062: Tasks/README.md says /task-archive without days archives tasks 7 days old; the command archives all of Done once it holds more than 20 and otherwise nothing
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Tasks/README.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1112 — Fix AF-0062: Tasks/README.md says /task-archive without days archives tasks 7 days old; the command archives all of Done once it holds more than 20 and otherwise nothing

## Goal

The defect the audit office reported as AF-0062 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0062 (Medium, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Tasks/README.md:38`

Location: `Tasks/README.md:38`

Line 38: '/task-archive [days] | Moves tasks completed at least that many days ago (default 7; 0 for all)'. .claude/commands/task-archive.md says that when days is blank it runs 'task-board.ps1 archive -WhenDoneIsLong', 'which archives all of Done once it holds more than 20 tasks and otherwise does nothing'. In the script -WhenDoneIsLong sets $OlderThanDays = 0 when Done holds more than $DoneListLimit = 20 and stops otherwise. Seven days is the default of the script's plain 'archive', not of the command the README describes.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Tasks/README.md,.claude/commands/task-archive.md -Pattern 'default 7','WhenDoneIsLong','blank archives'
```

- Expected: The README gives the command's real behaviour when days is left out.
- Actual: Tasks/README.md:38 says default 7; task-archive.md runs archive -WhenDoneIsLong when days is blank (all of Done once over 20, else nothing).

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
