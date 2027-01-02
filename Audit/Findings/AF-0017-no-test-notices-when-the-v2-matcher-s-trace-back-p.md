---
id: AF-0017
title: No test notices when the v2 matcher's trace back picks other matched positions
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:PrefersMatch-gt:surviving-mutant
reproduction: mutation Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272:>
task: BL-1084
tasks: BL-1084
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0017 - No test notices when the v2 matcher's trace back picks other matched positions

## Summary

High finding from the quality auditor at `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272`: No test notices when the v2 matcher's trace back picks other matched positions.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272`

Changing 'this.consecutives[cell + this.width + 1] > 0' to '>= 0' survived every test. It is not equivalent: a brute-force comparison of a scratch copy over all texts of up to 7 characters from 'ab_B /' and 8 queries gave 521 differences in 2,687,376 matches under the default scheme, 324 under path and 171 under history. For text 'aaab b' and query 'ab' the match changes from start 0, positions [0,5] to start 2, positions [2,5]. Those positions are the characters fzf highlights.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary/FuzzyMatchV2.cs:272:> -Member PrefersMatch -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
