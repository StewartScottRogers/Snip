---
id: BL-356
title: Add the live matcher and selection to Snip.Fzf.Session: results, cursor, marks and track
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-354, BL-393]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Matching, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Selection, Original/Fzf/Snip.Fzf.Session.UnitTests/Matching, Original/Fzf/Snip.Fzf.Session.UnitTests/Selection]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-356 — Add the live matcher and selection to Snip.Fzf.Session: results, cursor, marks and track

## Goal

`FzfMatcher` produces the ordered, ranked result list for the current query over a growing item store, cancelling and restarting when the query changes or items arrive, and `FzfSelection` holds the cursor, the multi-select marks, `--track` and `--id-nth`, so the Actions and Render parts work on one model.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate `src/matcher.go`, `src/merger.go`, `src/pattern.go` (its cache of results per query prefix), `src/cache.go` and `src/result.go` over `FzfQuery` and `FzfRanking`: results sorted by rank unless `--no-sort`, `--tac` and `--tiebreak` honoured, match positions kept for the highlight, the `--disabled` and `--no-extended` modes, `--sync`, a result list that can be read as a stable snapshot while the next run starts, and a counter of matched and total items and of marks for the info line. Selection: cursor index (with `--cycle` wrap decided by the caller), toggle, `--multi` limit (`-m N`), select-all and deselect-all, marks surviving a re-match by item index, `--track` and `--id-nth` keeping the cursor on the same item when results change. Expose events (results changed, matcher idle) the loop awaits. Measure the cursor's placement after a query change on the pinned fzf under a pseudo-terminal (ADR-0161).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Session.UnitTests/Matching` pin: the same ranked order as the headless filter for every query in Fzf.md's Filter mode table, results shrinking as the query grows, restart on a query change mid-run, items added while matching, `--no-sort`, `--tac`, `--disabled`, and the counts.
- [ ] Tests in `.../Selection` pin cursor movement limits, marks across a re-match, the `-m 2` limit, `--track` and `--id-nth`.
- [ ] A test runs the matcher over 100,000 generated items and a changed query in under five seconds on the fast-test machine (record the measured time in the log).
- [ ] `dotnet build Snip.Fzf.Session.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Session.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Threading.Channels` or a lock-free snapshot for chunked items, `System.Threading.CancellationToken`, `Parallel` is not needed (fzf's matcher is chunked; measure whether one task per core pays before copying it). Cancellation and ordering are fzf's own behaviour, hand-built.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 425b747e 24050faa c0e4b499 ecd494a0.
