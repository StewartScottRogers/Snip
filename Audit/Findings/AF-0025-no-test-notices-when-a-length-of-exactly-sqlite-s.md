---
id: AF-0025
title: No test notices when a length of exactly SQLite's limit is refused
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:RequireLength-gt:surviving-mutant
reproduction: mutation Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50:>
task: BL-1092
tasks: BL-1092
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0025 - No test notices when a length of exactly SQLite's limit is refused

## Summary

Medium finding from the quality auditor at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50`: No test notices when a length of exactly SQLite's limit is refused.

## Evidence

Location: `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50`

Changing 'length > LengthLimit' to '>=' survived. A length of exactly the limit would be refused with 'string or blob too big'. ZeroblobFunctionTests checks only 1000000001, one past the limit. Medium, not High: only the one boundary value is affected.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs:50:> -Member RequireLength -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
