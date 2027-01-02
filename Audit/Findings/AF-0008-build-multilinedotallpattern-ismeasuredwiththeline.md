---
id: AF-0008
title: Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed accepts any refusal
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs:Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed:weak-assertion
reproduction: none
task: BL-1075
tasks: BL-1075
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0008 - Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed accepts any refusal

## Summary

Low finding from the quality auditor at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs:86`: Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed accepts any refusal.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs:86`

The only assertion is Assert.IsNotNull(Refusal(...RegexSizeLimit = 100)). Refusal returns the text of any RipgrepPatternException, so a parse error or any other refusal passes, and nothing shows that the line feed was counted. The neighbouring Build_RegexSizeLimit_DecidesWhatIsTooLarge asserts the exact text 'rg: compiled regex exceeds size limit of {limit}'.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests/PatternLimitsTests.cs -Pattern 'Build_MultilineDotAllPattern_IsMeasuredWithTheLineFeed' -Context 0,1
```

- Expected: The size-limit message is asserted exactly, beside a pattern that is accepted without the line feed.
- Actual: Assert.IsNotNull(Refusal(Options(".$") with { Multiline = true, MultilineDotAll = true, RegexSizeLimit = 100 }));

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
