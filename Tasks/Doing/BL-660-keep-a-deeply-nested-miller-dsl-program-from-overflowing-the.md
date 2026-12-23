---
id: BL-660
title: Keep a deeply nested Miller DSL program from overflowing the stack
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-660 — Keep a deeply nested Miller DSL program from overflowing the stack

## Goal

`snip data put` and `filter` answer a deeply nested DSL program as mlr 6.24.0 does, or with an error, and never end the process.

## Context

Measured on 2026-12-23 at 6b1c0fdc: `snip data --icsv --ojson put -f deep.mlr in.csv`, where the program is `$y=` and 5,000 opening parentheses, `1` and 5,000 closing ones, ends in a .NET stack overflow in `DslParser.ParseBinary` (exit -1073741571). A stack overflow cannot be caught, so through the API or the MCP server it ends the host. The same probe on `snip json`, `csv`, `search` and `view` found no other crash. BL-658 covers the JSON reader and writer. Measure how deep a program the pinned mlr accepts first, for parentheses, unary operators, `**` and other right-associative operators, ternaries, `if`/`elif` chains, nested blocks, maps, arrays, function calls and long left-associative chains such as `1+1+1+...`, since a later pass can recurse where the parser does not.

## Acceptance criteria

- [ ] For each construct in Context, 5,000 levels give mlr's answer, or an error with exit 1 where the Notes record why, each pinned by a unit test on a thread with a 256 KB stack.
- [ ] Every pass over the program is covered: parsing, checking, compiling, evaluating and printing it (`-v`, `-X` and the like).
- [ ] A recursive user function without an end gives an error, not a crash, or the measurement of mlr and the decision are in an ADR.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a8618af7 b7fe9b85 3f6b4456 96de3cbe.
