---
id: BL-030
title: Describe MCP tools from ISnipCommand.IsPorted instead of probing --version
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-015, BL-028]
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary/PortStatus.cs, Hosts/Mcp/Snip.Mcp.UnitLibrary/SnipToolCatalogue.cs, Hosts/Mcp/Snip.Mcp.UnitTests/PortStatusTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/FakeCommand.cs, Documentation/Planning/Decisions/ADR-0007-mcp-tool-mapping.md]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-030 — Describe MCP tools from ISnipCommand.IsPorted instead of probing --version

## Goal

`tools/list` describes a command as not yet ported when its `IsPorted` is false, without running any command.

## Context

BL-015 mapped the commands to tools before `ISnipCommand` could say whether a command is ported, so
`PortStatus.AnswersNotYetPorted` runs each command with `--version` and compares its answer with
`NotYetPorted.Report`'s (ADR-0007, decision 4). BL-028 adds `bool IsPorted` to `ISnipCommand`. Read it in
`SnipToolCatalogue.DescribeTool`, delete `PortStatus.cs` and `PortStatusTests.cs`, and correct ADR-0007.

## Acceptance criteria

- [x] A test shows that a command whose `IsPorted` is false is described as not yet ported, and one whose `IsPorted` is true is not.
- [x] A test shows that listing the tools runs no command.
- [x] `PortStatus` is gone, and ADR-0007 and the doc comments describe `IsPorted`.
- [x] Measure-CodeQuality.ps1 passes for Snip.Mcp.UnitLibrary.

## Notes

- `DescribeTool` reads `IsPorted`; both description tests use a command that throws if it runs, and `ListTools_PortedAndNotYetPortedCommands_RunsNeither` counts runs (0).
- No command in `Original/` declares `IsPorted` yet and all answer through `NotYetPorted.Report`, so every tool is still described as not yet ported. A port declares `IsPorted` true when it lands (ADR-0007, Consequences).
- Measured: Snip.Mcp.UnitLibrary 100% line and branch, 0 failing members; build 0 warnings; fast tests green. `dotnet format --verify-no-changes` reports only `CommandCatalogue.cs`'s using order, which is BL-029's.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: f44a2cd5 1d8252f4 35e1572a eb9bce1f.
- 2026-12-16: Doing -> Done. tools/list describes a command as not yet ported from ISnipCommand.IsPorted, without running any command
