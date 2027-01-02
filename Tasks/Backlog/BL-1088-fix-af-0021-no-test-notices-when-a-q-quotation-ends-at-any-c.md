---
id: BL-1088
title: Fix AF-0021: No test notices when a \Q quotation ends at any character before a capital E
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1088 — Fix AF-0021: No test notices when a \Q quotation ends at any character before a capital E

## Goal

The defect the audit office reported as AF-0021 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0021 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:246`

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:246`

The second && on the line survived: 'reader.Peek() == '\\' && reader.Peek(1) == 'E'' changed to '||'. The quotation would then end at any backslash, or at any character followed by E, and two characters would be skipped. For example \QaEb\E would no longer match the text aEb. The three \Q tests (\Qa.\Eb, \Qa.b, \Q$) hold neither an inner backslash nor an E in the quoted text. reproduction.mutation is left out on purpose: -Site takes only the first && on the line, a different mutant, which was killed when I ran it, so a -Site rerun would close this finding wrongly.

Reproduction: the finding's reproduction runs an audit office tool, which a lane may not run; the audit office reruns it on the re-audit. Prove the fix with a test instead.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] A fast test fails on the code as the evidence above describes it and passes after the fix; Notes name the test.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
