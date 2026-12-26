---
id: BL-862
title: Do not wait for ever on a pipe that a call through the MCP server names as an input file
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-862 — Do not wait for ever on a pipe that a call through the MCP server names as an input file

## Goal

A call through the MCP server that names a pipe without a writer as an input file ends with an answer, not never.

## Context

Measured on Linux (BL-676), `p` a named pipe without a writer: `snip disk -np -f p` and `-np -X p d` wait for ever, as gdu 6.0.0
itself does, so the command line is right. Through `snip-mcp` the same two calls give no answer either (none in 11 seconds); other calls are
still answered beside them, but each one that waits keeps a place among the calls the server runs at once (ADR-0348). A pipe given as
`snip disk`'s root does not wait. Other commands that open an input file were not measured. BL-721 is about global excludes files.

## Acceptance criteria

- [ ] The way a waiting call ends (refused before opening, or stopped after a time) is decided and recorded in an ADR.
- [ ] On Linux, `snip_disk` with `-f p` and with `-X p d` through `snip-mcp` is answered, and a call after more such calls than the server runs at once is answered too, in a test.
- [ ] The command line still waits, as the upstreams do.
- [ ] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 46eedb54 e11263a0 64b504d8 58ece5a5.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 46eedb54 e11263a0 64b504d8 58ece5a5.
