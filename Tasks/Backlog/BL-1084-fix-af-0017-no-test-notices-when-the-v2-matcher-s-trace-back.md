---
id: BL-1084
title: Fix AF-0017: No test notices when the v2 matcher's trace back picks other matched positions
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1084 — Fix AF-0017: No test notices when the v2 matcher's trace back picks other matched positions

## Goal

The defect the audit office reported as AF-0017 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0017 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272`

Location: `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272`

Changing 'this.consecutives[cell + this.width + 1] > 0' to '>= 0' survived every test. It is not equivalent: a brute-force comparison of a scratch copy over all texts of up to 7 characters from 'ab_B /' and 8 queries gave 521 differences in 2,687,376 matches under the default scheme, 324 under path and 171 under history. For text 'aaab b' and query 'ab' the match changes from start 0, positions [0,5] to start 2, positions [2,5]. Those positions are the characters fzf highlights.

Reproduction: the audit office's mutation test changed `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs line 272` as the evidence above describes (the mutant operator is `>`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs line 272`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
