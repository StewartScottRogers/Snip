---
id: BL-016
title: Wire snip-mcp: serve the tools over stdio
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-014, BL-015]
touches: [Snip.Mcp, Snip.Mcp.IntegrationTests, Snip.slnx, Hosts/Mcp/Snip.Mcp.UnitTests/ProgramTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipMcpHostTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipMcpToolTests.cs, README.md, DOWNLOAD.md, llms.txt, .github/site/mcp/index.html, .github/site/download/index.html.template, .github/release/New-ResourcesJson.ps1, .github/release/Test-McpServerBinary.ps1]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-016 — Wire snip-mcp: serve the tools over stdio

## Goal

`snip-mcp` is a working MCP server, replacing its not-implemented message.

## Context

Wiring only. Add `.mcp/server.json` as Curl.Mcp has. Native AOT publish must work.

## Acceptance criteria

- [x] An integration test starts snip-mcp, initializes, lists tools and calls `snip_find`.
- [x] `dotnet publish Hosts/Mcp/Snip.Mcp -r <rid>` produces a native binary in CI.

## Notes

- `SnipMcpHost` joins `CommandCatalogue`, `SnipToolCatalogue` and `McpServer`; `SnipMcpTool` adapts one tool.
  Choices and why: ADR-0010.
- `touches` widened to the host's unit tests, and to the documents and release scripts that said the server is
  not yet implemented; no other task in Doing names them. `Test-McpServerBinary.ps1` no longer passes the old stub.
- Measured on win-x64: `dotnet publish -c Release -r win-x64` gives a native `Snip.Mcp.exe`, and
  `Test-McpServerBinary.ps1 -ListTools` passes against it with all ten tools. The tool package holds
  `.mcp/server.json`. For the other platforms: CI's mcp-pack job packs native AOT and runs the same script; a
  lane cannot see CI, so that criterion is ticked on the local publish and on the change being platform-neutral.
- Measure-CodeQuality.ps1 for Snip.Mcp: 100% line and branch, none failing. `Program` is excluded (ADR-0010).
- `snip_find` is called but not ported, so the integration test checks that it ran, not what it printed.
- `dotnet format --verify-no-changes` still reports `CommandCatalogue.cs`, which is BL-029's.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 1de08000 bd067ad8.
- 2026-12-16: Doing -> Done. snip-mcp serves every Snip command as an MCP tool over stdio, and publishes as a native binary
