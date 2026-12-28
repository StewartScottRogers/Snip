---
id: BL-883
title: Compare what snip disk writes to a terminal on macOS with gdu
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-869, BL-920, BL-995]
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduTerminalDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/PseudoTerminalRunner.cs, Documentation/Planning/Decisions/ADR-0564-the-bsd-script-of-macos-gets-a-fifo-that-never-ends-as-its-input.md, Documentation/Planning/Decisions/ADR-0570-the-bsd-script-of-macos-reads-a-pipe-from-a-cat-that-ends-after-it.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-28
---
# BL-883 — Compare what snip disk writes to a terminal on macOS with gdu

## Goal

The macOS job of the Integration tests workflow compares the bytes `snip disk` and the pinned gdu 6.0.0 write to a pseudo-terminal.

## Context

BL-869 brought gdu to that job. `GduTerminalDifferentialTests` runs on Linux alone, because `PseudoTerminalRunner` uses util-linux's `script -q -e -c`. The `script` of macOS takes the command as arguments after the file instead. With an empty standard input it may also write the echo of an end-of-file character, at no fixed place in the output, so its input must stay open until the program ends.

## Acceptance criteria

- [x] In a run on GitHub, the macOS job's log names the rows of `GduTerminalDifferentialTests` as passed, or each row that failed has a fix or a task.
- [x] The same rows still pass on Linux with the pinned gdu.

## Notes

- The code is in: the rows run on macOS too, and `PseudoTerminalRunner` runs the BSD `script` there with a FIFO that never ends as
  its input (ADR-0564). `touches` gained that ADR and its row in the index.
- A `script` that runs neither program used to pass a row, both sides showing its error. A row now fails when `script` writes to
  its standard error.
- Linux, 2026-12-27, throw-away container, pinned gdu 6.0.0: 46 of 46 rows pass with util-linux's `script`, and 46 of 46 with
  Apple's `script.c` compiled for Linux (its `getopt` made to stop at the first argument that is no option, as macOS's does).
  The second run does not show macOS's terminal.
- macOS, 2026-12-28 (job 161545456997 of run 52239487864): all 46 rows failed with `script: tcgetattr/ioctl: Operation not
  supported on socket`. XNU makes a FIFO of local sockets, so the FIFO was the socket. The input of `script` is now the pipe
  from a `cat` that ends after it (ADR-0570). Linux, same day: 46 of 46 with each `script`.
- What the macOS run must show, in the log of the job `Integration tests (macos-latest)` for a commit that has this change: the 46
  rows of `GduTerminalDifferentialTests` named as passed, none Inconclusive or skipped. A failure message
  `/usr/bin/script failed.` means macOS's `script` refused the form used; its text follows. A failed row where one side alone
  has `^D` means the pipe did not keep the input open. Each row that fails gets a fix or a task.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to cherry pick more deferred tasks into the backlog
- 2026-12-27: Backlog -> Doing. Criteria at claim: 3debaab7 997bdcec.
- 2026-12-27: Doing -> Blocked. Code landed; waiting for a GitHub run: the macOS Integration tests job must name the 46 rows of GduTerminalDifferentialTests as passed (see Notes). No Mac here; the next session reads the log.
- 2026-12-27: Blocked -> Backlog. Stewart asked on 2026-12-27 to put the blocked tasks at the end of the backlog; still needs a macOS CI run
- 2026-12-28: Backlog -> Doing. Criteria at claim: 3debaab7 997bdcec.
- 2026-12-28: Doing -> Blocked. Fix pushed (ADR-0570); no macOS machine arrived. Read the macos-latest Integration tests job for a commit with it (run 52250467506, job 161580326845 on subagent/BL-883): the 46 rows of GduTerminalDifferentialTests must be named as passed; see Notes.
- 2026-12-28: Blocked -> Backlog. Stewart asked on 2026-12-28 to move the blocked tasks to the backlog and do them
- 2026-12-28: Backlog -> Doing. Verifying on a macos-15 runner Criteria at claim: 3debaab7 997bdcec.
- 2026-12-28: Doing -> Done. Passed in the macos-15 job 161632463256 of run 52266413930
