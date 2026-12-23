# ADR-0255: Miller's tee and split give their files every record, and fail when a file does not take one

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-619)

## Context

mlr 6.24.0 writes the files of `tee` and `split` on goroutines of their own, so in three cases the same command line ends
differently from run to run. Snip has to pick one end.

**A file that does not take a record.** `mlr --ijsonl --ocsv tee x then nothing` on `{"a":1}` and `{"b":2,"c":3}`, 25 runs: the
message about the changed CSV keys each time, then 10 times exit 0 with the first record in `x`, and 15 times
`mlr: error closing tee "> x":`, exit 1, with `x` empty. `split` does the same with its own messages, and now and then hangs. With
one more record after the bad one `split -n` ended in Go's deadlock panic, exit 2.

**`head` after `split -v`.** `head` tells the verbs before it that it wants no more. `tee` keeps that to itself, so its file gets
every record. `split` passes it on, and the reading stops at some later batch: 2,500 of 20,000 records in one run.

**A record the writer does not take.** `mlr --ijsonl --ocsv tee --ojson x` on records whose keys change: exit 1 with the same output
and message in 25 of 25 runs, but `x` was complete in 5 and empty in 20. When a verb after `tee` fails instead, `x` was complete in
25 of 25 runs.

## Decision

- **A file or command that does not take every record fails the run**: exit 1 with mlr's messages for that end. The bad record's
  message comes at once. That file gets no more records, the others and the rest of the chain do, and the failure is
  reported when the file is closed. What the file took before is kept in it.
- **`split` before `head` gets every record too**, as `tee` does. `MillerChain.IgnoresFurtherRecords` does not look past either verb.
- **When `tee` or `split` fails part way, the verbs after it end as mlr ends them**, so what they hold is written.
- **When a verb after `tee` or `split`, or the writer, fails, the file still gets the rest of the batch (500 records) and its end**,
  as mlr's always does when a verb fails, because it runs a batch through one verb before the next, and sometimes does when the
  writer fails. `MillerChain` holds the failure back until then. Later
  batches and files are not read: how far mlr reads after a failure varies.
- `split -n 0` and `-m 0` print the first line of Go's panic, exit 2, without the goroutine trace (ADR-0124).

## Consequences

- An exit code of 0 means that every file holds every record it was given.
- These three cases cannot be compared with mlr in a differential test; unit tests pin them.
- `--igen` with a huge `--gen-stop`, then `split -v`, then `head`, runs to the end where mlr stops early.
