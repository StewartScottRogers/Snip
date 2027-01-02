---
id: BL-1087
title: Fix AF-0020: No test repeats a conditional group that tests a named group
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1087 — Fix AF-0020: No test repeats a conditional group that tests a named group

## Goal

The defect the audit office reported as AF-0020 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0020 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129`

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129`

Changing OpenGroup's 'quantifiable' argument from true to false survived, also when rerun with -Site. CloseGroup then marks the group Unquantifiable, and Quantify throws 'target of repeat operator is invalid', so a pattern such as (?<n>a)(?(<n>)b|c)+ would be refused. The other true on the line, mayBeEmpty, also survived; it decides how a lazy repetition of such a group is rewritten, and it has the same key.

Reproduction: the audit office's mutation test changed `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs line 129` as the evidence above describes (the mutant operator is `true`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs line 129`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
