---
id: BL-241
title: Port jq's builtin.jq definitions into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude, Original/Jq/Snip.Jq.Evaluator.UnitTests/Prelude, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompiler.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqCompilation.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Functions.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqCoreBuiltins.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqStrIndicesBuiltin.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core/JqStrIndicesBuiltinTests.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0139-jq-builtin-jq-is-a-prelude-bound-only-where-its-calls-resolve.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-241 — Port jq's builtin.jq definitions into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator loads jq-1.8.2's src/builtin.jq definitions (map, select, recurse, in, inside, first, last, nth, until, while, repeat, limit, any, all, flatten, range/1 and /3, walk, isvalid, add/1, INDEX, IN, combinations, splits, and the rest of the file not owned by a Builtins.* task) so programs can call them.

## Context

Translate src/builtin.jq at tag jq-1.8.2 into a prelude the engine compiles once and binds before the user's program, in Prelude; tests in Prelude. Definitions whose family is owned by a Builtins.* task (BL-216 Strings, BL-217 Math, BL-218 Paths, BL-219 Dates) stay with that task: check their Goal lines first. `builtins` lists each definition once, as jq does. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [x] Every builtin.jq definition this task owns has a unit test whose expected output was measured from jq-1.8.2.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Plan and outcome (ADR-0139): `Prelude/JqPrelude` holds builtin.jq's own text for the definitions this task owns (map, select, sort_by/group_by/unique_by/max_by/min_by, add/0-1, map_values, recurse/0-2, reverse, indices/index/rindex, isfinite and the type selectors, flatten, range/1 and /3, while, until, limit, skip, first/0-1, isempty, all/any 0-2, nth/1-2, last/0, combinations/0-1, transpose, in, inside, repeat, walk, INDEX, JOIN, IN). `JqCompiler` binds each definition whose calls resolve against the intrinsics and catalogue, before the program's own.
- Left to the Builtins tasks, per their Goal lines: the string and regex family incl. splits, join, ascii_*, *trimstr (BL-216), abs (BL-217), the path family incl. paths, del, pick, to/from/with_entries, streams (BL-218), dates (BL-219). Already C/intrinsic: halt_error/0, error/1, inputs, debug/1, _assign, _modify.
- `isvalid` is not in jq-1.8.2 (measured: `isvalid/1 is not defined`, exit 3), so nothing was added for it.
- Touches widened (no task in Doing touches these): the compiler and compilation bind the prelude; `last/1` (bytecoded in builtin.c, not builtin.jq) became an engine intrinsic; `_strindices` (needed by indices) joined `Core/`.
- Not needed: BL-273's `?//` and `.a.b?` differences; no definition here uses them.
- Engine limit noted in the ADR: recursive generators (while/until/repeat/range/3/recurse) nest a C# generator per step, so very long runs are bounded by the stack.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9c676a90 afa6a2f6.
- 2026-12-18: Doing -> Done. snip's jq evaluator binds builtin.jq's definitions (map, select, limit, first, recurse, walk, INDEX...) path-capably; 124 measured cases
