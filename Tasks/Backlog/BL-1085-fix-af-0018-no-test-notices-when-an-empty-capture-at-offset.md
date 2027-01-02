---
id: BL-1085
title: Fix AF-0018: No test notices when an empty capture at offset 0 is written as null instead of an empty string
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1085 — Fix AF-0018: No test notices when an empty capture at offset 0 is written as null instead of an empty string

## Goal

The defect the audit office reported as AF-0018 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0018 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51`

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51`

Changing 'offset < 0 ? JqValue.Null : new JqString(string.Empty)' to 'offset <= 0' survived. A group that matched no text at the start of the input, as in match("()a") on "a", would be written with "string":null instead of "string":"". The tests cover an empty capture at offset 1 and captures that took no part at offset -1, but none at offset 0 that checks the string. This changes the JSON a user gets from match and capture.

Reproduction: the audit office's mutation test changed `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs line 51` as the evidence above describes (the mutant operator is `<`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs line 51`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
