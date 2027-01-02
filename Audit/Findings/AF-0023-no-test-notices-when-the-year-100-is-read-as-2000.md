---
id: AF-0023
title: No test notices when the year 100 is read as 2000
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:BirthdayEpochYear-lt:surviving-mutant
reproduction: mutation Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453:<
task: BL-1090
tasks: BL-1090
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0023 - No test notices when the year 100 is read as 2000

## Summary

High finding from the quality auditor at `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453`: No test notices when the year 100 is read as 2000.

## Evidence

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453`

Changing 'yr < 100 ? yr + 1900 : yr' to 'yr <= 100' survived. The year 100 would gain 1900 and become 2000. I found no test with the year 100, so the upper edge of the two-digit-year rule is unpinned, and a wrong date would reach csvkit's output.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453:< -Member BirthdayEpochYear -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
