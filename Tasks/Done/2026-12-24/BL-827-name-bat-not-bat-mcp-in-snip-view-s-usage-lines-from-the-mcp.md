---
id: BL-827
title: Name bat, not bat.Mcp, in snip view's usage lines from the MCP server off Windows
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatCommand.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-827 — Name bat, not bat.Mcp, in snip view's usage lines from the MCP server off Windows

## Goal

snip view's usage lines name bat (bat.exe on Windows) whichever host runs it.

## Context

Found by BL-647. `BatCommand.ProgramName` takes the extension of the running program, so the MCP server on Linux, whose executable is Snip.Mcp, prints `Usage: bat.Mcp [OPTIONS] [FILE]...`. Measured in a container on 2026-12-23. A .NET API host with a dot in its name does the same.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a name in a usage line differs, and only through the MCP server or the .NET API. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins that a program named Snip.Mcp gives bat, and one ending in .exe gives bat.exe.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a name in a usage line differs, and only through the MCP server or the .NET API.
