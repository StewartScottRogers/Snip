# ADR-0451: snip data reads a prepipe command on after head as it reads a file, for ten seconds at most

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-822)
- **Changes:** the part "Stopping" of ADR-0321 and its last sentence on inputs that each write for ever; the consequence of ADR-0345 on `--prepipe`

## Context

Once `head` ignores every further record, a file is read 10,000 records on (ADR-0345), but the output of a `--prepipe` command was left at the end of the
batch (ADR-0321), so records were lost that mlr counts or writes. A command differs from a file: it can write for ever, slowly, or not at all without ending.

Measured with mlr 6.24.0 on Windows, and the first two on Linux too, commands run by `sh`; `C` is `--prepipe`'s command, and `NR` is printed in an `end` block after `head -n 1`:

| Command | mlr |
|---|---|
| `cat` of 5,000 DKVP records, counted by a `put` before `head` | 5000 in 100 of 100 runs; on Linux in 197 of 200, else 3000, 4000 or 4500 |
| `cat` of one JSON list of 5,000 records | 5000 in 60 of 60 runs; on Linux in 100 of 100 |
| `cat` of three files of 20,000 records | 44500: one is stopped, the others are read whole |
| one record each 0.1 s, batches of 10 | 20: stopped a batch after `head` was done |
| 20 records, 8 s of silence, 4,980 records, batches of 10 | 30 after 8 s: it waits, then stops |
| `yes a=1` for each of two inputs | never ends |
| closes its output, then runs 6 s more | mlr ends at once and leaves it running |

## Decision

- **A command's output is read on like a file:** `MillerEarlyStop` alone counts the records, 10,000 more for the input that a `head` stops, and the next input whole.
- **And for 10 seconds at most** (`HeadLimitedCommandOutput`), counted from the first read after `head` is done, for each command anew and never before that
  command has written something. Then the read is given up, also when it waits, and the command is stopped. What it had begun to write of a record is dropped, and it
  is no error.
- **Where mlr never ends, snip ends:** with several commands that write for ever, each is left after its 10 seconds.
- **A command that has closed its output has 10 seconds to finish**, then it is stopped with what it started. So none outlives the run.
- A read that was given up still uses the pipe, so the command is stopped before the pipe is closed, as in a cancelled run (ADR-0381).

Why time and not only records: a silent command gives no record to count, and mlr reads the second input whole, so a limit on its records would lose some again. Why
10 seconds: a command that copies or decompresses a file writes thousands of records in a fraction of it, and a command that writes slowly is stopped by mlr sooner.

## Consequences

- A finite command that needs more than 10 seconds after `head` is done, because it is silent for so long or because its file is very large and not the first,
  is cut off, where mlr reads it on. What `head` gives does not change; a count or a file written by a verb before `head`, or an `end` block, sees fewer records.
- Such a run, and one with endless commands, does not give the same count every time. With fewer records or less time every count is as fixed as a file's.
- Before `head` is done nothing is limited: a command that never writes what `head` waits for keeps the run going, as it does mlr. So does one that writes a
  JSON or YAML list without end, which both read whole first, and an endless left file of `join`.
- A command is stopped with its process tree. A program that has left the tree, such as one started with `&` whose shell has ended, or one that MSYS2's `sh` runs, is not found (ADR-0381).
