---
id: BL-310
title: Port the core of Miller's DSL evaluator and the put and filter verbs
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-310 — Port the core of Miller's DSL evaluator and the put and filter verbs

## Goal

Snip.Miller.Dsl.Evaluator runs parsed Miller programs over records, and put and filter work for every statement but emit, tee, dump and redirects, with the flags -f -e -s -x -q -S -F -v -p -E -X -d -D --explain -h.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. This is the part of BL-175 delivered under it: assignments with Miller's absent and empty rules, begin/end blocks, out-of-stream variables, typed locals, every control-flow statement, user functions and subroutines, unset, the filter statement, print/printn/eprint/eprintn, ENV, the context variables, M_PI, M_E and the separators.

## Acceptance criteria

- [x] Each statement kind listed in Context has a unit test whose output was measured with the pinned mlr 6.24.0.
- [x] Absent and empty semantics for assignment, arithmetic and comparison, and the runtime errors (type gates, type assertions, unknown functions), match mlr 6.24.0 in measured unit tests.
- [x] A part not yet ported fails with mlr: the DSL's <node> is not yet ported to snip. and exit 1.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ab8a738c 6818170e 41cfb11d 7126d4c3.
- 2026-12-18: Doing -> Done. Delivered under BL-175 (split for size, ADR-0150): evaluator, put and filter with 540 tests measured against mlr 6.24.0; 100% line and branch coverage.
