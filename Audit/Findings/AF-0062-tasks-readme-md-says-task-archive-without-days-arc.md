---
id: AF-0062
title: Tasks/README.md says /task-archive without days archives tasks 7 days old; the command archives all of Done once it holds more than 20 and otherwise nothing
auditor: truthfulness
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Tasks/README.md:task-archive-default:false-statement
reproduction: none
task: BL-1112
tasks: BL-1112
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0062 - Tasks/README.md says /task-archive without days archives tasks 7 days old; the command archives all of Done once it holds more than 20 and otherwise nothing

## Summary

Medium finding from the truthfulness auditor at `Tasks/README.md:38`: Tasks/README.md says /task-archive without days archives tasks 7 days old; the command archives all of Done once it holds more than 20 and otherwise nothing.

## Evidence

Location: `Tasks/README.md:38`

Line 38: '/task-archive [days] | Moves tasks completed at least that many days ago (default 7; 0 for all)'. .claude/commands/task-archive.md says that when days is blank it runs 'task-board.ps1 archive -WhenDoneIsLong', 'which archives all of Done once it holds more than 20 tasks and otherwise does nothing'. In the script -WhenDoneIsLong sets $OlderThanDays = 0 when Done holds more than $DoneListLimit = 20 and stops otherwise. Seven days is the default of the script's plain 'archive', not of the command the README describes.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks/README.md,.claude/commands/task-archive.md -Pattern 'default 7','WhenDoneIsLong','blank archives'
```

- Expected: The README gives the command's real behaviour when days is left out.
- Actual: Tasks/README.md:38 says default 7; task-archive.md runs archive -WhenDoneIsLong when days is blank (all of Done once over 20, else nothing).

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
