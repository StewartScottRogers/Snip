---
id: BL-423
title: snip data --seed gives mlr 6.24.0's random numbers
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-423 — snip data --seed gives mlr 6.24.0's random numbers

## Goal

With --seed, urand, urandint, urand32, urandrange and urandelement give the same numbers as the pinned mlr 6.24.0.

## Context

Measured in BL-176: mlr --icsv --ojson --seed 1 put '$r = urandint(1,1000)' in.csv gives 605 and 941; snip data gives 249 and others, because MillerDslSeams seeds System.Random. Miller seeds Go's math/rand (read pkg/lib/rand.go at v6.24.0; BSD-2-Clause). Port the generator by hand into Snip.Miller.Dsl.Functions as an IMillerRandomSource (BCL only), then have MillerDslSeams.FunctionContext use it for --seed.

## Acceptance criteria

- [ ] snip data --icsv --ojson --seed 1 put '$r = urandint(1,1000)' in.csv gives mlr 6.24.0's bytes, pinned by a unit test.
- [ ] Each of urand, urand32, urandint, urandrange and urandelement with --seed matches a value measured from mlr 6.24.0, pinned by unit tests.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 35cfe6cb 1e91ee40.
