---
id: BL-957
title: Make the terminal comparison with gdu not depend on when its progress line is cleared
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduProgressLine.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-957 — Make the terminal comparison with gdu not depend on when its progress line is cleared

## Goal

`Listing_AtATerminal_MatchesGdu` gives the same answer on every run, and still fails when `snip disk` clears its progress line where gdu 6.0.0 never does.

## Context

Integration run 51732861698 at 7501078f, Linux: the row `-o written.json t/a/one.txt` failed. snip wrote `\r\x1b[2K` before
`Error: scanning dir: exporting a file is not supported: ...` and gdu did not. The row passed in the Linux runs before it, and the commits since
the last one (2d3a87e4) change nothing in `Original/Gdu`. So the likely cause, not confirmed, is timing: whether the progress line has started when the error comes.
The job stays green with a failed test, but a merge to `master` needs a log without one.

Start at `GduProgressLine` and `GduTerminalDifferentialTests`. Measure many runs of both programs, on an idle and a busy machine, to see which of them varies.
If gdu always does one thing, snip must do it too. If gdu itself varies, the test may accept only the outputs that gdu was seen to give.

## Acceptance criteria

- [ ] The Notes say, with counts from repeated runs of each program, which of them varies and why.
- [ ] The row passes in at least 100 runs in a row on Linux, some of them on a busy machine; no test is skipped, retried or weakened beyond what gdu itself was seen to do.
- [ ] The other rows that end in an error at a terminal are checked for the same cause.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 7f8c08ce 0f8d26c2 d7ed0e7e f754234f.
