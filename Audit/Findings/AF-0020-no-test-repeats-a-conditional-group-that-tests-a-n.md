---
id: AF-0020
title: No test repeats a conditional group that tests a named group
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:OpenNamedConditional-true:surviving-mutant
reproduction: mutation Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129:true
task: BL-1087
tasks: BL-1087
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0020 - No test repeats a conditional group that tests a named group

## Summary

High finding from the quality auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129`: No test repeats a conditional group that tests a named group.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129`

Changing OpenGroup's 'quantifiable' argument from true to false survived, also when rerun with -Site. CloseGroup then marks the group Unquantifiable, and Quantify throws 'target of repeat operator is invalid', so a pattern such as (?<n>a)(?(<n>)b|c)+ would be refused. The other true on the line, mayBeEmpty, also survived; it decides how a lazy repetition of such a group is rewritten, and it has the same key.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternWriter.cs:129:true -Member OpenNamedConditional -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (this -Site command was run)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
