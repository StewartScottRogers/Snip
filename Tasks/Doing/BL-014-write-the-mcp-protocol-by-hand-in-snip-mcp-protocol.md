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
completed:
---
# BL-014 — Write the MCP protocol by hand in Snip.Mcp.Protocol

## Goal

Snip.Mcp.Protocol speaks MCP over stdio: JSON-RPC 2.0 framing, initialize, tools/list and tools/call.

## Context

No MCP SDK (as Curl.Mcp). System.Text.Json source generation for native AOT.

## Acceptance criteria

- [ ] Unit tests replay an initialize, tools/list and tools/call exchange over in-memory streams.
- [ ] Malformed requests get JSON-RPC errors; Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 8fd9e894 d8cafb0a.
