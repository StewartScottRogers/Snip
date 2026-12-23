---
id: BL-569
title: Pin Miller DSL functions given a collection holding bytes against mlr 6.24.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder/MillerCollation.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/HigherOrder/SortFunctionTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-569 — Pin Miller DSL functions given a collection holding bytes against mlr 6.24.0

## Goal

Every Miller DSL stats function given an array or map that holds bytes answers as the pinned mlr 6.24.0 does, and never crashes.

## Context

Found in BL-275, which pinned functions given bytes as an argument. A collection holding bytes still goes wrong: `snip data -n put 'end{print median([1,bytes("hi")])}'` ends with an unhandled exception, because `Stats/MillerCollation.cs` has no rank for bytes. Measured on mlr 6.24.0: `sort_collection([bytes("hi"),bytes("a")])` gives `["61", "6869"]`, `sort_collection([1,bytes("hi")])` gives `[1, "6869"]`, `median([1,bytes("hi")])` gives bytes `6869`, `maxlen([1,bytes("hi")])` gives 4 (the hex text), `mode([bytes("hi"),bytes("a")])` gives bytes `6869`, and `sum`, `mean` and `sparkline` give `(error)`. mlr stops with an internal coding error for `variance`, `stddev`, `skewness` and `kurtosis`; snip gives an error where `depth` does the same (ADR-0102). `HigherOrder/MillerCollation.cs`, which orders the `sort` function, may need the same rank: measure it.

## Acceptance criteria

- [x] A unit test calls every word-named Stats function that takes a collection with `[bytes("hi"),bytes("a")]` and with `[1,bytes("hi")]`, and pins the answer measured on mlr 6.24.0.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- BL-522 found on 2026-12-23 that the crash in Context is already gone, and that the stats functions matched mlr on the collections it tried,
  apart from `null_count` (BL-521). Measure first: only the test may be left to write.
- Measured on 2026-12-23: snip already matched mlr 6.24.0, so only tests were added (`Stats/BytesElementTests.cs`, `HigherOrder/SortFunctionTests.cs`)
  and no library file changed. About 5,000 calls were compared, by `typeof` and printed text, not stderr: every stats function, and `sort` with each flag
  and three comparators, on arrays and maps holding bytes (empty, equal and of different lengths) alone and beside int, float, string, empty,
  boolean, null, error, array and map, and on empty collections.
- The only differences are where mlr stops with an internal coding error (`variance`, `stddev`, `meaneb`, `skewness`, `kurtosis`): snip gives
  `(error)`, as ADR-0102 and ADR-0108 decide.
- mlr 6.24.0 has no `sort_by_value` or `sort_by_key`: both programs answer `mlr: function name not found` and exit 1.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a60fcb5e 73618814.
- 2026-12-23: Doing -> Done. Tests pin mlr 6.24.0's answers for every stats function and sort given a collection holding bytes; the library already matched.
