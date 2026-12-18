---
id: BL-170
title: Port Miller's reshape verbs into Snip.Miller.Verbs.Reshape
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary/RecordContext.cs, Original/Miller/Snip.Miller.Records.UnitTests/RecordContextTests.cs, Documentation/Planning/Decisions/ADR-0124-miller-reshape-verbs-contract-and-known-differences.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-170 — Port Miller's reshape verbs into Snip.Miller.Verbs.Reshape

## Goal

Snip.Miller.Verbs.Reshape implements reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt as record transformers, each parsing its own flags and producing mlr 6.24.0's records and messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate the matching files of pkg/transformers. Each verb is its own file implementing the record-transformer contract of Snip.Miller.Records (one project reference, no other Miller part), with a parser for its flags (mlr help verb <name> lists them) and a registration entry the wiring task can enumerate. Flag errors print as Miller does, e.g. mlr head: could not scan flag "x" argument "x" as int and mlr sort: option "-q" not recognized (Miller.md, Errors).

## Acceptance criteria

- [x] Each of reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt accepts every flag mlr help verb <name> lists for it in 6.24.0, and its output records for a unit-test fixture match the pinned binary's, measured and pinned per verb.
- [x] Each verb's flag errors give mlr 6.24.0's exact message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Reshape.UnitLibrary passes every gate.

## Notes

- 2026-12-18: touches widened from the two Reshape projects to add `RecordContext.HeaderFieldNames` (Records; no task in Doing touches it), which `unsparsify --from-header`/`--only-header` read as Go reads `context.HeaderFieldNames`, and the ADR recording the verbs' contract and known differences.
- 2026-12-18: Translated from Miller v6.24.0 `pkg/transformers` (BSD-2-Clause). `ReshapeVerbCatalogue` lists one entry per verb (name, measured `--help`, parser); `VerbParseResult.Construct` is the second pass and throws `VerbConstructionException` on a bad regex (ADR-0124). 77 fixture rows (records, and `typeof` types for the 72 DKVP ones) and 54 error rows measured on mlr 6.24.0 and pinned; `reshape -S -n` ports natsort and Go's `sort.SliceStable` (pinned on 45- and 23-key fixtures). Known differences in ADR-0124: duplicate field names from `nest`, Go's panics on `sec2gmt ''` and `-r '"i'`, extreme `sec2gmt` times. For BL-176: fill `RecordContext.HeaderFieldNames` in the readers and `VerbConstructionOptions.InferType` from `-S`/`-A`/`-O`.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81e7338a 5ac46e50 721f776f.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 81e7338a 5ac46e50 721f776f.
- 2026-12-18: Doing -> Done. Snip.Miller.Verbs.Reshape ports reshape, nest, unsparsify, fill-down, fill-empty and sec2gmt with mlr 6.24.0's records, flags and messages, listed in ReshapeVerbCatalogue for the wiring
