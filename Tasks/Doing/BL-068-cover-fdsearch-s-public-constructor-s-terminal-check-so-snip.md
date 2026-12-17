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
completed:
---
# BL-068 — Cover FdSearch's public constructor's terminal check so Snip.Fd.UnitLibrary meets the coverage gate

## Goal

`Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary` reports no failing member: the `() => !Console.IsOutputRedirected` lambda that FdSearch's public constructor passes on is covered.

## Context

Found by BL-057's quality run on 2026-12-17: `<>c.<.ctor>b__11_0()` at Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs:53 (line 52 before BL-057 added a using) has 0% line coverage, so it fails the 100% line gate. It predates BL-057 (BL-045 added the colour decision). Either cover it from FdSearchTests (a search through the public constructor that asks whether output is a terminal) or move the terminal check behind a seam that a test can reach.

## Acceptance criteria

- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary` reports 0 failing members.
- [ ] dotnet build is clean and the fast tests pass.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 13491826 5ea3895a.
