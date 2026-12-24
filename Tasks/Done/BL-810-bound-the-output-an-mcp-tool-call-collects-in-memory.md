---
id: BL-810
title: Bound the output an MCP tool call collects in memory
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Mcp/Snip.Mcp.Protocol.UnitLibrary, Hosts/Mcp/Snip.Mcp.Protocol.UnitTests, Hosts/Mcp/Snip.Mcp.IntegrationTests, Hosts/Mcp/Snip.Mcp/README.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-810 — Bound the output an MCP tool call collects in memory

## Goal

One MCP tool call cannot take the server's memory: a call whose output passes a limit ends with an error that says so, and the server answers the next call.

## Context

Found by BL-704. `SnipToolCatalogue.RunCommand` collects standard output and standard error in `StringWriter`s without a limit. Measured on `snip-mcp` (Release build): a `snip_data` call of 80 KB whose output was 82 MB took the server to 1.7 GB, some 20 times the output. The caller is not trusted, and a call of about 100 bytes can ask for any amount: `seqgen --stop 1000000000`, `repeat -n`, or `fmtnum(0.5,"%.9999999f")` in a DSL program, where each call makes 10 MB. Not run to the end, so as not to exhaust the shared computer; that memory then runs out is concluded from the code. `--ofmt` is limited by ADR-0341.

Decide the limit and record it in an ADR. A writer that throws once the limit is passed also ends the command early, if no command takes the exception for one of its own (`OutputReaderGoneException` is a model). This bounds what is written, not what a verb such as `tac` holds. BL-719 covers cancelling.

## Acceptance criteria

- [x] A unit test pins that a command that writes without end is stopped at the limit and answers with an error that names it, for standard output and for standard error.
- [x] A test of the running server pins that the call after such a one is answered.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Plan and decisions: ADR-0348. `touches` widened to the protocol library, because calls at once add up there, and to the server's tests and documents.
- Measured (Release build, Windows): the 82 MB call peaked at 1.8 GB before and 67 MB after; 16 calls at once at 436 MB (`snip json`) and 882 MB (`snip data`, BL-813); calls within the limit as fast as before.
- Filed: BL-812 (what a command holds), BL-813 (Miller's held output), BL-814 (cancelling `snip json`).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0020585a a2928fdf 45a3a303.
- 2026-12-23: Doing -> Done. A tool call that writes more than 500,000 characters is stopped with an error that says so, at most 16 calls run at once, and the server answers the next call.
