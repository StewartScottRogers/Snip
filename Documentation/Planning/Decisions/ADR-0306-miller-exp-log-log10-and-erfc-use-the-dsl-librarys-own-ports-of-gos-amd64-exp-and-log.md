# ADR-0306: Miller's exp, log, log10 and erfc use the DSL library's own ports of Go's amd64 Exp and Log

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-516)

## Context

Miller's DSL functions `exp`, `log`, `log10`, `erfc`, `qnorm`, `invqnorm` and `logifit` called .NET's `Math.Exp` and
`Math.Log`, which are the platform's C library, so their last digits differed from mlr 6.24.0's.

Go's ports existed twice already. `GoExp` and `GoLog` in `Snip.Miller.Dsl.Functions` lacked only the scaling below the
normal range and the special cases. `GoMath` in `Snip.Miller.Verbs.Stats` (ADR-0138) is complete. Neither library
references the other, and what they share, `Snip.Miller.Records`, holds values and records, not math.

The pinned mlr says it was built with go1.26.10 for amd64 (`GOAMD64=v1`), not the go1.24.0 the ports were made from.
`exp_amd64.s`, `exp_amd64.go`, `log_amd64.s`, `log10.go` and `erf.go` are the same in both releases.

## Decision

- Complete `GoExp` and `GoLog` where they are, and call them from all seven functions. No project reference and no third
  copy is added, and `GoMath` is left alone.
- Keep the assembly's behaviour where it is not the true value: `exp` is +inf from about 709.4361394, and the log of a
  subnormal is not normalized (`log(1e-310)` is -709.0850815488945).
- `GoExp` always takes the assembly's fused multiply-add path. By its source, mlr takes another path on a processor
  without AVX and FMA; snip does not follow it there, so snip's answer is the same on every processor.

## Measured

About 100,000 seeded arguments per function (101,331 for logifit), through mlr 6.24.0 and `snip data` on Windows, counting
rows whose printed result differed:

| Function | Before | After |
|---|---|---|
| exp | 8,467 | 0 |
| log | 16,597 | 0 |
| log10 | 16,156 | 0 |
| erfc | 5,658 | 0 |
| qnorm | 3,434 | 0 |
| invqnorm | 5,457 | 0 |
| logifit | 5,017 | 0 |

The sample leans on subnormals, the overflow and underflow limits and arguments near 1, so the counts are not the rate on
ordinary data. The after counts were the same with .NET's hardware intrinsics switched off. mlr's path without fused
multiply-add was not observed: `GODEBUG=cpu.fma=off` changed none of its output.

## Consequences

The seven functions no longer depend on the platform's C library. A correction to Go's `Exp` or `Log` must be made in both
`GoExp`/`GoLog` and `GoMath`. `invqnorm(NaN)` still differs: mlr stops with an internal error and exit code 1, snip answers NaN.
