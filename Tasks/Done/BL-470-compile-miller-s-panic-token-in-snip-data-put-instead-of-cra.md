---
id: BL-470
title: Compile Miller's %%%panic%%% token in snip data put instead of crashing
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-225]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslCompiler.Expressions.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslPutMeasuredTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/MillerDslException.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-27
---
# BL-470 — Compile Miller's %%%panic%%% token in snip data put instead of crashing

## Goal

`snip data -n put '$x = true || %%%panic%%%'` runs as mlr 6.24.0 runs it, instead of ending in an unhandled .NET exception.

## Context

The lexer and parser know Miller's `%%%panic%%%` token (node type `Panic`), but `DslCompiler`'s expression compilers have no entry for it, so any program holding it ends with `KeyNotFoundException: The given key 'Panic' was not present in the dictionary`. Found by BL-225. Measured with mlr 6.24.0: `mlr -n put 'end { print true || %%%panic%%% }'` prints `true`, exit 0; `end { print false || %%%panic%%% }` stops with exit 2 and a Go panic trace beginning `panic: Internal coding error detected at file leaves.go line 740: Panic token was evaluated, not short-circuited.`. The trace's goroutine lines cannot be matched; decide the text as ADR-0098 and ADR-0124 do for Go panics.

## Acceptance criteria

- [x] A program where `%%%panic%%%` is short-circuited gives mlr's output and exit code, pinned by a unit test in Snip.Miller.Dsl.Evaluator.UnitTests.
- [x] A program that evaluates `%%%panic%%%` stops with mlr's exit code and first stderr line, with no unhandled .NET exception, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- `DslCompiler`'s leaf compilers now have a `Panic` entry that stops with exit 2 and the panic's first line (ADR-0124), so no new ADR was needed.
- 24 command lines run through mlr 6.24.0 and the built `snip data` (short-circuits, evaluated in print, assignment, map, built-in, function, bare statement, filter, `for`, `emit`, `unset`, assignment target): stdout, exit code and first stderr line matched.
- `touches` widened by `MillerDslException.cs`: its `ExitCode` doc comment said 2 only for unported features; no other task in Doing names it. One line added to `KnownDifferences.txt` for the goroutine trace.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: cb4f4fb7 6dd363ff 7126d4c3.
- 2026-12-27: Doing -> Done. snip data put and filter run the %%%panic%%% token as mlr does: skipped when short-circuited, exit 2 with mlr's panic line when evaluated.
