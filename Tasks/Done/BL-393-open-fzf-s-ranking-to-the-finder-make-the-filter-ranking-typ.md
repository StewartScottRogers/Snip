---
id: BL-393
title: Open fzf's ranking to the finder: make the Filter ranking types public
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfRanking.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfRankedItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterSettings.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfMatchOrder.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfRankingTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-393 — Open fzf's ranking to the finder: make the Filter ranking types public

## Goal

The Session part can rank matches exactly as `--filter` does: `FzfRanking`, `FzfRankedItem`, `FzfFilterItem` and `FzfFilterSettings` are public with XML documentation, and nothing about their behaviour changes.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). ADR-0049 ranks by the backtraced match; those types are `internal` today, so a new library cannot use them. Make them public (a rename or a small reshaping to a clean public surface is fine if the existing tests still pass unchanged). Do not add `InternalsVisibleTo` for the new library: the gates and ADR-0004 prefer a real API.

## Acceptance criteria

- [x] The four types are `public` with XML documentation on every public member, and `FzfFilterTests` and `FzfRankingTests` pass without a change to any expectation.
- [x] Differential behaviour is untouched: `dotnet test Original/Fzf --filter "TestCategory!=Integration"` is green.
- [x] `dotnet build Snip.Fzf.Filter.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

## Log

- 2026-12-18: Created.
- 2026-12-18: FzfRanking, FzfRankedItem, FzfFilterItem and FzfMatchOrder made public (FzfFilterSettings already was), every public member documented and its arguments guarded with ArgumentNullException.ThrowIfNull; no behaviour change. FzfRankingTests gained tests of Compare, Points and the null guards; existing expectations untouched. All five fzf UnitTests projects green; Measure-CodeQuality -Library Snip.Fzf.Filter.UnitLibrary reports 0 failing members.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4f2366e4 a04510cd a510d178.
- 2026-12-18: Doing -> Done. Ranking types public and documented; fzf tests and gates green
