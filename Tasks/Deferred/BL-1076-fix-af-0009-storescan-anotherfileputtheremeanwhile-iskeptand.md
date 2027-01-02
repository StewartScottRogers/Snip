---
id: BL-1076
title: Fix AF-0009: StoreScan_AnotherFilePutThereMeanwhile_IsKeptAndTheScanShown checks only that some root is shown
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1076 — Fix AF-0009: StoreScan_AnotherFilePutThereMeanwhile_IsKeptAndTheScanShown checks only that some root is shown

## Goal

The defect the audit office reported as AF-0009 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0009 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:41`

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:41`

The name promises that the scan is shown. The only check of it is Assert.IsNotNull(shown.Root), so an empty or wrong tree would pass. The other assertion checks the other program's file.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs -Pattern 'StoreScan_AnotherFilePutThereMeanwhile_IsKeptAndTheScanShown' -Context 0,6
```

- Expected: The shown tree is compared with the one scanned.
- Actual: Assert.IsNotNull(shown.Root); is the only check of the scan.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
