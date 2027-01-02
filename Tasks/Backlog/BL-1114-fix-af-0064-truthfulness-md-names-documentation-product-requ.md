---
id: BL-1114
title: Fix AF-0064: Truthfulness.md names Documentation/Product/Requirements.md as a source of statements, and no such file exists
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: []
requirement: none
created: 2027-01-02
completed:
---
# BL-1114 — Fix AF-0064: Truthfulness.md names Documentation/Product/Requirements.md as a source of statements, and no such file exists

## Goal

The defect the audit office reported as AF-0064 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0064 (High, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Audit/Instructions/Truthfulness.md:66`

Location: `Audit/Instructions/Truthfulness.md:66`

Step 3 tells the auditor to pick statements from README.md, CLAUDE.md files and 'Documentation/Product/Requirements.md'. Documentation/Product holds only Project-Brief.md, Technical-Requirements.md and Upstreams/. An auditor following the method cannot read the file it names and has to guess which document is meant.

Reproduction, from the finding:

Run from the repository root:

```powershell
Test-Path Documentation/Product/Requirements.md; Get-ChildItem Documentation/Product -Name
```

- Expected: True: the file the method names is there.
- Actual: False; the folder lists Project-Brief.md, Technical-Requirements.md and Upstreams.

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
