---
id: AF-0027
title: No test notices when the last range of characters gets no Unicode category
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:ScanCategories-le:surviving-mutant
reproduction: mutation Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154:<=
task: BL-1094
tasks: BL-1094
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0027 - No test notices when the last range of characters gets no Unicode category

## Summary

Medium finding from the quality auditor at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154`: No test notices when the last range of characters gets no Unicode category.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154`

Changing 'next <= CharacterSet.LastCodePoint + 1' to '<' survived. The loop would end before it adds the last run of characters, the one that ends at U+10FFFF, so \p{Cn} and \p{C} under -P would not match them. Medium, not High: those are noncharacters that ordinary text does not hold.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/Pcre2Characters.cs:154:<= -Member ScanCategories -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
