---
id: BL-421
title: A DSL redirect to a format not yet ported exits 2 in snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-421 — A DSL redirect to a format not yet ported exits 2 in snip data

## Goal

put --oyaml -q 'tee > stdout, $*' answers 'snip data: the yaml format is not yet ported from Miller.' with exit 2, as other unported formats do (ADR-0168).

## Context

Found in BL-176: IDslRecordWriters.Create throws FormatException, and the evaluator prefixes it as 'mlr: ' and exits 1. So snip data prints 'mlr: snip data: the yaml format is not yet ported from Miller.' with exit 1. The seam needs a way to say 'not yet ported' (a distinct exception, or an exit code on the existing one) that the evaluator passes through unchanged.

## Acceptance criteria

- [ ] snip data --icsv --ojson put --oyaml -q 'tee > stdout, $*' in.csv writes the not-yet-ported line once on stderr and exits 2, pinned by a unit test.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c9b8e946.
