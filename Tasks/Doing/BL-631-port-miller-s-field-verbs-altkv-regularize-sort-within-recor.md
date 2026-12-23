---
id: BL-631
title: Port Miller's field verbs: altkv, regularize, sort-within-records, template, sparsify, remove-empty-columns, unspace and case
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFieldsVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-631 — Port Miller's field verbs: altkv, regularize, sort-within-records, template, sparsify, remove-empty-columns, unspace and case

## Goal

The eight verbs that choose, order or rename a record's fields answer as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/transformers/{altkv,regularize,sort_within_records,template,sparsify,remove_empty_columns,unspace,case}.go`. One line each in `FieldsVerbCatalogue`.

- `case` changes letter case and writes no file. Its help says it defaults to all fields, but measured `case -f a` without a style gives `mlr case: case option must be specified using one of -u, -l, -s, -t`, exit 1. Measure Unicode letters and title case; .NET's culture must not matter.
- `template -t` reads a file through `VerbSurroundings`: a missing one gives `mlr template: cannot read template file: open nosuch.csv: ...` with the platform's reason, exit 1. Neither `-f` nor `-t` gives `mlr template: -f or -t is required`.
- `sort-within-records -r` is recursive without a regex and a pattern with one; `(` gives `mlr sort-within-records: cannot compile regex [(]`, exit 1. `-n` is natural order.
- `remove-empty-columns` holds every record until the end.

## Acceptance criteria

- [ ] For each of the eight verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerFieldsVerbsDifferentialTests`.
- [ ] `case` with `-k`, `-v`, `-f` and each of `-u -l -s -t` matches mlr on a value with non-ASCII letters.
- [ ] `template -t` with a good and a missing file matches mlr, the missing file's reason per platform as `MillerRunsAndErrorsDifferentialTests` does.
- [ ] `sort-within-records -r` on nested JSON matches mlr.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Fields.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 392ae9a3 e26391fc 0b80e828 4358eb9b 8d71be34.
