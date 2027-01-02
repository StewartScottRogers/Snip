---
id: AF-0061
title: Tasks/README.md says each archive run makes its own Done/<yyyy-MM-dd_HHmm>/ folder; the script makes one Done/<yyyy-MM-dd>/ folder per day
auditor: truthfulness
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Tasks/README.md:Done-archive-folder:false-statement
reproduction: none
task: BL-1111
tasks: BL-1111
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0061 - Tasks/README.md says each archive run makes its own Done/<yyyy-MM-dd_HHmm>/ folder; the script makes one Done/<yyyy-MM-dd>/ folder per day

## Summary

High finding from the truthfulness auditor at `Tasks/README.md:17`: Tasks/README.md says each archive run makes its own Done/<yyyy-MM-dd_HHmm>/ folder; the script makes one Done/<yyyy-MM-dd>/ folder per day.

## Evidence

Location: `Tasks/README.md:17`

Line 17: '`Done/<yyyy-MM-dd_HHmm>/` | Archive. One folder per archive run, named for when it ran.' Line 38 says /task-archive moves tasks 'into a new timestamped folder under Done/'. task-board.ps1:853 is $stamp = (Get-Date).ToString('yyyy-MM-dd'), under the comment 'One folder per day: a later archive the same day adds to it', and New-Item -Force reuses an existing folder. The script's help and .claude/skills/task-board/SKILL.md:108 both say Done/<yyyy-MM-dd>/, one folder per day. The path and the one-per-run rule are both wrong.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks/README.md,.claude/skills/task-board/task-board.ps1 -Pattern 'yyyy-MM-dd_HHmm','stamp = \(Get-Date\)'
```

- Expected: The README names the folder format the script uses, yyyy-MM-dd, one folder per day.
- Actual: Tasks/README.md:17 says Done/<yyyy-MM-dd_HHmm>/, one folder per archive run; task-board.ps1:853 uses ToString('yyyy-MM-dd').

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
