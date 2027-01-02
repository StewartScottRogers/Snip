---
id: AF-0018
title: No test notices when an empty capture at offset 0 is written as null instead of an empty string
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:EmptyCapture-lt:surviving-mutant
reproduction: mutation Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51:<
task: BL-1085
tasks: BL-1085
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0018 - No test notices when an empty capture at offset 0 is written as null instead of an empty string

## Summary

High finding from the quality auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51`: No test notices when an empty capture at offset 0 is written as null instead of an empty string.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51`

Changing 'offset < 0 ? JqValue.Null : new JqString(string.Empty)' to 'offset <= 0' survived. A group that matched no text at the start of the input, as in match("()a") on "a", would be written with "string":null instead of "string":"". The tests cover an empty capture at offset 1 and captures that took no part at offset -1, but none at offset 0 that checks the string. This changes the JSON a user gets from match and capture.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqMatchObjects.cs:51:< -Member EmptyCapture -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
