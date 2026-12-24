---
id: BL-741
title: End snip fuzzy when it is started with SIGCHLD ignored
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary/Unix, Shared/TerminalDevices/Snip.TerminalDevices.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-741 — End snip fuzzy when it is started with SIGCHLD ignored

## Goal

`snip fuzzy` works when the program that starts it ignores `SIGCHLD`, as fzf does.

## Context

Measured on Linux on 2026-12-23 (BL-496): after `trap "" CHLD`, `seq 3 | snip fuzzy` does not end on Escape and its preview never starts; the pinned fzf 0.76.0 works. The cause was not looked for. A guess: the finder waits for `stty` (`UnixCommand.cs`), which the system has reaped. `dotnet vstest` itself also hangs in that state, so test through the `snip` executable.

## Acceptance criteria

- [ ] On Linux, `seq 3 | snip fuzzy` started with `SIGCHLD` ignored draws its list and ends with exit code 130 on Escape, as the pinned fzf does; the measurement is noted here.
- [ ] `Measure-CodeQuality.ps1` passes every gate for the changed libraries.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it is a hang.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 31313612 6f19691f.
