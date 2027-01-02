---
id: AF-0012
title: StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame checks only that some root is shown
auditor: quality
severity: Low
status: proposed
reason:
key: quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame:weak-assertion
reproduction: none
task: none
tasks:
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0012 - StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame checks only that some root is shown

## Summary

Low finding from the quality auditor at `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:76`: StoreScan_NothingCanBeWritten_ShowsTheScanAllTheSame checks only that some root is shown.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs:76`

The name promises the same scan is shown. The only check of it is Assert.IsNotNull(outcome.Root), so an empty or wrong tree would pass.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/Badger/BadgerScanStoreTests.cs -Pattern 'Assert\.IsNotNull\(outcome\.Root\)'
```

- Expected: No match: the shown tree is compared with the one scanned.
- Actual: BadgerScanStoreTests.cs:76: Assert.IsNotNull(outcome.Root);

## Re-audits

## Log

- 2027-01-02: filed proposed.
