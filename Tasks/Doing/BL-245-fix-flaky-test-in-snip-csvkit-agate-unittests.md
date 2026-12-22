---
id: BL-245
title: Fix flaky test in Snip.Csvkit.Agate.UnitTests
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-245 — Fix flaky test in Snip.Csvkit.Agate.UnitTests

## Goal

Every test in Snip.Csvkit.Agate.UnitTests passes in every run of the whole fast suite, not only when its project runs alone.

## Context

Found by BL-211's run on 2026-12-17 (lane 1, Windows, commit after 44508cc): `dotnet test --no-build --filter "TestCategory!=Integration"` over the solution reported `Failed: 1, Passed: 625` for Snip.Csvkit.Agate.UnitTests while other lanes were building; running that project alone straight after passed all 626. The failing test's name was not captured. Suspects: shared state between tests running method-level parallel (MSTestSettings.cs), time or culture read from the environment (the strptime/parsedatetime ports read dates), or a timeout under load. Start by running the project repeatedly under load to name the test.

## Acceptance criteria

- [ ] The flaky test is named under Notes with the cause found.
- [ ] The cause is fixed in the test or the code it tests, without retries or longer timeouts hiding it.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

- Seen by BL-230's run: ParseDateTimeConstantsPatternTests.Pattern_Sample_FindsPythonsMatch (CRE_DAY and CRE_SPECIAL rows) threw InvalidOperationException "Operations that change non-concurrent collections must have exclusive access" from ParseDateTimeConstants.Compiled (Dictionary set_Item, ParseDateTimeConstants.cs line 140): the data rows share one ParseDateTimeConstants and compile into its plain Dictionary in parallel.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 82c38259 8c21c307 afa6a2f6.
