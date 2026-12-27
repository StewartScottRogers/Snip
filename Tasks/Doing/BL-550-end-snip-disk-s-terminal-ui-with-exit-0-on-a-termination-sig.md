---
id: BL-550
title: End snip disk's terminal UI with exit 0 on a termination signal, as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary/ProcessExitWatch.cs, Shared/TerminalDevices/Snip.TerminalDevices.UnitTests/ProcessExitWatchTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Terminal, Original/Gdu/Snip.Gdu.Tui.UnitTests/Terminal]
requirement: none
created: 2026-12-22
completed:
---
# BL-550 — End snip disk's terminal UI with exit 0 on a termination signal, as gdu does

## Goal

SIGTERM and SIGHUP end snip disk's UI as gdu 6.0.0 ends: the terminal restored, exit 0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Today the terminal is restored and the signal then ends the process. ProcessExitWatch is shared with snip fuzzy, whose exit codes must not change.

## Acceptance criteria

- [ ] Tests pin that a signal ends the UI's loop, and that snip fuzzy's behaviour is unchanged.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Found with BL-639 on Linux: when the terminal itself goes away (its tmux session is killed), snip ends with two unhandled exceptions on standard error:
  an `IOException` from `TerminalScreen.GiveBack`, which writes to the lost terminal in `ProcessExitWatch`, and `EndOfStreamException: The terminal has hung up`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 1c76bd8a 96de3cbe.
