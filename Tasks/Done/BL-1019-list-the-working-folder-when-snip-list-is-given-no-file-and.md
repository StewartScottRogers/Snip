---
id: BL-1019
title: List the working folder when snip list is given no file and no standard input through the API or MCP server
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Hosts/Api, Hosts/Mcp, CommandLine/Abstractions, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1019 — List the working folder when snip list is given no file and no standard input through the API or MCP server

## Goal

`RunAsync(["list"])` and a `snip_list` call with no file and no `standardInput` list the working folder, as `snip list` at a terminal does.

## Context

Found beside BL-1017. `snip list` with no FILE reads names from standard input unless that is the process's terminal
(`EzaConsole.InputIsTerminal`), so through the API and the MCP server, which always give a text, it lists nothing and exits 0.
A given text, `""` included (`PipedTextReader`, ADR-0581), must go on being read as names, as with a pipe.

## Acceptance criteria

- [x] A unit test shows `snip list` listing the working folder when the run has no standard input, and reading names when it is given a text, `""` included.
- [x] The API's XML documentation and README, and the MCP tool's description, say what `list` does without a file.

## Notes

Delivered as ADR-0583. `touches` widened to `CommandLine/Abstractions` for `NoStandardInputReader`, which both hosts give for no standard input, and to the ADR folder. The same gap in `fuzzy -f` is BL-1020.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 01ff7582 c8b3032d.
- 2026-12-29: Doing -> Done. snip list with no file and no standard input lists the working folder through the API and MCP server (ADR-0583).
