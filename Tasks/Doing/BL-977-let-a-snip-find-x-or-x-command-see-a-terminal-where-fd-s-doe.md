---
id: BL-977
title: Let a snip find -x or -X command see a terminal where fd's does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Original/Fd/Snip.Fd.Exec.IntegrationTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests]
requirement: none
created: 2026-12-26
completed:
---
# BL-977 — Let a snip find -x or -X command see a terminal where fd's does

## Goal

At a terminal, a program started by `snip find -X`, or by `-x` with one thread, has the terminal on its standard streams, as under fd, so that `snip find -X vim` works.

## Context

`ProcessCommandLauncher` reads each command's output and error through pipes, so a command sees no terminal: an editor or pager misbehaves and tools drop their colours. Measure fd 10.5.2 under a pseudo-terminal (`Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests`) for which modes inherit. Watch what .NET writes to a terminal when a child is not redirected (ADR-0185). ADR-0474 passes the bytes through the pipes.

## Acceptance criteria

- [ ] A pseudo-terminal differential test against fd shows the same answer to "is standard output a terminal" for `-X`, for `-x -j1` and for `-x` with several threads.
- [ ] The .NET API and the MCP server still get the command's output through their own writers.

## Notes

## Log

- 2026-12-26: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: c4bf9d4d 6cb7088a.
