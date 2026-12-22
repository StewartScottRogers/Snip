---
id: BL-505
title: End snip commands without an unhandled exception when standard output cannot be written
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-492]
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Shared/StandardStreams]
requirement: none
created: 2026-12-22
completed:
---
# BL-505 — End snip commands without an unhandled exception when standard output cannot be written

## Goal

When standard output cannot be written for a reason other than a closed pipe, such as a full disk, every `snip` command ends with its upstream's message and exit code, never with a .NET stack trace.

## Context

Found by BL-498 and BL-492. In WSL `snip find . w > /dev/full` and `snip find . w >&-` end with an unhandled `IOException` (`No space left on device`, `Bad file descriptor`) and exit 134, before and after those tasks. `ClosedOutputPipe` in Snip.Console turns only `OutputPipeClosedException` into an upstream's exit code (ADR-0184).

## Acceptance criteria

- [ ] In WSL each ported command with `> /dev/full` ends without a stack trace, with the exit code and message its pinned upstream gives; the measured table is in ADR-0184 or an ADR of its own.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Console,Snip.StandardStreams.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
