---
id: BL-631
title: Port Miller's field verbs: altkv, regularize, sort-within-records, template, sparsify, remove-empty-columns, unspace and case
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerFieldsVerbsDifferentialTests.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/MillerRegex.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/MillerRegexTests.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions/ADR-0258-miller-s-field-verbs-carry-go-s-case-tables-and-share-reshape-s-sort-sources.md, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] For each of the eight verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerFieldsVerbsDifferentialTests`.
- [x] `case` with `-k`, `-v`, `-f` and each of `-u -l -s -t` matches mlr on a value with non-ASCII letters.
- [x] `template -t` with a good and a missing file matches mlr, the missing file's reason per platform as `MillerRunsAndErrorsDifferentialTests` does.
- [x] `sort-within-records -r` on nested JSON matches mlr.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Fields.UnitLibrary passes every gate.

## Notes

- `touches` widened: `MillerRegex` now matches in linear time (names are untrusted input), the licence of golang.org/x/text is recorded in Miller.md and THIRD-PARTY-NOTICES.txt because `case` follows its `cases` package, and ADR-0258 holds the decisions. No task in Doing named these files.
- `-n` is facette/natsort, already ported for `reshape`; its sources are compiled into this library from there.
- Known differences, filed: BL-674 (byte order mark, folder and order of errors of `template -t`), BL-675 (`case -l` past 128 bytes).
- Measured on Windows: MillerFieldsVerbsDifferentialTests 70 passed, 1 skipped (the missing file with the Unix reason, which CI runs on Linux and macOS).
- Deeply nested JSON: `sort-within-records -r` walks maps without recursion, and `altkv` gives the bytes of mlr on 20,000 nested arrays, but `sparsify` overflows the stack there, because `json_stringify` recurses; BL-663 names that walk.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 392ae9a3 e26391fc 0b80e828 4358eb9b 8d71be34.
- 2026-12-23: Doing -> Done. Eight verbs ported; tests, gates and differential tests pass.
