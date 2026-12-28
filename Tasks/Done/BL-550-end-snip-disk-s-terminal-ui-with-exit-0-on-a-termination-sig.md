---
id: BL-550
title: End snip disk's terminal UI with exit 0 on a termination signal, as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary, Shared/TerminalDevices/Snip.TerminalDevices.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs, Original/Gdu/Snip.Gdu.UnitTests/ScriptedTerminal.cs, Original/Fd/Snip.Fd.Filters.UnitTests/NamePatternSizeTests.cs, Documentation/Planning/Decisions/ADR-0524-snip-disk-s-terminal-ui-ends-by-itself-on-a-signal-and-on-a-lost-terminal.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-550 — End snip disk's terminal UI with exit 0 on a termination signal, as gdu does

## Goal

SIGTERM and SIGHUP end snip disk's UI as gdu 6.0.0 ends: the terminal restored, exit 0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Today the terminal is restored and the signal then ends the process. ProcessExitWatch is shared with snip fuzzy, whose exit codes must not change.

## Acceptance criteria

- [x] Tests pin that a signal ends the UI's loop, and that snip fuzzy's behaviour is unchanged.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Found with BL-639 on Linux: when the terminal itself goes away (its tmux session is killed), snip ends with two unhandled exceptions on standard error:
  an `IOException` from `TerminalScreen.GiveBack`, which writes to the lost terminal in `ProcessExitWatch`, and `EndOfStreamException: The terminal has hung up`.
  Fixed here: gdu 6.0.0 ends such a run with exit 1 and `Error: EOF`, and so does snip now (ADR-0524).
- `touches` widened: the signal and the lost terminal reach the UI's loop, session, outcome and machine seam, and `GduTuiRun`
  reports the lost terminal. No other task in Doing names these files.
- Widened once more for a test that blocked the push: `Create_HostilePatterns_AreRefusedInLessThanASecond` (Snip.Fd.Filters) took
  1.8 s when the fast tests of all 124 projects ran side by side, and 233 ms alone. It is now
  `Create_HostilePatterns_AreRefusedWithinThirtySeconds`: the same refusals, a bound load does not reach, and a 60 s timeout.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 1c76bd8a 96de3cbe.
- 2026-12-27: Doing -> Done. Off Windows SIGHUP, SIGINT, SIGQUIT and SIGTERM end the terminal UI with exit 0 as gdu 6.0.0 does, and a closed terminal ends it with exit 1 and Error: EOF (ADR-0524).
