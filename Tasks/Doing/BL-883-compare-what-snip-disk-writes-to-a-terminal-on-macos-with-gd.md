---
id: BL-883
title: Compare what snip disk writes to a terminal on macOS with gdu
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-869]
touches: [Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduTerminalDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/PseudoTerminalRunner.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-883 — Compare what snip disk writes to a terminal on macOS with gdu

## Goal

The macOS job of the Integration tests workflow compares the bytes `snip disk` and the pinned gdu 6.0.0 write to a pseudo-terminal.

## Context

BL-869 brought gdu to that job. `GduTerminalDifferentialTests` runs on Linux alone, because `PseudoTerminalRunner` uses util-linux's `script -q -e -c`. The `script` of macOS takes the command as arguments after the file instead. With an empty standard input it may also write the echo of an end-of-file character, at no fixed place in the output, so its input must stay open until the program ends.

## Acceptance criteria

- [ ] In a run on GitHub, the macOS job's log names the rows of `GduTerminalDifferentialTests` as passed, or each row that failed has a fix or a task.
- [ ] The same rows still pass on Linux with the pinned gdu.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to cherry pick more deferred tasks into the backlog
- 2026-12-27: Backlog -> Doing. Criteria at claim: 3debaab7 997bdcec.
