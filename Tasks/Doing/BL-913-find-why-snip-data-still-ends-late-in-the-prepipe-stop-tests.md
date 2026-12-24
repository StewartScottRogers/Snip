---
id: BL-913
title: Find why snip data still ends late in the prepipe stop tests on Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-719]
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-913 — Find why snip data still ends late in the prepipe stop tests on Windows

## Goal

It is known whether `snip data` can take more than 45 seconds to stop a `--prepipe` command on Windows, and `Run_CommandThatDoesNotEndByItself_IsStopped` fails only when it does.

## Context

BL-868 found the time went into Windows checking new program files before the command started, and made the test count from the command's own start. Rows still break the limit with that fix in, counted from that start, with the right output and exit code:

| Integration run | Commit | Row | Time |
|---|---|---|---|
| 51605342217 | c11390b7 | fills standard error | 78 s |
| 51624603237 | 36c9d09e | writes for ever, name on the command line | 51 s |
| 51624603237 | 36c9d09e | fills standard error | 49 s |

Runs 51599868229 and 51603428919 passed, the whole project in 17 s. So either Windows also delays libraries that snip loads after the command has started, or snip sometimes stops a command late. That is not known.

## Acceptance criteria

- [ ] Notes hold times taken inside snip, from the command's start to the end, for a slow run: libraries loaded, the first record read, the stop asked for, the command ended.
- [ ] If snip stops late, that is fixed. If Windows delays it, the test leaves that time out without losing sight of a snip that never stops, shown with a deliberate fault.
- [ ] The rows pass three times in a row in a first run after a build on Windows.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5b18ede5 18611f34 7d3e6c57.
