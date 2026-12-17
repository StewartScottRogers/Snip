---
id: BL-016
title: Wire snip-mcp: serve the tools over stdio
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-014, BL-015]
touches: [Snip.Mcp, Snip.Mcp.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed:
---
# BL-016 — Wire snip-mcp: serve the tools over stdio

## Goal

`snip-mcp` is a working MCP server, replacing its not-implemented message.

## Context

Wiring only. Add `.mcp/server.json` as Curl.Mcp has. Native AOT publish must work.

## Acceptance criteria

- [ ] An integration test starts snip-mcp, initializes, lists tools and calls `snip_find`.
- [ ] `dotnet publish Hosts/Mcp/Snip.Mcp -r <rid>` produces a native binary in CI.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 1de08000 bd067ad8.
