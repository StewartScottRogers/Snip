---
id: AF-0021
title: No test notices when a \Q quotation ends at any character before a capital E
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:Quote-and:surviving-mutant
reproduction: none
task: BL-1088
tasks: BL-1088
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0021 - No test notices when a \Q quotation ends at any character before a capital E

## Summary

High finding from the quality auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:246`: No test notices when a \Q quotation ends at any character before a capital E.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:246`

The second && on the line survived: 'reader.Peek() == '\\' && reader.Peek(1) == 'E'' changed to '||'. The quotation would then end at any backslash, or at any character followed by E, and two characters would be skipped. For example \QaEb\E would no longer match the text aEb. The three \Q tests (\Qa.\Eb, \Qa.b, \Q$) hold neither an inner backslash nor an E in the quoted text. reproduction.mutation is left out on purpose: -Site takes only the first && on the line, a different mutant, which was killed when I ran it, so a -Site rerun would close this finding wrongly.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Library Snip.Jq.Builtins.Strings.UnitLibrary -MaxMutants 25 -Seed 944196 -ExcludeBaselineFailures -TimeoutSeconds 180
```

- Expected: JqPatternEscapes.cs:246 && is killed.
- Actual: survived Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:246 &&, mutated to: while (!reader.AtEnd && !(reader.Peek() == '\\' || reader.Peek(1) == 'E'))

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
