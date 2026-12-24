---
id: BL-876
title: Find why snip-mcp refused a small call beside ten long ones on Linux
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp/Snip.Mcp, Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Mcp/Snip.Mcp.IntegrationTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-876 — Find why snip-mcp refused a small call beside ten long ones on Linux

## Goal

`snip-mcp` answers a small call while ten long ones run on a computer of the size of GitHub's Linux runner, or refuses it for a reason that ADR-0353 states and the test expects.

## Context

In Integration run 51583318161 (05b3c0d2, ubuntu-latest) `SnipMcp_MoreLongCallsThanItsPoolHasThreads_StillStopsACallAtTheLimitAndAnswersTheNext` failed after 5 s: the call sent after the stopped one came back with `isError` true. The stopped call itself was right. The test does not print the call's standard error, so the reason is unknown. On Windows in the same run all 10 tests passed. BL-818 ran it on Linux in containers without this failure.

Guess, not measured: with eleven worker processes alive, the memory each call is given, or the start of one more process, did not suffice. If so a user's small call is refused whenever others run, which is a fault of the product and not of the test. The merge of 05b3c0d2 waits for the answer.

## Acceptance criteria

- [ ] Every assertion on a call's result in `SnipMcpServerTests` shows that call's standard error when it fails.
- [ ] The failure is made to happen on purpose on Linux, in a container with the runner's processors and memory or less, and Notes name its cause.
- [ ] The cause is fixed, or ADR-0353 says when a small call is refused and what the client is told, and a test pins it.
- [ ] The test passes in 20 runs of 20 in that container.

## Notes
## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 19bdfa49 96691ef8 2bd29c3c 4003073e.
