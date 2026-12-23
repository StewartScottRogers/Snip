---
id: BL-686
title: Keep a long then chain in snip data from overflowing the stack
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0277-a-long-then-chain-in-snip-data-goes-on-on-a-fresh-stack.md, Documentation/Planning/Decisions/README.md, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitTests/MillerChainTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-686 — Keep a long then chain in snip data from overflowing the stack

## Goal

`snip data` runs a `then` chain of any length as mlr 6.24.0 does, or ends with an error, and never in .NET's stack overflow, which nothing can catch.

## Context

Found by BL-660 on 2026-12-23. `MillerChain` hands each record to the next verb inside the call of the one before it, so the stack grows with the chain. Measured with the native build on Windows: `cat` and 30,000 times `then cat`, read with `-s`, ends in a stack overflow, where mlr passes the record on with exit 0; 3,400 verbs work. The API and the MCP server take arguments of any length, and there the crash ends the host. `DslCallStack` in `Snip.Miller.Dsl.Parser` (ADR-0254) goes on on a fresh stack; a verb that emits from deep inside `put` already runs on what is left of that program's stack.

## Acceptance criteria

- [x] A unit test on a thread with a 256 KB stack sends a record through 30,000 verbs and gets it, or an error with exit 1 whose limit an ADR records.
- [x] `snip data -s` with the chain in Context answers as mlr 6.24.0 or as that ADR says, and never crashes.
- [x] The speed of a chain of three verbs over 300,000 records is measured before and after, and noted here.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Design and limit: ADR-0277. `MillerChain` goes on on ADR-0254's fresh stacks; past them the run ends with `mlr: the then chain is too long.`, exit 1.
- mlr 6.24.0 answers 100,000 verbs, exit 0. The native build before the change overflowed (exit -1073741571) in 10 of the 12 cases below; the two chains of 3,000 verbs passed.
- After, the native and the managed build give mlr's exit code and output in all 12, each read with `-s` in a child process with a time limit: 3,000, 30,000 and 100,000 `cat`; 30,000 and 100,000 verbs after `tac`; 30,000 after `sort` and after `head`; `print` at both ends of 30,000; a failed assertion after 30,000; a 5,000-level DSL expression after 20,000; `emit` from 2,000 nested `if` blocks before 20,000; 3,000 `tac`.
- The limit: native, 200,000 `cat` and 30,000 `put` answer, 400,000 `cat` give the error. Managed, 200,000 `cat` give the error.
- Parsing: a 100,000-verb chain takes 1.0 s from start to end, and 200,000 verbs 2.3 s (native build).
- Speed, native build, `cat then rename a,d then cat -n` over 300,000 CSV records, processor time, nine runs in turn, before and after: best 0.63 s and 0.67 s, median 0.75 s and 0.73 s.
- `touches` gained the ADR and its index row, which criteria 1 and 2 ask for. No task in Doing names the ADR.
- Checked: the 5 affected test projects, the build and the format pass; `Snip.Miller.UnitLibrary` passes every quality gate. Miller differential tests: 1,175 passed, 2 skipped, 1 failed (`--ifs-regex "*"`, BL-587).
- Run on Windows only here; CI runs the unit tests on Linux and macOS.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 2d809755 000958e9 f185f9bc 45a3a303.
- 2026-12-23: Doing -> Done. A 30,000-verb chain answers as mlr 6.24.0 does; past two fresh stacks the run ends with an error and exit 1 (ADR-0277).
