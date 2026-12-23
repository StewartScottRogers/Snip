---
id: BL-600
title: Write csvstat's --json and repr(float) through Snip.Csvkit.Agate's shared json encoder
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-315]
touches: [Original/Csvkit/Snip.Csvkit.Csvstat.UnitLibrary/Reports/CsvstatJsonReport.cs, Original/Csvkit/Snip.Csvkit.Csvstat.UnitLibrary/Formatting/PythonFloatFormat.cs, Original/Csvkit/Snip.Csvkit.Csvstat.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-600 — Write csvstat's --json and repr(float) through Snip.Csvkit.Agate's shared json encoder

## Goal

csvstat writes `--json` and every float through the one translation of CPython's `json` and `repr(float)` in `Snip.Csvkit.Agate`, not its own copy.

## Context

BL-315 (ADR-0224) gave csvjson and in2csv one `PythonJsonEncoder` and `PythonFloat`. csvstat still has a copy of each: `Reports/CsvstatJsonReport.cs` (the encoder, with `default_float_decimal`) and `PythonFloatFormat.Repr`. The copies differ on a huge `-i`: csvstat raises `OverflowError` above 2147483647, the shared encoder `MemoryError` up to 2^63-1 and `OverflowError` past it. csvstat hands `json.dump` an `int`, which the shared encoder takes as a `BigInteger`.

## Acceptance criteria

- [ ] csvstat has no JSON encoder and no `repr(float)` of its own; `default_float_decimal` is its `default`.
- [ ] Every csvstat tool test passes unchanged.
- [ ] A huge `-i` ends as csvkit 2.2.0 ends, measured in the ADR-0195 container and pinned by a test.
- [ ] Every changed library is at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
