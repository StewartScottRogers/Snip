---
id: BL-1083
title: Fix AF-0016: FindOutputFile_StreamWriter_AsksTheProcess asserts nothing
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1083 — Fix AF-0016: FindOutputFile_StreamWriter_AsksTheProcess asserts nothing

## Goal

The defect the audit office reported as AF-0016 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0016 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:28`

Location: `Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs:28`

The body calls FindOutputFile and discards the answer: _ = RipgrepEnvironment.ForThisMachine().FindOutputFile(...). The comment says 'only that it is asked for is pinned', but nothing checks that either, so an implementation that returned null without asking would pass. IsReadable_StreamReader_AsksTheProcess in the same file shows the testable form, with the question passed in as a delegate.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepEnvironmentTests.cs -Pattern 'FindOutputFile_StreamWriter_AsksTheProcess' -Context 0,7
```

- Expected: The test asserts that the process was asked.
- Actual: The result is assigned to _ and the body holds no assertion.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
