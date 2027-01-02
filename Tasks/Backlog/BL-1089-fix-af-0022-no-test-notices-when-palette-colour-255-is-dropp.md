---
id: BL-1089
title: Fix AF-0022: No test notices when palette colour 255 is dropped from a carried ANSI state
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1089 — Fix AF-0022: No test notices when palette colour 255 is dropped from a carried ANSI state

## Goal

The defect the audit office reported as AF-0022 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0022 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131`

Location: `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131`

Changing 'colour is >= 0 and <= byte.MaxValue' to '< byte.MaxValue' survived. ToSequence would then write no code for colour 255, a valid 256-colour index. FzfFilterItem.WithColourState puts ToSequence's text in front of each field, so a line coloured with ESC[38;5;255m would lose that colour in later fields.

Reproduction: the audit office's mutation test changed `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs line 131` as the evidence above describes (the mutant operator is `<=`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs line 131`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
