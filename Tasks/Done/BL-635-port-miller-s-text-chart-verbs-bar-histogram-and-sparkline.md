---
id: BL-635
title: Port Miller's text chart verbs: bar, histogram and sparkline
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Charts.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Charts.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerChartsVerbsDifferentialTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/ShapeFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats/ShapeFunctionsTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-635 — Port Miller's text chart verbs: bar, histogram and sparkline

## Goal

`bar`, `histogram` and `sparkline` draw what mlr 6.24.0 draws.

## Context

See ADR-0233. Upstream: `pkg/transformers/{bar,histogram,sparkline}.go`.

- `bar --lo 0 --hi 4 -f a` turns `1` into ten `*` and thirty `.`; a value below `--lo` starts with `#`. `--auto` holds every record.
- `histogram --lo 0 --hi 4 --nbins 2 -f a` emits `bin_lo=0,bin_hi=2,a_count=1` per bin; `-s` emits one sparkline record per field; `-o` prefixes the names.
- `sparkline -f a` emits `field=a,n=2,lo=1,hi=3,sparkline=...`; on a column with an empty value the sparkline is `(error)`.
- Security: `--nbins` and `-w` size memory. Measure mlr with `--nbins 0`, a negative number and 2000000000, and never let Snip end in an unhandled exception.

## Acceptance criteria

- [x] For each of the three verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerChartsVerbsDifferentialTests`.
- [x] `histogram` matches mlr for `--auto`, `-s`, `-o`, two fields and a value equal to `--hi`.
- [x] `bar` matches mlr for `--auto` and for values below, at and above the limits.
- [x] A unit test pins what a zero, a negative and a very large `--nbins` and `-w` give, with no unhandled exception.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Charts.UnitLibrary passes every gate.

## Notes

- `touches` widened by the DSL's `sparkline` and its test, which no other task in Doing names: the verb draws with it, and it gave
  every tick as the lowest where a NaN follows the first number; mlr leaves the range alone.
- ADR-0287: a bar has at most 1,048,576 characters and a histogram at most as many bins; mlr's panics keep exit 2.
- `bar.go`, `histogram.go` and `sparkline.go` import only Go's library and Miller's own packages, so no other notice is due.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Deferred -> Backlog. BL-425 (Normal) cannot finish mlr -L without it, so it is raised from Low to Normal.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3801ccb5 a3197ed6 b4567d86 c2327240 56e0aff2.
- 2026-12-23: Doing -> Done. bar, histogram and sparkline match mlr 6.24.0; the Miller differential tests pass but the one BL-587 tracks.
