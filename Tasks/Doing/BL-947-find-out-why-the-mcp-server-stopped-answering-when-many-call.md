---
id: BL-947
title: Find out why the MCP server stopped answering when many calls wrote too much on Windows
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Mcp]
requirement: none
created: 2026-12-24
completed:
---
# BL-947 — Find out why the MCP server stopped answering when many calls wrote too much on Windows

## Goal

It is known why `snip-mcp` did not answer within two minutes on GitHub's Windows runner, and if the server or a call can wait for ever, it no longer does.

## Context

Integration run 51670636597 (2026-12-24, commit d1fb4642, windows-latest): `SnipMcp_CallsThatWriteTooMuch_AreStoppedAndTheNextCallIsAnswered`
passed its limit of 120 s and ended after 145.8 s. The log does not say which step waited: the first calls, the 40 sent at once, the
last one or the end of input. In the two Windows runs before it (51644978602, 51652059498) and in the Linux job of the same run, all 14 tests of
the assembly took 15 to 21 s together, beside the same two long test projects (`Snip.Api.AotConsumer`, `Snip.Api.Debugging`), so a busy
runner alone does not explain it well. Nothing under `Hosts/Mcp` changed between commit 5078e42e, which passed, and d1fb4642. The cause is not known.

Each call runs in a process of its own (ADR-0353), at most 16 at once (ADR-0348), and is stopped when it writes too much. So look at how a
stopped call's process ends, who still holds its pipes, and the processes kept ready. BL-945 measured on Windows that a process started on
one thread can inherit the pipe handles of one started on another, which then never closes; whether that applies here was not checked.

## Acceptance criteria

- [ ] Notes hold a measurement on Windows of this test's steps repeated, alone and on a busy computer: how many runs, how many did not end, and what the server and the call processes waited on.
- [ ] If the server or a call can wait for ever, the cause is fixed and a test pins it; if that was not shown, Notes say what was ruled out and how.
- [ ] When the test passes its limit, its failure message says which step waited and which calls were unanswered, with the server's standard error.
- [ ] The test's time limit is not raised and no retry is added.
- [ ] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e98a01d4 37d00f2e 225c688d 7d42900a 55c6bf00.
