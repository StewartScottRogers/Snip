---
id: BL-781
title: Keep an old query's results from ending wait in snip fuzzy
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSearch.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRounds.Results.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-23
completed:
---
# BL-781 — Keep an old query's results from ending wait in snip fuzzy

## Goal

In `snip fuzzy`, `change-query(x)+wait+accept` accepts from the results of `x`, however late the results of the query before it arrive.

## Context

`FzfFinderEventTests.RunAsync_WaitAfterAQueryChange_RunsTheRestOnTheNewResults` failed once in CI, on macOS (CI run of commit e73054dc): it got `src/main.rs`, the first item of the old list, in place of `src/lib.rs`. The same job passed on b9a19f41, and three repeats on Windows passed, so it is rare.
Read from the code, not yet reproduced: `FzfFinderSearch.ReceiveAsync` posts each result to the loop's queue. When the final result of the old query is already published or queued as the key runs `change-query`, `FzfMatcher.Reset(cancelRunning: true)` cannot take it back. `FzfFinderRounds.ShowResultsAsync` then sees `IsFinal` and calls `EndWait` without looking at which search the result belongs to, so the held actions run on the old list. A user can be given the wrong item.
A paused search, a cached result, `reload`, `change-nth` and `toggle-sort` also start searches, so telling searches apart by the query text alone may not be enough. Measure what the pinned fzf 0.76.0 does with a late old result before choosing: show it without ending the wait, or drop it.

## Acceptance criteria

- [ ] A unit test makes the old query's final result arrive after `change-query(lib)+wait+accept` has run, without relying on timing; it fails before the fix and gives `src/lib.rs` after it.
- [ ] Unit tests pin the same for `reload`, for a search asked for again with the same text, and for a paused search, where `wait` must still end.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ce1a9b45 025e812d f44ee569.
