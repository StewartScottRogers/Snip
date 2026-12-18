---
id: BL-171
title: Port Miller's stats verbs into Snip.Miller.Verbs.Stats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-171 — Port Miller's stats verbs into Snip.Miller.Verbs.Stats

## Goal

Snip.Miller.Verbs.Stats implements stats1, stats2, count, count-distinct, merge-fields, top, step as record transformers, each parsing its own flags and producing mlr 6.24.0's records and messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate the matching files of pkg/transformers. Each verb is its own file implementing the record-transformer contract of Snip.Miller.Records (one project reference, no other Miller part), with a parser for its flags (mlr help verb <name> lists them) and a registration entry the wiring task can enumerate. Flag errors print as Miller does, e.g. mlr head: could not scan flag "x" argument "x" as int and mlr sort: option "-q" not recognized (Miller.md, Errors).

## Acceptance criteria

- [x] Each of stats1, stats2, count, count-distinct, merge-fields, top, step accepts every flag mlr help verb <name> lists for it in 6.24.0, and its output records for a unit-test fixture match the pinned binary's, measured and pinned per verb.
- [x] Each verb's flag errors give mlr 6.24.0's exact message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Stats.UnitLibrary passes every gate.

## Notes

- Every verb's records, flag errors and run-time errors were measured from mlr 6.24.0 on 16 DKVP fixtures and pinned as 314 generated cases (`<Verb>VerbTests.cs`); 428 tests in all.
- Contract for BL-176, Go-faithful Exp/Log and the known differences from mlr: ADR-0132. BL-176 should write no records from a run that ends in `VerbRuntimeException` (mlr loses them).
- Not measurable as mlr does it: shift_lead/slwin counts beyond 2^31-1 (mlr runs out of memory; Snip refuses at flag time); RE2-only regex errors keep .NET wording.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8f472574 5ac46e50 c59d82ef.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8f472574 5ac46e50 c59d82ef.
- 2026-12-18: Doing -> Done. All seven stats verbs ported; 314 measured mlr 6.24.0 cases pinned; build, fast tests and quality gates pass
