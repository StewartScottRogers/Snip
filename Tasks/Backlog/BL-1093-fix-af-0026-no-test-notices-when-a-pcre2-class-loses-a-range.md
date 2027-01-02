---
id: BL-1093
title: Fix AF-0026: No test notices when a PCRE2 class loses a range that starts at U+FFFF
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1093 — Fix AF-0026: No test notices when a PCRE2 class loses a range that starts at U+FFFF

## Goal

The defect the audit office reported as AF-0026 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0026 (Medium, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128`

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128`

Changing 'range.First <= LastBasic' to '<' survived. A class of several members with a range that starts at U+FFFF, such as [a\x{FFFF}], would no longer match that character. Medium, not High: U+FFFF is a noncharacter that ordinary text does not hold.

Reproduction: the audit office's mutation test changed `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs line 128` as the evidence above describes (the mutant operator is `<=`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs line 128`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
