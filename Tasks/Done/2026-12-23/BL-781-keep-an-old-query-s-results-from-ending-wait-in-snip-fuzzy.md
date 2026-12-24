---
id: BL-781
title: Keep an old query's results from ending wait in snip fuzzy
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSearch.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRounds.Results.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Matching/FzfMatcher.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Matching/FzfResultsChanged.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection/FzfSelection.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Session.UnitTests, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-781 — Keep an old query's results from ending wait in snip fuzzy

## Goal

In `snip fuzzy`, `change-query(x)+wait+accept` accepts from the results of `x`, however late the results of the query before it arrive.

## Context

`FzfFinderEventTests.RunAsync_WaitAfterAQueryChange_RunsTheRestOnTheNewResults` failed once in CI, on macOS (CI run of commit e73054dc): it got `src/main.rs`, the first item of the old list, in place of `src/lib.rs`. The same job passed on b9a19f41, and three repeats on Windows passed, so it is rare.
Read from the code, not yet reproduced: `FzfFinderSearch.ReceiveAsync` posts each result to the loop's queue. When the final result of the old query is already published or queued as the key runs `change-query`, `FzfMatcher.Reset(cancelRunning: true)` cannot take it back. `FzfFinderRounds.ShowResultsAsync` then sees `IsFinal` and calls `EndWait` without looking at which search the result belongs to, so the held actions run on the old list. A user can be given the wrong item.
A paused search, a cached result, `reload`, `change-nth` and `toggle-sort` also start searches, so telling searches apart by the query text alone may not be enough. Measure what the pinned fzf 0.76.0 does with a late old result before choosing: show it without ending the wait, or drop it.

## Acceptance criteria

- [x] A unit test makes the old query's final result arrive after `change-query(lib)+wait+accept` has run, without relying on timing; it fails before the fix and gives `src/lib.rs` after it.
- [x] Unit tests pin the same for `reload`, for a search asked for again with the same text, and for a paused search, where `wait` must still end.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary passes every gate.

## Notes

The cause read from the code was right: tests that hold the searches (`HeldSearches`, `FzfFinderLateResultTests`) and put the old final result between the key and the new search gave the old list's item before the fix. Under `script` on Linux the build before the fix gave it in 1 of 60 runs, the fixed build in 0 of 300.

fzf 0.76.0 has the same fault and accepts it in a source comment: 1 of 400 runs for `m` then `change-query(lib)+wait+accept`, and 3 of 3 for `reload` just after typing on 3,000,000 lines. ADR-0325 records why `snip fuzzy` does not follow it.

Same cause, also fixed: `load`, `zero`, `one` and `result-final` raised for a partial or old list once reading had ended; the tracked item (`--track --id-nth`) taken from the old list during `reload` and `reload-sync`; marks dropped by the old matches after `change-with-nth`.

Two more faults of `wait`, not timing: `search(lib)`, then `change-query(lib)+wait` waited for ever, and `search(...)+wait` and `transform-search(...)+wait` did not wait. fzf does neither.

Compared with fzf on Linux under `script`, one run each, equal in what is printed: `change-query` (once, twice, back to the first text, no match), `search`, `transform-search`, `disable-search`, `enable-search`, `toggle-search`, `toggle-sort`, `change-nth`, `exclude`, a hidden input, a query cut at 1,000 characters, `reload-sync`, and tracked `reload` and `reload-sync`. Only unit tests cover: abort, cancel and keys during the wait, `become` and `execute` after it, `--select-1`, `--exit-0`, a cached result, an empty list and a list still being read. `--filter` does not use the finder.

The number of `result` events was not always the same: BL-793. The cursor's row when a tracked item is gone: BL-792.

Touches widened to the Session library, because only the matcher can say which search a result answers, and to the documents that said otherwise; no task in Doing named them.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ce1a9b45 025e812d f44ee569.
- 2026-12-23: Doing -> Done. snip fuzzy ends wait only with the results of the search asked for last, so change-query(x)+wait+accept accepts from the results of x however late the old ones arrive
