---
id: BL-1079
title: Fix AF-0012: StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame checks only that some root is shown
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1079 — Fix AF-0012: StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame checks only that some root is shown

## Goal

The defect the audit office reported as AF-0012 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0012 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:76`

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:76`

The name promises the same scan is shown. The only check of it is Assert.IsNotNull(outcome.Root), so an empty or wrong tree would pass.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs -Pattern 'Assert\.IsNotNull\(outcome\.Root\)'
```

- Expected: No match: the shown tree is compared with the one scanned.
- Actual: BadgerScanStoreTests.cs:76: Assert.IsNotNull(outcome.Root);

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
