---
id: BL-719
title: Stop snip data when its call is cancelled
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-719 — Stop snip data when its call is cancelled

## Goal

`snip data` stops, and frees what it holds, soon after the caller cancels it: an MCP client that cancels the call, or a .NET program that cancels `SnipClient.RunAsync`.

## Context

Found by BL-617. No Miller project reads `SnipInvocation.Cancellation`, so a long run cannot be stopped short of ending the process: `bootstrap-ci -f x -n 2000000000`, `bootstrap -n 2000000000`, or `-n put 'end{while(true){}}'`. In the console Ctrl+C ends the process, so only the API and the MCP server are affected. Decide where to look at the token: between records is cheap but does not reach a verb's work at the end of the stream or a DSL loop. mlr has nothing to match here.

## Acceptance criteria

- [ ] A unit test cancels a run of each kind (many records, `bootstrap-ci -n 2000000000`, an endless DSL loop) and the run ends within the test's own time limit.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5840f4f1 45a3a303.
