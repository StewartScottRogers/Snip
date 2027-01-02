---
id: BL-1091
title: Fix AF-0024: No test pins which overflow error a duration of exactly 2147483647 days gives
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1091 — Fix AF-0024: No test pins which overflow error a duration of exactly 2147483647 days gives

## Goal

The defect the audit office reported as AF-0024 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0024 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89`

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89`

Changing 'days > int.MaxValue' to '>=' survived. At exactly 2147483647 days the error text would change from 'days=2147483647; must have magnitude <= 999999999' to 'Python int too large to convert to C int'. Medium, not High: only one exact value is affected, and it is an OverflowError either way.

Reproduction: the audit office's mutation test changed `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs line 89` as the evidence above describes (the mutant operator is `>`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs line 89`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
