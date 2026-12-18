---
id: BL-242
title: Finish BL-214: prove jq's evaluator core against jq-1.8.2 and pass the quality gates
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary, Original/Jq/Snip.Jq.Evaluator.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-242 — Finish BL-214: prove jq's evaluator core against jq-1.8.2 and pass the quality gates

## Goal

Everything BL-214 asked for holds together: Snip.Jq.Evaluator runs a parsed jq program as a generator over values with paths, assignment, reduce, foreach, try/catch, label/break, closures, $ENV, $__loc__, input/inputs and the builtin catalogue, and the library passes every quality gate.

## Context

The last part of BL-214, after BL-243 (engine and catalogue), BL-239 (paths and assignment), BL-240 (core C builtins) and BL-241 (builtin.jq). Check BL-214's acceptance criteria one by one against the merged library, add any missing measured unit test, and bring Snip.Jq.Evaluator.UnitLibrary to 100% line and branch coverage, complexity at most 10 and CRAP at most 30. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [ ] Each construct and core builtin BL-214 names has a unit test against values measured from jq-1.8.2.
- [ ] The builtin catalogue interface lets a library register a function, shown by a unit test.
- [ ] The `foo/0 is not defined` compile error renders as Jq.md measures, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 86ae1bf6 636e2256 5d24f5da 820b28fd.
