---
id: BL-876
title: Find why snip-mcp refused a small call beside ten long ones on Linux
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp, Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Mcp/Snip.Mcp.IntegrationTests, Documentation/Planning/Decisions/ADR-0353-each-mcp-tool-call-runs-in-a-process-of-its-own-with-a-memory-limit.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-876 — Find why snip-mcp refused a small call beside ten long ones on Linux

## Goal

`snip-mcp` answers a small call while ten long ones run on a computer of the size of GitHub's Linux runner, or refuses it for a reason that ADR-0353 states and the test expects.

## Context

In Integration run 51583318161 (05b3c0d2, ubuntu-latest) `SnipMcp_MoreLongCallsThanItsPoolHasThreads_StillStopsACallAtTheLimitAndAnswersTheNext` failed after 5 s: the call sent after the stopped one came back with `isError` true. The stopped call itself was right. The test does not print the call's standard error, so the reason is unknown. On Windows in the same run all 10 tests passed. BL-818 ran it on Linux in containers without this failure.

Guess, not measured: with eleven worker processes alive, the memory each call is given, or the start of one more process, did not suffice. If so a user's small call is refused whenever others run, which is a fault of the product and not of the test. The merge of 05b3c0d2 waits for the answer.

## Acceptance criteria

- [x] Every assertion on a call's result in `SnipMcpServerTests` shows that call's standard error when it fails.
- [x] The failure is made to happen on purpose on Linux, in a container with the runner's processors and memory or less, and Notes name its cause.
- [x] The cause is fixed, or ADR-0353 says when a small call is refused and what the client is told, and a test pins it.
- [x] The test passes in 20 runs of 20 in that container.

## Notes

- **Cause, reproduced on purpose.** The refused answer was a long neighbour's, not the small call's. The runtime sizes a worker's youngest generation from the processor's cache at its start, before the worker's heap limit is set. When it is larger than a small limit allows, garbage alone ends the call with "needed more memory". The test took the next answer for the small call's without looking at its id. In a container with 4 processors and 16 GB, with that size set to 160 MB by hand, 4 of 4 runs failed, two of them exactly as in CI: the stopped call right, then a long call's error, after 5 s.
- **Not proven:** that the CI runner's processor has so large a cache. Its log names no processor and does not hold the error. At this computer's own size the old build passed 8 of 8.
- The guess that too little memory was left for one more call does not fit the CI run: the stopped call gave its share back before the small call asked. It does happen in containers of 1,200 MB and less (ADR-0353).
- Fixed in `CallWorkerProcess`: 16 MB for every worker, whatever the user set. `DOTNET_GCgen0MaxBudget` alone was tried first and the new test failed with it. Afterwards, in the 16 GB container, the failing test and the new one passed in 20 runs of 20, the first at this computer's own size and the second with 256 MB set by the user.
- Native AOT on Windows, a worker with the long call: at 256 MB it ended at limits of 32 and 48 MB, and with the fix's settings it ran on. The native server answered 15 such calls of 15 with the user's size at 256 MB, still ended two calls that need too much, and answered the next. The tool package was not installed; it holds this same program.
- BL-878's fault, looked at in the code and not measured: the server starts workers only with `Process.Start`, which .NET runs one at a time on Windows while its handles can be inherited. It does not use `WindowsCommandStart`, so nothing points to that fault here.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 19bdfa49 96691ef8 2bd29c3c 4003073e.
- 2026-12-24: Doing -> Done. a call that makes much garbage but holds little is no longer ended by a small memory limit, and the server tests match every answer by id (ADR-0353).
