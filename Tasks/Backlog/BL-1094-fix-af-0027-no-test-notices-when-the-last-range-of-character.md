---
id: BL-1094
title: Fix AF-0027: No test notices when the last range of characters gets no Unicode category
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1094 — Fix AF-0027: No test notices when the last range of characters gets no Unicode category

## Goal

The defect the audit office reported as AF-0027 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0027 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154`

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154`

Changing 'next <= CharacterSet.LastCodePoint + 1' to '<' survived. The loop would end before it adds the last run of characters, the one that ends at U+10FFFF, so \p{Cn} and \p{C} under -P would not match them. Medium, not High: those are noncharacters that ordinary text does not hold.

Reproduction: the audit office's mutation test changed `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs line 154` as the evidence above describes (the mutant operator is `<=`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs line 154`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
