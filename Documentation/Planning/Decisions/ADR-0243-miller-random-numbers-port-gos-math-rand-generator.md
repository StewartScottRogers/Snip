# ADR-0243: Miller's random numbers come from a port of Go's math/rand generator

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-423)

## Licences, recorded before any source was read (ADR-0003)

- Miller v6.24.0 is BSD-2-Clause (`LICENSE.txt` at the tag): "Copyright (c) 2015- John Kerl".
- Go is a work of its own, BSD-3-Clause (`LICENSE` at tag go1.26.10, the version the pinned `mlr`
  names as its toolchain): "Copyright 2009 The Go Authors". Whatever ships the port carries Go's notice
  beside Miller's. Both licences permit a translation.

## Context

`mlr --seed n` seeds Go's `math/rand` (`pkg/lib/rand.go`), and `urand`, `urand32`, `urandint`,
`urandrange` and `urandelement` all draw from that one generator, as the `bootstrap`, `sample`, `shuffle`
and `bootstrap-ci` verbs do (ADR-0233). ADR-0106 left the seeded numbers as .NET's, so
`snip data --seed 1` gave other numbers than mlr.

## Decision

- `GoRandomGenerator` ports `src/math/rand/rng.go` of go1.26.10: a register of 607 values, filled from the
  seed and a fixed table. `GoRandomSeedTable` holds the table, copied from Go's file by a script and
  compared with it value for value.
- `MillerRandomSource` takes a seed and draws Go's `Float64`, `Uint32` and `Int63` from one
  `GoRandomGenerator`. Like Go, `Float64` draws again when a draw rounds up to 1.
- There is one `MillerRandomSource` for a run, `MillerFunctionContext.RandomSource`. Every function and verb
  that needs a random number draws from it, in mlr's order.
- Without `--seed` the same generator starts from a random seed. mlr uses the clock and its process ID; the
  numbers differ on every run either way.

This replaces ADR-0106's statement that Go's seeded sequences are not matched.

## Consequences

Good: a script that relies on `--seed` gets mlr's numbers. Go reduces a seed modulo 2**31 - 1, so
different seeds can give the same numbers (1 and 9223372036854775807 do), as in mlr. Bad: whatever ships Snip must
carry Go's notice.
