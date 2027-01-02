---
id: AF-0001
title: Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:Abort_ExitsWithCode130_AndStopsTheList:name-lies
reproduction: none
task: BL-1068
tasks: BL-1068
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0001 - Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130

## Summary

High finding from the quality auditor at `Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:19`: Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:19`

The name states exit code 130. The body asserts only FzfActionResult.Stop and, on line 19, Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest). No assertion in the test or its helpers mentions 130, so this test passes whatever exit code FzfExitRequest.Abort has. Its siblings (AbortThenAccept_OnlyAborts, Cancel_WithAnEmptyQuery_Aborts) do assert Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode). Other tests, such as FzfExitRequestTests.Abort_PrintsNothing_ExitCode130, still check the number, so the defect is in this test's promise.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs -Pattern 'Abort_ExitsWithCode130_AndStopsTheList' -Context 0,9
```

- Expected: The body asserts Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode).
- Actual: The only check of the exit request is Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest); 130 appears only in the name and a comment.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
