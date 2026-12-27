# ADR-0323 — snip data passes comments down the record stream, and drops those of join's left file

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-517)

## Context

`--pass-comments` wrote each comment line to standard output at once, ahead of the records still held for their batch. mlr 6.24.0 sends a
comment down the record stream as text. Measured with it:

- A comment comes out after everything the verbs and the writer have written for the records before it: between two records for `cat`,
  first for `tac`, and as `}#x`, a line feed and `,` in JSON output.
- JSON input differs. A comment goes on as soon as it is read, while the records of the batch wait, so it comes before all of them.
- `seqgen` later in a chain takes no input, and the comments go with it.
- `join` drops the comments of its left file. With `join -s`, mlr crashes on the first one it reads (exit 2, a nil pointer). With an XTAB left
  file that has a comment in a stanza it stops with `Internal coding error detected at file join.go line 579`.
- When `join`'s left file fails, the output before it is kept and the verbs after `join` end, as with `tee` and `split` (ADR-0255).
- After `head` has its records, mlr stops reading at a later batch. How many comments come out then differs from run to run
  (250 and 375 lines for the same 5,000 records).

## Decision

- The readers write passed comments to `MillerPassedCommentOutput`, which adds them to the held output. It is written once it holds
  16 Mi characters, as all held output is, so a file of nothing but comments does not fill the memory.
- For JSON with `--pass-comments`, `MillerRecordStream` reads a whole batch before it sends the first record. A batch that ends in an error
  is lost with that, as in mlr. Since ADR-0455 the JSON reader does this for all JSON input.
- Comments in `join`'s left file are dropped in every case. Copying a crash would help nobody.
- Files are still read to their end after `head`, so every comment comes out. No fixed answer matches one that varies.

## Consequences

`KnownDifferences.txt` lists the two cases that stay different. `-I` is not yet ported (BL-703); there the comments go into the file, as measured.
