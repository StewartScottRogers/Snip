---
id: BL-518
title: Make the fzf matcher's five-second test independent of machine load
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Session.UnitTests/Matching/FzfMatcherTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-518 — Make the fzf matcher's five-second test independent of machine load

## Goal

FzfMatcherTests.Reset_HundredThousandItemsAndAChangedQuery_FinishesWithinFiveSeconds fails only when the matcher itself is slow, not when the machine is busy.

## Context

The test asserts under 5 seconds of wall time for two queries over 100,000 items. On 2026-12-22, with ten agents building on one PC, it took 7.5 s and 9 s in two full fast runs; its project passed alone both times. Neither change under test touched fzf. Raising the limit would hide a real slowdown, so measure something load does not change (for example items scored, chunks rescanned, or time against a baseline taken in the same run).

## Acceptance criteria

- [x] The test passes five times in a row while every processor is busy, and the measured result is under Notes.
- [x] It still fails when the matcher is made to rescan the list needlessly; the deliberate break tried is under Notes and not committed.
- [x] The checks on both queries' results stay as strict as they are now.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- The test (renamed `Reset_HundredThousandItemsAndAChangedQuery_ReadsNoItemNeedlesslyWithinFiveSecondsOfProcessorTime`) counts the item reads of each query, at most two per item (one to match, one to count the total), and holds the process's processor time, not elapsed time, to the same five seconds. `[DoNotParallelize]` keeps other tests' processor time out of it.
- Busy runs, 2026-12-22: the whole test project five times in a row, all 22 processors at 100% in a sample before each run and after the last (the other agents' load, plus two busy loops pinned to processors 20 and 21, which were otherwise idle). All five passed: 200,000 reads per query each time; 953, 812, 766, 1000 and 1047 ms of processor time.
- Five earlier runs under heavier contention (22 unpinned busy loops, processors 20 and 21 idle) also passed: the test took 3 to 14 s elapsed and 906 to 2250 ms of processor time. So processor time still varies with load, by about three times, and stayed under half the limit.
- Deliberate breaks tried in `FzfMatchScan.ScanNextChunk`, not committed: matching every chunk twice failed on 300,000 reads against 200,000; reading each item once but matching it 30 more times failed on 12.1 s of processor time.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: bebb92bd 4d3ec998 96a02545 afa6a2f6.
- 2026-12-22: Doing -> Done. The fzf matcher's 100,000-item test counts item reads and processor time, so a busy machine no longer fails it.
