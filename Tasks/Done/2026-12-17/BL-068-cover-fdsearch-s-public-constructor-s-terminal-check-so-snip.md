---
id: BL-068
title: Cover FdSearch's public constructor's terminal check so Snip.Fd.UnitLibrary meets the coverage gate
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-068 — Cover FdSearch's public constructor's terminal check so Snip.Fd.UnitLibrary meets the coverage gate

## Goal

`Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary` reports no failing member: the `() => !Console.IsOutputRedirected` lambda that FdSearch's public constructor passes on is covered.

## Context

Found by BL-057's quality run on 2026-12-17: `<>c.<.ctor>b__11_0()` at Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs:53 (line 52 before BL-057 added a using) has 0% line coverage, so it fails the 100% line gate. It predates BL-057 (BL-045 added the colour decision). Either cover it from FdSearchTests (a search through the public constructor that asks whether output is a terminal) or move the terminal check behind a seam that a test can reach.

## Acceptance criteria

- [x] `Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary` reports 0 failing members.
- [x] dotnet build is clean and the fast tests pass.

## Notes

- Moved the `() => !Console.IsOutputRedirected` lambda into `FdSearch.StandardOutputIsTerminal()` (internal static) and tested it directly in FdSearchTests, rather than covering it through a colour-auto search: that path only reaches the lambda when NO_COLOR is unset in the test host, so its coverage would depend on the environment.
- Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary: 0 failing members. dotnet build: 0 warnings, 0 errors; fast tests green. The test reads only Console state, so it is platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 13491826 5ea3895a.
- 2026-12-17: Doing -> Done. FdSearch's terminal check is a named method covered by FdSearchTests; Snip.Fd.UnitLibrary has 0 failing quality members
