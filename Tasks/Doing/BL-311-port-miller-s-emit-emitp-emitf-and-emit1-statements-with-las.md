---
id: BL-311
title: Port Miller's emit, emitp, emitf and emit1 statements with lashed and indexed forms
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-311 — Port Miller's emit, emitp, emitf and emit1 statements with lashed and indexed forms

## Goal

put's emit, emitp, emitf and emit1 statements give mlr 6.24.0's records for every form: plain, indexed by names, lashed, with redirects.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. Go: pkg/dsl/cst/emit_emitp.go, emitf.go, emit1.go. Today DslCompiler answers EmitStatement and the others with the not-yet-ported message (DslSeamTests pins it); replace that.

## Acceptance criteria

- [ ] emit, emitp, emitf and emit1, alone, indexed (emit @x, "a", "b") and lashed (emit (@a, @b), "x"), each have a unit test whose records were measured with the pinned mlr 6.24.0.
- [ ] Emitting a non-map, absent or a map of non-maps gives mlr's output or message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2a39b321 dd078682 7126d4c3.
