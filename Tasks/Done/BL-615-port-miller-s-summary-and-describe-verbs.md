---
id: BL-615
title: Port Miller's summary and describe verbs
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-636]
touches: [Original/Miller/Snip.Miller.Verbs.Summaries.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Summaries.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSummariesVerbsDifferentialTests.cs, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-615 — Port Miller's summary and describe verbs

## Goal

`summary` and `describe` report on a table's columns as mlr 6.24.0 does.

## Context

See ADR-0233: this family may reference `Snip.Miller.Verbs.Stats` for `Stats1Statistic`. Upstream: `pkg/transformers/{summary,describe}.go`.

- `summary` shows `field_type count mean min max null_count distinct_count` by default, printed as `field_type count null_count distinct_count mean min max`; `--all`, `-a` and `-x` choose. Mixed types join as `int-empty`. Statistics that do not apply are left out of that field's record (PPRINT shows `-`). An unknown name gives `mlr summary: summarizer "nosuch" not found`, exit 1.
- `--transpose` turns the table; measure which way round is the default before trusting the help text.
- `describe` emits a `types` map and a `values` array, flattened for tabular output; `-n 0` leaves `values` out.

## Acceptance criteria

- [x] `--help`, each option, an unknown option and a missing value of both verbs match mlr 6.24.0 in `MillerSummariesVerbsDifferentialTests`.
- [x] `summary --all`, each summarizer alone by `-a`, `-x` and `--transpose` match mlr on a table with integers, floats, text, empty values and a column missing from some records.
- [x] `describe` matches mlr to JSON and to CSV, with `-n` below and above a column's distinct count.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Summaries.UnitLibrary passes every gate.

## Notes

- 2026-12-23: Statistics that do not apply are empty, not left out: PPRINT shows an empty value as `-`. By default each field is a record; `--transpose` gives a record for each summarizer.
- `describe -n` without a value makes mlr panic, exit 2. The test compares the exit code and the panic's first line; the goroutine trace, whose addresses differ on every run, is left out as ADR-0124 decided.
- `summary` keeps a field's values once, and only when a quartile is asked for; each quartile's own list lives only while it is read.
- `touches` widened by `Documentation/Product/Upstreams/Miller.md`, whose table of ported verbs named neither verb; no task in Doing names it.
- mlr's main flags `-S`, `-A` and `--ofmt` are not ported (BL-426), so `summary` is not compared under them. Equal values written differently can give another quartile text past twelve values: BL-662.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f88df258 fc217bfe 7a9cb466 e29d6bb3.
- 2026-12-23: Doing -> Done. snip data summary and describe match mlr 6.24.0 on tables and nested JSON.
