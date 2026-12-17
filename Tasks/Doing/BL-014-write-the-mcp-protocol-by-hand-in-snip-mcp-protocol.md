---
id: BL-014
title: Write the MCP protocol by hand in Snip.Mcp.Protocol
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Mcp.Protocol.UnitLibrary, Snip.Mcp.Protocol.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-014 — Write the MCP protocol by hand in Snip.Mcp.Protocol

## Goal

Snip.Mcp.Protocol speaks MCP over stdio: JSON-RPC 2.0 framing, initialize, tools/list and tools/call.

## Context

No MCP SDK (as Curl.Mcp). System.Text.Json source generation for native AOT.

## Acceptance criteria

- [x] Unit tests replay an initialize, tools/list and tools/call exchange over in-memory streams.
- [x] Malformed requests get JSON-RPC errors; Measure-CodeQuality.ps1 passes.

## Notes

- Protocol rules (versions, no batches, errors, cancellation, 4 MiB line limit) are decided in ADR-0006.
- Criterion 1: `McpServerTests.RunAsync_InitializeListAndCall_WritesOneResponseLinePerRequest` replays the
  exchange byte for byte over memory streams. 55 tests, all platform-neutral.
- Criterion 2: the parser and session tests pin each JSON-RPC error. `Measure-CodeQuality.ps1 -Library
  Snip.Mcp.Protocol.UnitLibrary`: 100% line and branch, 0 failing members. The source-generated
  `McpJsonContext` is excluded from coverage (ADR-0006).
- `dotnet format --verify-no-changes` fails only on `CommandCatalogue.cs`, which this task did not change;
  filed as BL-028.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 8fd9e894 d8cafb0a.
- 2026-12-16: Doing -> Done. Snip.Mcp.Protocol answers initialize, tools/list and tools/call over stdio streams, with JSON-RPC errors for malformed requests
