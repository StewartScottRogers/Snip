---
id: BL-243
title: Port jq's evaluator engine and builtin catalogue into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210, BL-211, BL-213]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Snip.Jq.Evaluator.UnitLibrary.csproj, Original/Jq/Snip.Jq.Evaluator.UnitTests/Snip.Jq.Evaluator.UnitTests.csproj, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Catalogue, Original/Jq/Snip.Jq.Evaluator.UnitTests/Catalogue, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-243 — Port jq's evaluator engine and builtin catalogue into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator runs a parsed jq program (Snip.Jq.Parser's syntax tree) as a generator over Snip.Jq.Json values, and a library can register a builtin function in its catalogue.

## Context

Engine: identity, .., constants, strings with interpolation, index/slice/iterate and the ? forms, array and object construction, pipe, comma, negation, arithmetic, comparison, and/or, //, if/elif/else, variables and destructuring patterns (including ?//), function definitions, closures and recursion, reduce, foreach (2 and 3 argument), try/catch and error values, label/break, $ENV, $__loc__, and input/inputs through an input source the host supplies. Compile-time resolution reports an undefined function as `jq: error: foo/0 is not defined at <top-level>, line 1:` and exit 3, as Jq.md measures. Catalogue: the interface a builtin implements (name, arity, C-function cartesian argument semantics) and a catalogue the host fills (ADR-0081). Runtime errors carry jq's message (e.g. `null (null) and number (1) cannot be added`), rendered with Snip.Jq.Json's writer (BL-211); the host prefixes `jq: error (at <stdin>:0): `. Add the Parser and Json project references here. Path tracking and assignment are BL-239; the C builtins are BL-240; builtin.jq is BL-241. Code in Engine and Catalogue, tests in the same subfolders of the test project. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [x] Each construct named above has a unit test whose expected output was measured from jq-1.8.2.
- [x] A unit test registers a builtin through the catalogue interface and calls it from a program.
- [x] The `foo/0 is not defined` compile error renders as Jq.md measures, pinned by a unit test.
- [x] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ff14bfa4 9a40fd34 5d24f5da afa6a2f6.
- 2026-12-17: Doing -> Done. Snip.Jq.Evaluator runs parsed jq programs as generators with jq-1.8.2's outputs, errors and compile errors, and builtins register through JqBuiltinCatalogue
