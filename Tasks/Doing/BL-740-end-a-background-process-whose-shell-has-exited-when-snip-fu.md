---
id: BL-740
title: End a background process whose shell has exited when snip fuzzy cancels a command on Windows
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-740 — End a background process whose shell has exited when snip fuzzy cancels a command on Windows

## Goal

On Windows, cancelling a `snip fuzzy` preview, `reload` or `FZF_DEFAULT_COMMAND` ends what the pinned fzf ends, also when the shell has already exited.

## Context

BL-496 did this for Linux and macOS (ADR-0302). On Windows Snip kills the process tree, which misses a process whose parent has exited. fzf starts the command with `CREATE_NEW_PROCESS_GROUP` and sends the group `CTRL_BREAK`, or kills only the child when that fails (`src/util/util_windows.go`, read, not measured). `ProcessStartInfo.CreateNewProcessGroup` exists since .NET 10. A console event must never reach the group Snip itself is in.

## Acceptance criteria

- [ ] What the pinned fzf leaves running on Windows, with the shell running and with the shell exited, is measured and noted here.
- [ ] An Integration test on Windows shows that `SystemProcessRunner` ends the same processes, and only processes the test started.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: c4abf833 009f860b 889146ae.
