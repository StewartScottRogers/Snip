---
id: BL-810
title: Bound the output an MCP tool call collects in memory
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary/SnipToolCatalogue.cs, Hosts/Mcp/Snip.Mcp.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-810 — Bound the output an MCP tool call collects in memory

## Goal

One MCP tool call cannot take the server's memory: a call whose output passes a limit ends with an error that says so, and the server answers the next call.

## Context

Found by BL-704. `SnipToolCatalogue.RunCommand` collects standard output and standard error in `StringWriter`s without a limit. Measured on `snip-mcp` (Release build): a `snip_data` call of 80 KB whose output was 82 MB took the server to 1.7 GB, some 20 times the output. The caller is not trusted, and a call of about 100 bytes can ask for any amount: `seqgen --stop 1000000000`, `repeat -n`, or `fmtnum(0.5,"%.9999999f")` in a DSL program, where each call makes 10 MB. Not run to the end, so as not to exhaust the shared computer; that memory then runs out is concluded from the code. `--ofmt` is limited by ADR-0341.

Decide the limit and record it in an ADR. A writer that throws once the limit is passed also ends the command early, if no command takes the exception for one of its own (`OutputReaderGoneException` is a model). This bounds what is written, not what a verb such as `tac` holds. BL-719 covers cancelling.

## Acceptance criteria

- [ ] A unit test pins that a command that writes without end is stopped at the limit and answers with an error that names it, for standard output and for standard error.
- [ ] A test of the running server pins that the call after such a one is answered.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0020585a a2928fdf 45a3a303.
