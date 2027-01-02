---
id: AF-0026
title: No test notices when a PCRE2 class loses a range that starts at U+FFFF
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:WriteBody-le:surviving-mutant
reproduction: mutation Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128:<=
task: BL-1093
tasks: BL-1093
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0026 - No test notices when a PCRE2 class loses a range that starts at U+FFFF

## Summary

Medium finding from the quality auditor at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128`: No test notices when a PCRE2 class loses a range that starts at U+FFFF.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128`

Changing 'range.First <= LastBasic' to '<' survived. A class of several members with a range that starts at U+FFFF, such as [a\x{FFFF}], would no longer match that character. Medium, not High: U+FFFF is a noncharacter that ordinary text does not hold.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/Pcre2/CharacterClass.cs:128:<= -Member WriteBody -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
