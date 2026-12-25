# ADR-0345 — snip data reads 10,000 records on after head is done, then stops

- **Status:** Superseded by ADR-0451 in the consequence for an input read through `--prepipe`; the rest stands
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-646)

## Context

`yes a=1 | mlr head -n 1` ends; `snip data` read files and standard input to their end, so it did not. In mlr 6.24.0 `head` sends a signal back up
the chain when it gets a record it does not want. Every verb passes it on but `tee`, and the reader looks for it once per 500 records
(`--records-per-batch`). Reader and verbs run at the same time, so the place where the reading stops differs from run to run. It can be seen: `put` before
`head` counts records in an `end` block or writes them to files, `NR` in an `end` block after `head` tells it, and so does an error further down the input.

Measured with `put '@c+=1;end{print @c}' then head -n 1` on Windows (20 runs) and Linux (30 runs), runs that read the whole input:

| Records | DKVP | CSV | JSON Lines |
|---|---|---|---|
| 1,000 | 50 of 50 | 50 of 50 | 50 of 50 |
| 2,000 | 50 of 50 | 48 of 50 | 6 of 50 |
| 5,000 | 49 of 50 | 0 of 50 | 0 of 50 |
| 10,000 | 37 of 50 | 0 of 50 | 0 of 50 |
| 20,000 | 25 of 50 | 0 of 50 | 0 of 50 |
| 50,000 | 7 of 50 | 0 of 50 | 0 of 50 |

These were the same in every run (4 to 25 runs each):

- One signal stops one input, and the next is read whole. Two `head`s that are done stop two. For CSV, CSV-lite (USV and ASV too), TSV and PPRINT without
  bars, one stop ends the reading of all inputs: a missing file after it is not even an error.
- A top-level JSON or YAML list is read whole before its first record goes on, so 20,000 records of one are all counted, and a list that never ends never ends.
- An input of fewer than 500 records is never stopped.
- `tee` (`tee -p` too), `head -g`, `head` with a negative count and `nothing` stop nothing.

## Decision

- **Once `head` ignores every further record, 10,000 more are read after the end of that batch, then the input is left** at the end of a batch of its own.
  10,000 is the largest measured size that mlr read whole in most runs. The number is fixed, so the same command always gives the same output.
- **Which inputs stop** is as measured above (`MillerEarlyStop`).
- **`split` before `head`** still gets every record (ADR-0255).
- **`-I` reads every file to its end.** What an `end` block writes goes into the user's file, and such a file is never endless.
- **`--igen`** keeps stopping at the end of the batch: nothing is lost that was in a file.

Not chosen: stopping at once when no verb before `head` can tell, because `NR` after `head` and errors in the input tell too; and mlr's own shortest
distance, one batch for each verb, because mlr itself mostly reads further.

## Consequences

- Where mlr's own count varies, snip's is one fixed number, which for CSV and JSON Lines is above what mlr usually gives. No differential test counts there.
- An input that writes slowly and never ends is read for longer than mlr reads it: 10,500 records rather than some 1,000 to 1,500. The output of `head`
  itself comes as early as mlr's, at the end of the first batch.
- Only records count: an input that, once `head` is done, goes on for ever with nothing but empty lines or skipped comments does not end, where mlr counts lines.
- An input read through `--prepipe` still stops at the end of the batch (ADR-0321), which loses what mlr reads of a finite one. BL-822 changes that.
- mlr itself deadlocks now and then when two `head`s without `-g` are both done and a finite input ends: `fatal error: all goroutines are asleep - deadlock!`, exit
  code 2, nothing on standard output. Measured on Linux x64, 400 runs each, four at a time: 4 with the chain `MillerHeadDifferentialTests` runs, 276 with
  `head -n 4 then head -n 2` alone on 1,000 records, 19 on 20,000. None in 400 runs each of one `head`, `head -g`, `nothing`, `tee` between or before `head`s,
  `seqgen` and `--igen` before `head`, or two `head`s on standard input that never ends. That one test runs mlr again after exactly this answer, at most five
  runs in all, writes each to its output, and fails when mlr never answers; snip always runs once. Every other comparison takes mlr's first answer (BL-859).
