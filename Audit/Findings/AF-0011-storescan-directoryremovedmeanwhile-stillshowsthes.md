---
id: AF-0011
title: StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan checks only that some root is shown
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan:weak-assertion
reproduction: none
task: BL-1078
tasks: BL-1078
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0011 - StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan checks only that some root is shown

## Summary

Low finding from the quality auditor at `Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:91`: StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan checks only that some root is shown.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs:91`

The name promises that the scan is still shown. The only check of it is Assert.IsNotNull(shown.Root), so an empty or wrong tree would pass.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Gdu/Snip.Gdu.Storage.UnitTests/DatabaseFileWriterTests.cs -Pattern 'StoreScan_DirectoryRemovedMeanwhile_StillShowsTheScan' -Context 0,6
```

- Expected: The shown tree is compared with the one scanned.
- Actual: Assert.IsNotNull(shown.Root); is the only check of the scan.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
