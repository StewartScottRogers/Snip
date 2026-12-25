---
id: BL-818
title: Bound what a command holds in memory while it runs through the MCP server
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp, Documentation/Planning/Decisions/ADR-0006-mcp-protocol-rules.md, Documentation/Planning/Decisions/ADR-0007-mcp-tool-mapping.md, Documentation/Planning/Decisions/ADR-0010-snip-mcp-host.md, Documentation/Planning/Decisions/ADR-0213-the-mcp-server-only-reads-no-call-writes-a-file-or-starts-a-program.md, Documentation/Planning/Decisions/ADR-0348-an-mcp-tool-call-returns-at-most-500-000-characters-and-16-run-at-once.md, Documentation/Planning/Decisions/ADR-0353-each-mcp-tool-call-runs-in-a-process-of-its-own-with-a-memory-limit.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-818 — Bound what a command holds in memory while it runs through the MCP server

## Goal

A tool call whose command needs too much memory to compute its answer ends with an error, and the server answers the next call.

## Context

Found by BL-810, which bounds what a call writes (ADR-0348) but not what a command holds before it writes: `snip_data` with `seqgen --stop 1000000000 then tac`, or `snip_json` with `-n "[range(1000000000)]"`. The caller is not trusted. Concluded from the code, not run to the end, so as not to exhaust a shared computer.

One way to weigh first: a heap limit for the process (`System.GC.HeapHardLimit` in the runtime configuration, which native AOT also reads). An allocation past it throws `OutOfMemoryException`, which `McpSession.CallToolAsync` turns into a tool error. Settle how it treats the other calls in progress, what a computer with little memory gets, and whether a port leaves anything behind when an allocation fails. Record the decision in an ADR. Give every probe a time limit and end it at 2 GB.

## Acceptance criteria

- [x] An Integration test of the running server pins that a call that holds too much memory answers with a tool error, that the server stays below the limit the ADR sets, and that the next call is answered.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Decided in ADR-0353: each call runs in a process of its own. `touches` widened from the host to all of `Hosts/Mcp`, whose tool library runs the calls, and to the ADRs this amends.
- Also fixes BL-831, a test of BL-810 in the same project (`SnipToolCatalogueOutputLimitTests.cs`), at the coordinator's request. Shown by keeping the thread pool busy with 3,000 waiting items: the test failed after 66 s at the same assertion, its write still queued, and passes under that load with a thread of its own. Looking for the same in the product found that long calls could take every pool thread of the new server on Windows; each call now has its own thread, and an Integration test pins it.
- Deep nesting was probed with 59 inputs of 100,000 levels. All were answered or refused but two of one kind, which ended the server before this change and now end their own call: BL-871.
- Deep YAML (BL-667) through the running server: 9,990 levels are answered in full on one line, and indented they are an error, as an Integration test pins.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8e649f53 45a3a303.
- 2026-12-24: Doing -> Done. each tool call runs in a process of its own with a memory limit, and a call that needs too much ends alone (ADR-0353). The deep patterns are BL-871.
