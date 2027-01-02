---
id: BL-1086
title: Fix AF-0019: No test notices when @urid accepts an escape with one bad hex digit
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1086 — Fix AF-0019: No test notices when @urid accepts an escape with one bad hex digit

## Goal

The defect the audit office reported as AF-0019 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0019 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55`

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55`

Changing 'high < 0 || low < 0' to '&&' survived. With a bad first digit the byte becomes (byte)((-1 << 4) | low), 0xF0 to 0xFF, which a later UTF-8 check usually refuses. It does not when valid continuation bytes follow: '%z0%9F%98%80' would decode to an emoji instead of failing with 'is not a valid uri encoding'. The tests' bad escapes (%zz, %2, %41%) fail either way, so an input jq refuses could be accepted unnoticed.

Reproduction: the audit office's mutation test changed `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs line 55` as the evidence above describes (the mutant operator is `||`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs line 55`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
