---
id: BL-986
title: Compare two faults Snippy reports in snip csv: csvstat --sum with --decimal-format %d, and csvjson of a point at 0,0
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit, Conformance/Csvkit]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-986 — Compare two faults Snippy reports in snip csv: csvstat --sum with --decimal-format %d, and csvjson of a point at 0,0

## Goal

snip csv does what csvkit does for both cases.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 1: `csvstat -c v --sum --decimal-format %d -G s.csv` with 24000 and 500 in v printed 245 (expected 24500). 3: `csvjson --lat latitude --lon longitude g.csv` with a row at 0,0 exited 1 with `TypeError: argument of type 'NoneType' is not a container or iterable`; with `--no-bbox` the row got `"geometry": null`. csvkit has no release binary: use its container (Sandbox/upstream-containers).

## Acceptance criteria

- [x] The Notes give what csvkit prints for both, a differential case covers each, and snip matches byte for byte.

## Notes

Neither is a fault in snip: csvkit 2.2.0 (measured in the Linux container, 2026-12-27) does both, so snip keeps them. No product code changed.

- `csvstat -c v --sum --decimal-format %d -G` over 24000 and 500 prints `245`; without `-G`, `24,5`; without `--decimal-format`, `24500`; `%.0f -G` also `245`. csvkit strips trailing zeroes, then a trailing point, from whatever the format gives (csvstat.py `format_decimal`), so it needs a format with a decimal point. Exit 0.
- `csvjson --lat latitude --lon longitude` with a row at 0,0 exits 1 with `TypeError: argument of type 'NoneType' is not a container or iterable` and no standard output. With `--no-bbox` or `--stream` it exits 0 and that row has `"geometry": null` (`if lon and lat`).
- Differential cases: `DecimalFormatWithoutDecimalPoint_StripsTrailingZeroes_MatchesCsvkit` and `PointAtZeroZero_HasNoGeometry_MatchesCsvkit`; all 23 csvstat and csvjson differential tests passed in the container. Unit tests already pinned both (`CsvstatToolTests`, `CsvjsonToolTests`).
- Noted in `KnownDifferences.txt`: the path agate's warnings name.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: a44a6653.
- 2026-12-27: Doing -> Done. Both behaviours are csvkit 2.2.0's own; differential cases now pin them and pass.
