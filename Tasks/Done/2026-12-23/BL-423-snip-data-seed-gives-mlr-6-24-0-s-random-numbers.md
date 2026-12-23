---
id: BL-423
title: snip data --seed gives mlr 6.24.0's random numbers
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitTests/MillerSeededRandomTests.cs, Documentation/Planning/Decisions/ADR-0243-miller-random-numbers-port-gos-math-rand-generator.md, Documentation/Planning/Decisions/ADR-0106-miller-math-functions-port-gos-math-where-the-bcl-differs.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-423 — snip data --seed gives mlr 6.24.0's random numbers

## Goal

With --seed, urand, urandint, urand32, urandrange and urandelement give the same numbers as the pinned mlr 6.24.0.

## Context

Measured in BL-176: mlr --icsv --ojson --seed 1 put '$r = urandint(1,1000)' in.csv gives 605 and 941; snip data gives 249 and others, because MillerDslSeams seeds System.Random. Miller seeds Go's math/rand (read pkg/lib/rand.go at v6.24.0; BSD-2-Clause). Port the generator by hand into Snip.Miller.Dsl.Functions as an IMillerRandomSource (BCL only), then have MillerDslSeams.FunctionContext use it for --seed.

## Acceptance criteria

- [x] snip data --icsv --ojson --seed 1 put '$r = urandint(1,1000)' in.csv gives mlr 6.24.0's bytes, pinned by a unit test.
- [x] Each of urand, urand32, urandint, urandrange and urandelement with --seed matches a value measured from mlr 6.24.0, pinned by unit tests.

## Notes

- Licences (ADR-0003, ADR-0243): Miller v6.24.0 is BSD-2-Clause. Go is BSD-3-Clause, confirmed from `LICENSE` at go1.26.10, the toolchain version the pinned mlr names, before its source was read.
- `GoRandomGenerator` ports `src/math/rand/rng.go`; `GoRandomSeedTable` was copied from it by a script and compared value for value.
- Measured with both executables: for twelve seeds (0, negative, very large and hexadecimal among them), 100,000 draws each across all five functions gave identical bytes.
- `touches` widened: `MillerSeededRandomTests.cs` is a new file, for the first criterion's command line; ADR-0243, its index row and ADR-0106, whose statement on seeded numbers it replaces. No other task in Doing named them.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 35cfe6cb 1e91ee40.
- 2026-12-22: Doing -> Done. Go's generator ported; five functions match mlr 6.24.0 for twelve seeds over 100,000 draws each.
