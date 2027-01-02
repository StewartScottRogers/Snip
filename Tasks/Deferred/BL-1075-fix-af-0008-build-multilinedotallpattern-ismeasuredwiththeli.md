---
id: BL-1075
title: Fix AF-0008: Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed accepts any refusal
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1075 — Fix AF-0008: Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed accepts any refusal

## Goal

The defect the audit office reported as AF-0008 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0008 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs:86`

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs:86`

The only assertion is Assert.IsNotNull(Refusal(...RegexSizeLimit = 100)). Refusal returns the text of any RipgrepPatternException, so a parse error or any other refusal passes, and nothing shows that the line feed was counted. The neighbouring Build_RegexSizeLimit_DecidesWhatIsTooLarge asserts the exact text 'rg: compiled regex exceeds size limit of {limit}'.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs -Pattern 'Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed' -Context 0,1
```

- Expected: The size-limit message is asserted exactly, beside a pattern that is accepted without the line feed.
- Actual: Assert.IsNotNull(Refusal(Options(".$") with { Multiline = true, MultilineDotAll = true, RegexSizeLimit = 100 }));

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
