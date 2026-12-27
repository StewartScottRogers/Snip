---
id: BL-740
title: End a background process whose shell has exited when snip fuzzy cancels a command on Windows
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Fzf.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-740 — End a background process whose shell has exited when snip fuzzy cancels a command on Windows

## Goal

On Windows, cancelling a `snip fuzzy` preview, `reload` or `FZF_DEFAULT_COMMAND` ends what the pinned fzf ends, also when the shell has already exited.

## Context

BL-496 did this for Linux and macOS (ADR-0302). On Windows Snip kills the process tree, which misses a process whose parent has exited. fzf starts the command with `CREATE_NEW_PROCESS_GROUP` and sends the group `CTRL_BREAK`, or kills only the child when that fails (`src/util/util_windows.go`, read, not measured). `ProcessStartInfo.CreateNewProcessGroup` exists since .NET 10. A console event must never reach the group Snip itself is in.

## Acceptance criteria

- [x] What the pinned fzf leaves running on Windows, with the shell running and with the shell exited, is measured and noted here.
- [x] An Integration test on Windows shows that `SystemProcessRunner` ends the same processes, and only processes the test started.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

- Touches widened for ADR-0514, Fzf.md and one KnownDifferences line; no other task in Doing names them.
- The Context above was wrong: fzf 0.76.0 gives `cmd` (the default) and `powershell` no process group, so it kills the shell alone and
  leaves what it started, also with the shell running. Snip killed the tree; it now does as fzf (ADR-0514).
- Measured with the pinned fzf in consoles of its own, preview, reload and FZF_DEFAULT_COMMAND alike, shell running and exited:
  `cmd` and `powershell` leave the program running; `sh` and an unknown shell end it, unless it handles CTRL_BREAK or has a group of
  its own. `snip fuzzy` measured the same way leaves the same running in every case.
- `GenerateConsoleCtrlEvent` for an ID no process has fails and still reaches every process of the console; with the child's handle
  held, as Snip holds it, the event reaches only the group, or nobody when the group is empty.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: c4abf833 009f860b 889146ae.
- 2026-12-27: Doing -> Done. snip fuzzy ends on Windows what fzf 0.76.0 ends (ADR-0514)
