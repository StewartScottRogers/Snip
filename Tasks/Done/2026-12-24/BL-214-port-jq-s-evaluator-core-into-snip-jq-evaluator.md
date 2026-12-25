---
id: BL-214
title: Port jq's evaluator core into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210, BL-213]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary, Original/Jq/Snip.Jq.Evaluator.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-214 — Port jq's evaluator core into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator runs a parsed jq program as a generator over values: paths, assignment, reduce, foreach, try/catch, label/break, closures, $ENV, $__loc__, input/inputs, and the builtin catalogue the Builtins libraries register into.

## Context

Filed by BL-026. Port the core C builtins the language needs (length, keys, type, error, empty, not, path, getpath, has, in, input, debug, stderr, input_filename, halt, halt_error, env, builtins, and any other src/builtin.c function that is in no Builtins family) and src/builtin.jq's jq-defined builtins. Runtime error message form: `jq: error (at <stdin>:0): x`; undefined function: `foo/0 is not defined` (compile error, exit 3). Modules (import/include, -L, ~/.jq) are a later task (Modules subfolder). jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] The work was done elsewhere: BL-239 to BL-243, all in `Done`.

## Notes

- 2026-12-17 (lane 1): The evaluator library is an empty scaffold (no code, no references to Parser or Json), and the task covers a whole jq interpreter plus every core C builtin and src/builtin.jq: far beyond one 80-turn run. Split before any edit into BL-243 (engine and builtin catalogue, also waits on BL-211 because runtime error messages dump values with the writer), BL-239 (path expressions and assignment), BL-240 (core C builtins), BL-241 (builtin.jq prelude) and BL-242 (the rest: BL-214's criteria checked together and the quality gates). Each subtask owns its own subfolder of the library and tests, so they never overlap. BL-215..BL-219 now depend on the new IDs instead of BL-214.

Closed by BL-928 as already done elsewhere: BL-239 to BL-243.

The criteria before that, none of them ticked:

- Each construct and core builtin above has a unit test against values measured from jq-1.8.2.
- The builtin catalogue interface lets a library register a function, shown by a unit test.
- The `foo/0 is not defined` compile error renders as Jq.md measures, pinned by a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d07aeae7 636e2256 5d24f5da 820b28fd.
- 2026-12-17: Doing -> Deferred. Split into BL-243, BL-239, BL-240, BL-241, BL-242
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: be545322.
- 2026-12-24: Doing -> Done. No open work: done by BL-239 to BL-243 (ADR-0395, BL-928).
