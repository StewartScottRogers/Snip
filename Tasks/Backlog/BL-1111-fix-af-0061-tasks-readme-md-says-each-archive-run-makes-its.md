---
id: BL-1111
title: Fix AF-0061: Tasks/README.md says each archive run makes its own Done/<yyyy-MM-dd_HHmm>/ folder; the script makes one Done/<yyyy-MM-dd>/ folder per day
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Tasks/README.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1111 — Fix AF-0061: Tasks/README.md says each archive run makes its own Done/<yyyy-MM-dd_HHmm>/ folder; the script makes one Done/<yyyy-MM-dd>/ folder per day

## Goal

The defect the audit office reported as AF-0061 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0061 (High, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Tasks/README.md:17`

Location: `Tasks/README.md:17`

Line 17: '`Done/<yyyy-MM-dd_HHmm>/` | Archive. One folder per archive run, named for when it ran.' Line 38 says /task-archive moves tasks 'into a new timestamped folder under Done/'. task-board.ps1:853 is $stamp = (Get-Date).ToString('yyyy-MM-dd'), under the comment 'One folder per day: a later archive the same day adds to it', and New-Item -Force reuses an existing folder. The script's help and .claude/skills/task-board/SKILL.md:108 both say Done/<yyyy-MM-dd>/, one folder per day. The path and the one-per-run rule are both wrong.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Tasks/README.md,.claude/skills/task-board/task-board.ps1 -Pattern 'yyyy-MM-dd_HHmm','stamp = \(Get-Date\)'
```

- Expected: The README names the folder format the script uses, yyyy-MM-dd, one folder per day.
- Actual: Tasks/README.md:17 says Done/<yyyy-MM-dd_HHmm>/, one folder per archive run; task-board.ps1:853 uses ToString('yyyy-MM-dd').

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
