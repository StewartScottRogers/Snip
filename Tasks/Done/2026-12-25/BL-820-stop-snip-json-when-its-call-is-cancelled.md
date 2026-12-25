---
id: BL-820
title: Stop snip json when its call is cancelled
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq, Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientTests.cs, Hosts/Mcp/Snip.Mcp.IntegrationTests/SnipMcpServerTests.cs, Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-820 — Stop snip json when its call is cancelled

## Goal

`snip json` stops soon after the caller cancels it: an MCP client that cancels the call, the output limit of ADR-0348, or a .NET program that cancels `SnipClient.RunAsync`.

## Context

Found by BL-810. No jq project reads `SnipInvocation.Cancellation`, so a program that never ends and writes nothing, such as `-n "def f: f; f"` or `-n "last(repeat(1))"`, runs until the process ends. In the MCP server it also keeps one of the 16 places for calls in progress (ADR-0348), so 16 of them leave no room for others. In the console Ctrl+C ends the process. BL-719 is the same for `snip data`. jq has nothing to match here.

## Acceptance criteria

- [x] A unit test cancels a run of each kind (an endless tail call, an endless generator that writes nothing, many inputs) and the run ends within the test's own time limit.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` was widened to all of Original/Jq: a single operation can last for ever, so the token also goes through the Json, Strings, Math and Paths
  libraries. The API and the MCP server got a test each, and `Shared/Cancellation`'s rules name the new use. ADR-0439 has the design.
- Values share their parts, so a few dozen bytes of program make a value that takes 2^60 steps to compare, sort, merge or print. Those operations,
  slow regular expressions, `jn` and `yn`, and searches in long texts look at the token too. `try`, `?`, `//`, `?//` and `label` cannot catch it.
- An error message now dumps only the part of the value it shows. Before, `. + 1` on such a value was still at work after 10 seconds.
- Measured (Release, alternating): 108 command lines gave the same output, errors and exit codes as before. Median processor time of 11 runs, before and
  after: 2,062 and 2,094 ms (`select` over a range), 1,188 and 1,219 ms (`reduce`), 875 and 844 ms (`sort`).
- Not interrupted: one pass over a value already in memory, such as `length` of a string of 200 million characters (under 5 seconds with making it).

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 1edce333 45a3a303.
- 2026-12-25: Doing -> Done. snip json stops when cancelled, also inside one long operation; unit, API, MCP and differential tests pass and every gate is met
