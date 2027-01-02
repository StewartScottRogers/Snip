---
id: BL-1068
title: Fix AF-0001: Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1068 — Fix AF-0001: Abort_ExitsWithCode130_AndStopsTheList never asserts exit code 130

## Goal

The defect the audit office reported as AF-0001 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0001 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:19`

Location: `Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs:19`

The name states exit code 130. The body asserts only FzfActionResult.Stop and, on line 19, Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest). No assertion in the test or its helpers mentions 130, so this test passes whatever exit code FzfExitRequest.Abort has. Its siblings (AbortThenAccept_OnlyAborts, Cancel_WithAnEmptyQuery_Aborts) do assert Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode). Other tests, such as FzfExitRequestTests.Abort_PrintsNothing_ExitCode130, still check the number, so the defect is in this test's promise.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Actions.UnitTests/Selection/AbortActionTests.cs -Pattern 'Abort_ExitsWithCode130_AndStopsTheList' -Context 0,9
```

- Expected: The body asserts Assert.AreEqual(130, harness.Finder.ExitRequest!.ExitCode).
- Actual: The only check of the exit request is Assert.AreSame(FzfExitRequest.Abort, harness.Finder.ExitRequest); 130 appears only in the name and a comment.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
