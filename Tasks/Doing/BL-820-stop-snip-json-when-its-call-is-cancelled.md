---
id: BL-820
title: Stop snip json when its call is cancelled
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary, Original/Jq/Snip.Jq.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-820 — Stop snip json when its call is cancelled

## Goal

`snip json` stops soon after the caller cancels it: an MCP client that cancels the call, the output limit of ADR-0348, or a .NET program that cancels `SnipClient.RunAsync`.

## Context

Found by BL-810. No jq project reads `SnipInvocation.Cancellation`, so a program that never ends and writes nothing, such as `-n "def f: f; f"` or `-n "last(repeat(1))"`, runs until the process ends. In the MCP server it also keeps one of the 16 places for calls in progress (ADR-0348), so 16 of them leave no room for others. In the console Ctrl+C ends the process. BL-719 is the same for `snip data`. jq has nothing to match here.

## Acceptance criteria

- [ ] A unit test cancels a run of each kind (an endless tail call, an endless generator that writes nothing, many inputs) and the run ends within the test's own time limit.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 1edce333 45a3a303.
