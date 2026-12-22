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
completed: 2026-12-22
---
# BL-245 — Fix flaky test in Snip.Csvkit.Agate.UnitTests

## Goal

Every test in Snip.Csvkit.Agate.UnitTests passes in every run of the whole fast suite, not only when its project runs alone.

## Context

Found by BL-211's run on 2026-12-17 (lane 1, Windows, commit after 44508cc): `dotnet test --no-build --filter "TestCategory!=Integration"` over the solution reported `Failed: 1, Passed: 625` for Snip.Csvkit.Agate.UnitTests while other lanes were building; running that project alone straight after passed all 626. The failing test's name was not captured. Suspects: shared state between tests running method-level parallel (MSTestSettings.cs), time or culture read from the environment (the strptime/parsedatetime ports read dates), or a timeout under load. Start by running the project repeatedly under load to name the test.

## Acceptance criteria

- [x] The flaky test is named under Notes with the cause found.
- [x] The cause is fixed in the test or the code it tests, without retries or longer timeouts hiding it.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Seen by BL-230's run: ParseDateTimeConstantsPatternTests.Pattern_Sample_FindsPythonsMatch (CRE_DAY and CRE_SPECIAL rows) threw InvalidOperationException "Operations that change non-concurrent collections must have exclusive access" from ParseDateTimeConstants.Compiled (Dictionary set_Item, ParseDateTimeConstants.cs line 140): the data rows share one ParseDateTimeConstants and compile into its plain Dictionary in parallel.
- The flaky test is `ParseDateTimeConstantsPatternTests.Pattern_Sample_FindsPythonsMatch`, any row. Its rows share one static `ParseDateTimeConstants` and run in parallel (`MSTestSettings.cs`); `Compiled` filled a plain `Dictionary` on first use, and two first uses at once corrupted it.
- Already fixed on 2026-12-17 by BL-258 (b58ca0ae), which found the same fault on Windows CI: the cache is a `ConcurrentDictionary`, and `Compiled_ConcurrentFirstUse_ReturnsOneCorrectPatternPerName` guards it. This run changed no code.
- Reproduced on 2026-12-22 by reversing b58ca0ae's library change in this worktree, since restored: the pattern tests failed in 1 of 20 runs (row `CRE_MODIFIER`, "next week"), and BL-258's test failed too. With the fix, the whole project passed 30 of 30 runs, two at once.
- Users could not meet it: `AgateDate` and `AgateDateTime` each build their own constants, no static field was found holding one, and no csvkit library starts parallel work. So runs side by side in the MCP server or the API do not share the cache. `leapYears`, a plain list filled the same way, is not shared for the same reason.
- Searched for the same fault: the other csvkit static caches are concurrent (`IsoDates`), locked (`SqlFunctionRegistry`), per thread (`ParseDateTimeContextStack`) or filled only by the type initializer. A text search of the rest of the solution found none (jq's and Miller's regex caches are concurrent).

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 82c38259 8c21c307 afa6a2f6.
- 2026-12-22: Doing -> Done. The flake was ParseDateTimeConstants' pattern cache, already fixed by BL-258; reproduced without that fix, and 30 of 30 runs pass with it.
