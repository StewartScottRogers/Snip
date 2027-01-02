---
id: AF-0024
title: No test pins which overflow error a duration of exactly 2147483647 days gives
auditor: quality
severity: Medium
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:ToDelta-gt:surviving-mutant
reproduction: mutation Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89:>
task: BL-1091
tasks: BL-1091
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0024 - No test pins which overflow error a duration of exactly 2147483647 days gives

## Summary

Medium finding from the quality auditor at `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89`: No test pins which overflow error a duration of exactly 2147483647 days gives.

## Evidence

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89`

Changing 'days > int.MaxValue' to '>=' survived. At exactly 2147483647 days the error text would change from 'days=2147483647; must have magnitude <= 999999999' to 'Python int too large to convert to C int'. Medium, not High: only one exact value is affected, and it is an OverflowError either way.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/Inference/PythonTimeDeltaSeconds.cs:89:> -Member ToDelta -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
