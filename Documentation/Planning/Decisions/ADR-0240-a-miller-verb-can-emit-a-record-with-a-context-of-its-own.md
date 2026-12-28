# ADR-0240: A Miller verb can emit a record with a context of its own

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-629)

## Context

mlr passes each record down the chain together with its context (`NR`, `FNR`, `FILENAME`, `FILENUM`). Snip's
`IRecordSink.Emit(record)` passed the record alone, and `MillerChain` gave the next verb the context of whatever the chain
was then doing. That is right for a verb that emits a record while it is given it, and wrong in two cases, measured on
mlr 6.24.0:

- **A verb that holds records hands each on with its own context.** `tac then put '$n=NR'` on three records gives `n` 3,
  2, 1. `sort` does the same.
- **`seqgen` makes a stream of its own.** The verbs after it see `NR` from 1 and `FILENAME` `seqgen`, and so does an
  `end` block: `seqgen --stop 3 then put 'end{print NR.FILENAME}'` prints `3seqgen`, and `0seqgen` with no counters.

Ten verb ports are about to be written against the sink, several of them of the first kind.

## Decision

- **`IRecordSink` gets two members with default bodies**: `Emit(record, context)`, which a sink with no use for the
  context treats as `Emit(record)`, and `EndStreamAs(context)`, which does nothing by default. `MillerChain` implements
  both. Existing verbs and sinks do not change.
- **The first verb of a chain that ignores input streams its output.** mlr sends `seqgen`'s counters on 500 at a time
  whatever `--records-per-batch` says; `BatchedSourceTransformer` writes the held output as often. Later in a chain
  mlr makes them all at once, and so does snip.
- **`Snip.Miller.Verbs.Contracts` reads numbers as Go's `strconv` does**, but refuses a hexadecimal float (`0x1p-2`) where
  Go reads it.

## Consequences

- A family's port writes `sink.Emit(record, context)` where mlr keeps the record's context, and changes nothing shared.
- Every verb that holds records gives each back with its own context since BL-655 (`fraction` and `rank` do not, as in mlr). An unpaired left
  record of `join` comes with its number in the left file as `NR` and `FNR`, that file's name, and 2 as `FILENUM` whatever the main files are (measured).
- A held record keeps its context in memory, one small object for each record read.
- `seqgen --stop 1000000000 then head -n 2` counts to the end in snip, where mlr stops early: nothing tells a verb that
  the ones after it want no more. The output is the same: BL-656. Since ADR-0511 the counting stops early.
