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
completed:
---
# BL-827 — Name bat, not bat.Mcp, in snip view's usage lines from the MCP server off Windows

## Goal

snip view's usage lines name bat (bat.exe on Windows) whichever host runs it.

## Context

Found by BL-647. `BatCommand.ProgramName` takes the extension of the running program, so the MCP server on Linux, whose executable is Snip.Mcp, prints `Usage: bat.Mcp [OPTIONS] [FILE]...`. Measured in a container on 2026-12-23. A .NET API host with a dot in its name does the same.

## Acceptance criteria

- [ ] A unit test pins that a program named Snip.Mcp gives bat, and one ending in .exe gives bat.exe.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
