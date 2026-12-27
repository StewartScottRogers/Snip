---
id: BL-856
title: Match a large Go regular expression in Snip.GoRegex about as fast as Go does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/GoRegex/Snip.GoRegex.UnitLibrary, Shared/GoRegex/Snip.GoRegex.UnitTests, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0458-go-regular-expressions-find-a-match-before-they-note-groups-and-threads-share-what-they-noted.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-856 — Match a large Go regular expression in Snip.GoRegex about as fast as Go does

## Goal

A pattern of tens of thousands of instructions is matched by `Snip.GoRegex` in a time near Go's.

## Context

Found by BL-671. An `-X` file of 1,000 lines `(a*)*(a|a)*(a+)+b`, over 300 directories of about 60 letters `a`, took gdu 6.0.0 0.5 seconds and `snip disk` 60 (Release, on a busy computer). 3,000 times `(.*a)` in one line took 0.2 and 4.4 seconds. The time is in proportion to text and program, as `Snip.GoRegex.UnitLibrary/CLAUDE.md` asks, so nothing hangs, but the factor is over a hundred. Start by finding where the time goes in `GoRegexMachine`. Miller uses the same library.

## Acceptance criteria

- [x] The Notes hold what the time was spent on, and both cases above measured against gdu before and after.
- [x] The first case takes at most ten times as long as gdu in a Release build on the same computer, or the Notes say with a measurement why it cannot.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` was widened by the ADR and its row in the index.
- Where the time went: in copying. Every thread had its own copy of every group's two positions, over 24 KB for the 3,000 groups of the first
  case. Found by matching the same patterns with `(?:...)` in place of `(...)`, in one process and a Release build: 60 letters `a` took 910 ms with groups and
  10 ms without, and a path took 10.3 and 0.15 ms; 3,000 times `(.*a)` took 9.2 and 0.12 ms. gdu only asks for a match, so Go notes no groups for it.
- Measured on Windows with Release builds (managed, not native), 300 directories with names of 56 letters `a` and a few more letters and digits, `-npc -X FILE DIR`, the programs one
  after the other in each round, on a computer that seven other lanes used. Every listing was the same. In seconds, all rounds, the last two of them
  with the old build in turn; the scan was given as `tree` and as `.\tree`:

  | Case | gdu 6.0.0 | snip before | snip after |
  |---|---|---|---|
  | 1,000 lines, `tree` | 2.46 3.88 12.84 1.23 1.00 6.53 | 28.53 39.41 | 1.29 1.03 1.93 1.02 0.90 3.23 |
  | 1,000 lines, `.\tree` | 1.46 2.30 1.66 1.34 2.96 1.14 | 36.19 49.97 | 1.45 2.04 1.12 1.20 1.05 1.24 |
  | 3,000 times `(.*a)`, `tree` | 0.12 0.11 0.19 0.13 0.43 0.22 | 7.42 6.08 | 0.74 0.71 0.98 0.84 1.08 0.92 |
  | 3,000 times `(.*a)`, `.\tree` | 0.24 1.57 0.14 0.28 0.24 20.03 | 8.56 8.52 | 1.09 6.50 0.89 0.89 1.39 3.55 |

  An earlier single run on a quieter moment gave gdu 0.34 and the old snip 25.49 for the first case with `.\tree`; against that 0.34 the best new time, 1.05, is
  three times as long. In the second case the match itself is 0.2 ms, so what is left is mostly starting snip and compiling the pattern.
- Small patterns, best of ten slices in one process, two rounds: those of ordinary use take the same or down to half the time. `(a){1000}`, which notes a
  group at every step, went from 27 to 36 ms for 1,000 letters, and 18 nested groups that match every letter from 1.5 to 2.7 ms.
- A match did not look at a cancellation before and does not now: `snip disk` and `snip data` look between two matches. The time a match can take is bounded
  by text times program. Looking inside one would need a new public member of `CompiledGoRegex`.
- Measured again after `Explore` was split to pass the complexity gate, three rounds on a heavily loaded computer (times swung up to
  100 s for gdu too), every listing the same. Seconds for 1,000 lines: gdu 109.78 1.46 10.03 (`.\tree`) and 0.80 4.30 2.15 (`tree`);
  snip 3.03 2.41 8.00 and 45.01 2.46 2.54. By the median of each, snip takes between a third and three times as long as gdu.
- Hostile patterns: tests hold a match with thousands of groups to under 16 MB of allocation, a repeated match of many groups that finds
  nothing to under 10 KB, and a pattern with exponentially many states to being answered.
- Nothing else was found to file or to note in `KnownDifferences.txt`.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 9b1f126e 06466881 96de3cbe.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 9b1f126e 06466881 96de3cbe.
- 2026-12-26: Doing -> Done. Delivered: a program with many groups finds a match before noting them, and threads share their notes (ADR-0458).
