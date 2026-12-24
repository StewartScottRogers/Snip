---
id: BL-818
title: Bound what a command holds in memory while it runs through the MCP server
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp, Hosts/Mcp/Snip.Mcp.IntegrationTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-818 — Bound what a command holds in memory while it runs through the MCP server

## Goal

A tool call whose command needs too much memory to compute its answer ends with an error, and the server answers the next call.

## Context

Found by BL-810, which bounds what a call writes (ADR-0348) but not what a command holds before it writes: `snip_data` with `seqgen --stop 1000000000 then tac`, or `snip_json` with `-n "[range(1000000000)]"`. The caller is not trusted. Concluded from the code, not run to the end, so as not to exhaust a shared computer.

One way to weigh first: a heap limit for the process (`System.GC.HeapHardLimit` in the runtime configuration, which native AOT also reads). An allocation past it throws `OutOfMemoryException`, which `McpSession.CallToolAsync` turns into a tool error. Settle how it treats the other calls in progress, what a computer with little memory gets, and whether a port leaves anything behind when an allocation fails. Record the decision in an ADR. Give every probe a time limit and end it at 2 GB.

## Acceptance criteria

- [ ] An Integration test of the running server pins that a call that holds too much memory answers with a tool error, that the server stays below the limit the ADR sets, and that the next call is answered.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8e649f53 45a3a303.
