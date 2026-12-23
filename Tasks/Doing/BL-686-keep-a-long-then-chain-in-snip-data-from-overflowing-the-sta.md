---
id: BL-686
title: Keep a long then chain in snip data from overflowing the stack
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitTests/MillerChainTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-686 — Keep a long then chain in snip data from overflowing the stack

## Goal

`snip data` runs a `then` chain of any length as mlr 6.24.0 does, or ends with an error, and never in .NET's stack overflow, which nothing can catch.

## Context

Found by BL-660 on 2026-12-23. `MillerChain` hands each record to the next verb inside the call of the one before it, so the stack grows with the chain. Measured with the native build on Windows: `cat` and 30,000 times `then cat`, read with `-s`, ends in a stack overflow, where mlr passes the record on with exit 0; 3,400 verbs work. The API and the MCP server take arguments of any length, and there the crash ends the host. `DslCallStack` in `Snip.Miller.Dsl.Parser` (ADR-0254) goes on on a fresh stack; a verb that emits from deep inside `put` already runs on what is left of that program's stack.

## Acceptance criteria

- [ ] A unit test on a thread with a 256 KB stack sends a record through 30,000 verbs and gets it, or an error with exit 1 whose limit an ADR records.
- [ ] `snip data -s` with the chain in Context answers as mlr 6.24.0 or as that ADR says, and never crashes.
- [ ] The speed of a chain of three verbs over 300,000 records is measured before and after, and noted here.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 2d809755 000958e9 f185f9bc 45a3a303.
