---
id: BL-015
title: Map Snip commands to MCP tools in Snip.Mcp
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Mcp.UnitLibrary, Snip.Mcp.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-015 — Map Snip commands to MCP tools in Snip.Mcp

## Goal

Each ISnipCommand is an MCP tool whose call becomes a SnipInvocation and whose result returns exit code, stdout and stderr.

## Context

Tool names `snip_<command>`; arguments are an array of strings (the upstream's own options, ADR-0002).

## Acceptance criteria

- [x] A tool is listed for every command in CommandCatalogue; a not-yet-ported command says so in its description.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- `SnipToolCatalogue` lists one tool per command and runs a call; `SnipToolArguments` checks the call's
  arguments; `SnipToolResult` carries the exit code and both streams. Choices and why: ADR-0006.
- Beside `arguments`, a call may carry `standardInput`, because jq, fzf, Miller and csvkit read it.
- "Not yet ported" is found by running each command with `--version`, because `ISnipCommand` has no
  member for it yet. BL-028 adds `IsPorted`; BL-029 replaces the probe with it.
- The library takes its commands as a parameter; the host (BL-016) passes `CommandCatalogue.All`. A test
  lists the tools of the real catalogue.
- Measured with Measure-CodeQuality.ps1 for Snip.Mcp.UnitLibrary: 100% line, 100% branch, none failing.
  Fast tests green. The change touches no file, path or process, so it is platform-neutral.
- Not changed: `dotnet format --verify-no-changes` reports import ordering in
  `CommandCatalogue.cs`, which is outside this task and was so before it.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 110a8313 c73dfc7b.
- 2026-12-16: Doing -> Done. Every Snip command is listed as an MCP tool, and a call returns its exit code, stdout and stderr
