# ADR-0511 — seqgen stops a batch after head is done, and one more for each verb between

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-656)

## Context

`seqgen --stop 1000000000 then head -n 2` ends at once in mlr 6.24.0; snip counted to the end. ADR-0345 had already settled how far an
input that is read goes once `head` is done, but `seqgen` reads none. mlr's `seqgen` looks for `head`'s news between its batches of 500,
every verb on the way passes the news on as it is given its next batch, and `tee` does not pass it on. `split` sends no record on, so no
`head` after it is ever done.

Measured with `end{print NR}` after `head`, which gives the count, or with `put` counting before it:

| Chain after `seqgen --stop 1000000000` | mlr's counts (runs) |
|---|---|
| `head -n 1` | 1000 (120 of 120) |
| `head -n 499` | 1000 (30), 1500 (10) |
| `head -n 500` | 1000 (10), 1500 (29), 2000 (1) |
| `head -n 1200` | 1500 (6), 2000 (25), 2500 (9) |
| `put`, `head -n 1` | 1000 (3), 1500 (6), 2000 (20), 2500 (11) |
| `put`, `cat`, `head -n 1` | 2000 (10), 2500 (13), 3000 (11), 3500 (6) |

`head -g`, a negative count and `tee` before `head` stop nothing.

## Decision

- **After each batch of 500, `seqgen` looks for the nearest verb after it that ignores every further record** with no `tee` or `split` on the
  way. When there is one, it counts one batch more, and one more for each verb between them, and ends its stream.
- A sink says so through `IRecordSink.WantsNoMoreRecords`. `head` is unchanged.
- **It also stops at the end of a batch once the chain holds a failure back** (after `tee` or `split`, or a writer that stopped at a record),
  so that a sequence without end does not run on behind an error. An input that is read stops there too.

Not chosen: ADR-0345's 10,000 more records, which would make an `end` block print 10500 where mlr prints 1000 every time.

## Consequences

- Right after `seqgen`, `head`'s count is mlr's usual one. With verbs between, mlr's varies and mostly lies at or above snip's.
- A `put` before `head` that writes with `tee >` gets fewer records than mlr mostly gives it once the stop is above 1,000.
- The same command always gives the same output.
