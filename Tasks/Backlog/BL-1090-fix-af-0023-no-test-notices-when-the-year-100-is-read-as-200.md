---
id: BL-1090
title: Fix AF-0023: No test notices when the year 100 is read as 2000
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1090 — Fix AF-0023: No test notices when the year 100 is read as 2000

## Goal

The defect the audit office reported as AF-0023 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0023 (High, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453`

Location: `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs:453`

Changing 'yr < 100 ? yr + 1900 : yr' to 'yr <= 100' survived. The year 100 would gain 1900 and become 2000. I found no test with the year 100, so the upper edge of the two-digit-year rule is unpinned, and a wrong date would reach csvkit's output.

Reproduction: the audit office's mutation test changed `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs line 453` as the evidence above describes (the mutant operator is `<`), and every test still passed. Check it by hand, not with the audit tools: make that one change, run the library's `.UnitTests` project, see a test fail, and revert the change. The audit office reruns its mutation test on the re-audit.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] With the mutant the evidence describes applied by hand at `Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Types/ParseDateTime/Calendar/ParseDateTimeCalendarDates.cs line 453`, at least one fast test fails, and with it reverted they all pass; Notes name the test that kills it.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
