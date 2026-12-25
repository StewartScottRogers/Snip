---
id: BL-957
title: Make the terminal comparison with gdu not depend on when its progress line is cleared
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisFileTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Documentation/Planning/Decisions/ADR-0414-snip-disk-shows-gdu-s-progress-line-at-a-terminal.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduProgressLine.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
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

- [x] The Notes say, with counts from repeated runs of each program, which of them varies and why.
- [x] The row passes in at least 100 runs in a row on Linux, some of them on a busy machine; no test is skipped, retried or weakened beyond what gdu itself was seen to do.
- [x] The other rows that end in an error at a terminal are checked for the same cause.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for each library changed.

## Notes

**snip varied, gdu did not.** Both programs ran directly at a pseudo-terminal in a Linux container (22 processors), each case 100 times with 4
at once and 200 times with 88 at once. gdu 6.0.0 wrote one and the same output in all 1,800 runs. snip before this task did so with 4 at once; with 88 at once:

| Case | snip's runs of 200 that showed a progress line gdu does not show |
|---|---|
| `-o written.json t/a/one.txt` | 112 |
| `-o written.json nosuch` | 11 |
| `-n nosuch` | 24 |
| `-n -f nosuch.json` | 4 |
| `-n -f t`, `-n -f empty.yaml` | none; only its reading line repeated, as gdu's does after 100 ms (2 and 5 runs) |

Why: gdu looks at the roots, refuses a file as the root of an export and opens the `-f` file before it starts a line (`App.Run` and `AnalyzePath` in its
source). snip did these inside the work the line covers, so the line appeared when they took 100 ms. The test takes scan lines out of what it
compares, but not the blanking after them, which is the `\r\x1b[2K` CI saw.

Now snip does them first. All the cases above, and names with an escape character for BL-940's quoting (also after a line was shown), gave
gdu's output in 100 runs with 4 at once and 200 with 88 at once, but for that repeated line (1 run). The test itself is unchanged.

`touches` was widened for opening the `-f` file apart from reading it, and for ADR-0414; no other task in Doing names these files. A read that fails once
the file is open now says `reading analysis: read ...` as gdu's source does, where it said that the file could not be opened.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 7f8c08ce 0f8d26c2 d7ed0e7e f754234f.
- 2026-12-24: Doing -> Done. snip disk now looks at the roots and opens the -f file before it starts its progress line, as gdu does; gdu never varied.
