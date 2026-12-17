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
completed:
---
# BL-015 — Map Snip commands to MCP tools in Snip.Mcp

## Goal

Each ISnipCommand is an MCP tool whose call becomes a SnipInvocation and whose result returns exit code, stdout and stderr.

## Context

Tool names `snip_<command>`; arguments are an array of strings (the upstream's own options, ADR-0002).

## Acceptance criteria

- [ ] A tool is listed for every command in CommandCatalogue; a not-yet-ported command says so in its description.
- [ ] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 110a8313 c73dfc7b.
