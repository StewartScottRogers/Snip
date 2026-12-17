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
completed:
---
# BL-214 — Port jq's evaluator core into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator runs a parsed jq program as a generator over values: paths, assignment, reduce, foreach, try/catch, label/break, closures, $ENV, $__loc__, input/inputs, and the builtin catalogue the Builtins libraries register into.

## Context

Filed by BL-026. Port the core C builtins the language needs (length, keys, type, error, empty, not, path, getpath, has, in, input, debug, stderr, input_filename, halt, halt_error, env, builtins, and any other src/builtin.c function that is in no Builtins family) and src/builtin.jq's jq-defined builtins. Runtime error message form: `jq: error (at <stdin>:0): x`; undefined function: `foo/0 is not defined` (compile error, exit 3). Modules (import/include, -L, ~/.jq) are a later task (Modules subfolder). jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Each construct and core builtin above has a unit test against values measured from jq-1.8.2.
- [ ] The builtin catalogue interface lets a library register a function, shown by a unit test.
- [ ] The `foo/0 is not defined` compile error renders as Jq.md measures, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d07aeae7 636e2256 5d24f5da 820b28fd.
