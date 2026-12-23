---
id: BL-660
title: Keep a deeply nested Miller DSL program from overflowing the stack
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0254-a-miller-dsl-program-goes-on-on-a-fresh-stack-when-the-current-one-is-nearly-full.md, Documentation/Planning/Decisions/README.md, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-660 — Keep a deeply nested Miller DSL program from overflowing the stack

## Goal

`snip data put` and `filter` answer a deeply nested DSL program as mlr 6.24.0 does, or with an error, and never end the process.

## Context

Measured on 2026-12-23 at 6b1c0fdc: `snip data --icsv --ojson put -f deep.mlr in.csv`, where the program is `$y=` and 5,000 opening parentheses, `1` and 5,000 closing ones, ends in a .NET stack overflow in `DslParser.ParseBinary` (exit -1073741571). A stack overflow cannot be caught, so through the API or the MCP server it ends the host. The same probe on `snip json`, `csv`, `search` and `view` found no other crash. BL-658 covers the JSON reader and writer. Measure how deep a program the pinned mlr accepts first, for parentheses, unary operators, `**` and other right-associative operators, ternaries, `if`/`elif` chains, nested blocks, maps, arrays, function calls and long left-associative chains such as `1+1+1+...`, since a later pass can recurse where the parser does not.

## Acceptance criteria

- [x] For each construct in Context, 5,000 levels give mlr's answer, or an error with exit 1 where the Notes record why, each pinned by a unit test on a thread with a 256 KB stack.
- [x] Every pass over the program is covered: parsing, checking, compiling, evaluating and printing it (`-v`, `-X` and the like).
- [x] A recursive user function without an end gives an error, not a crash, or the measurement of mlr and the decision are in an ADR.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Design and limit: ADR-0254. Each recursive step runs through `DslCallStack.Run`, which goes on on a new thread with a 16 MB stack when the current one is nearly full, at most two at once; past them the program ends with `mlr: the DSL program nests or recurses too deeply.`, exit 1.
- mlr 6.24.0 at 5,000 levels answers every construct in Context (exit 0). At 100,000 it answers parentheses, `-`, `**`, `+`, ternaries, calls and `if` blocks in 1 to 5 seconds. A recursive `func` of 40,000 calls took it 41 seconds; one without an end gave no answer in 550.
- Before: 21 of 26 generated programs of 5,000 levels ended snip in a stack overflow, native and managed. After: all 26, and 24 runs of `-v`, `-d`, `-D` and `-w` at 1,500 levels, give mlr's exit code and bytes (native build).
- Speed, native build, 300,000 records, processor time, best of five, before and after: expressions and `if` 1.44 s and 1.39 s; nested function calls 2.25 s and 2.28 s; indexed out-of-stream variables 0.95 s and 0.92 s.
- A map literal directly inside a map literal is no longer copied at each level: 5,000 levels took time with the square of the depth.
- Values nested deeply (20,000 maps read from JSON) pass through assignment, `emit`, `emitp`, lashed emits, `unset`, the `for` loops and `filter`; text of one (`str s = $a`, `print`) still overflows in `MillerJsonEncoder`, which is BL-663's.
- Filed: BL-667, a `then` chain of 30,000 verbs overflows in `MillerChain`.
- `touches` gained the ADR and its index row, which criterion 3 asks for. No task in Doing names them.
- Checked: the 115 affected test projects and the format pass; both libraries have 100% line and branch coverage, worst CRAP 10. Miller differential tests: 700 passed, 1 skipped, 1 failed (`--ifs-regex "*"`, BL-587).
- Only run on Windows here; the check asks for the stack that is left, so a 512 KB macOS thread is covered by the tests' 256 KB one, and CI runs them on Linux and macOS.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a8618af7 b7fe9b85 3f6b4456 96de3cbe.
- 2026-12-23: Doing -> Done. 5,000 levels of every construct answer as mlr 6.24.0 does; deeper or endless recursion ends with an error and exit 1 (ADR-0254).
