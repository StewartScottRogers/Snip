---
id: BL-1092
title: Fix AF-0025: No test notices when a length of exactly SQLite's limit is refused
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1092 — Fix AF-0025: No test notices when a length of exactly SQLite's limit is refused

## Goal

The defect the audit office reported as AF-0025 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0025 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50`

Location: `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50`

Changing 'length > LengthLimit' to '>=' survived. A length of exactly the limit would be refused with 'string or blob too big'. ZeroblobFunctionTests checks only 1000000001, one past the limit. Medium, not High: only the one boundary value is affected.

Reproduction: the audit office's mutation test changed `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs line 50` as the evidence above describes (the mutant operator is `>`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs line 50`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
