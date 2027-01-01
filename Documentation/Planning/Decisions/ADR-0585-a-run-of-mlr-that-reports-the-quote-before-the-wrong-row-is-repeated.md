# ADR-0585 — A run of mlr that reports the quote and not the wrong row is repeated

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1021)

## Context

The differential comparison of `mlr --icsv --ojsonl cat wrongthenquote.csv right.csv` failed on the Linux integration runner. The first file has a row of the wrong
length (row 2) and, later in the same batch, a quote that does not parse (line 4). snip reports the wrong row. The pinned mlr 6.24.0 nearly always does too, and
now and then reports the quote. Exit code (1) and standard output (the records of `right.csv`) are the same in both answers. No third answer was seen.

How often mlr reported the quote, by the processors it had:

| Processors | Linux, idle | Linux, 8 busy loops | Windows, idle |
|---|---|---|---|
| 1 | 0 of 7,000 | 35 of 500 | 0 of 1,000 |
| 2 | 0 of 2,000 | 2 of 400 | — |
| 4 | 20 of 2,000 | 21 of 600 | 115 of 1,000 |
| 22 | 16 of 2,000 | — | 2 of 1,000 |

## Decision

- **snip stays as it is**: it gives the answer mlr nearly always gives.
- **A run of mlr that reports the quote is repeated** (`MillerComparer.AssertMatchesRepeatingMlrQuoteAnswersAsync`, at most `UpstreamRunLimit` runs). Only exactly
  that answer on both streams with exit code 1 is repeated; anything else is compared with snip's. snip runs once, and the test also pins its report of the wrong row.

Not chosen: running mlr on one processor as in ADR-0576, because on a busy processor it still reported the quote in 7% of runs; accepting either answer from mlr,
which would no longer hold snip to one.

## Consequences

- At the highest rate measured (115 of 1,000), five runs in a row all report the quote about twice in 100,000 test runs.
- ADR-0455's "in one batch the wrong length is reported" is what mlr does nearly always, not always.
