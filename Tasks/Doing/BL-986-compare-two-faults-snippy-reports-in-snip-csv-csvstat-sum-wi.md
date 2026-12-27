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
completed:
---
# BL-986 — Compare two faults Snippy reports in snip csv: csvstat --sum with --decimal-format %d, and csvjson of a point at 0,0

## Goal

snip csv does what csvkit does for both cases.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.2 on Windows, writing recipes, and compared none of it with the upstream: measure the pinned program first, on current code. Where snip copies the upstream, keep it and say so in the Notes. 1: `csvstat -c v --sum --decimal-format %d -G s.csv` with 24000 and 500 in v printed 245 (expected 24500). 3: `csvjson --lat latitude --lon longitude g.csv` with a row at 0,0 exited 1 with `TypeError: argument of type 'NoneType' is not a container or iterable`; with `--no-bbox` the row got `"geometry": null`. csvkit has no release binary: use its container (Sandbox/upstream-containers).

## Acceptance criteria

- [ ] The Notes give what csvkit prints for both, a differential case covers each, and snip matches byte for byte.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: a44a6653.
