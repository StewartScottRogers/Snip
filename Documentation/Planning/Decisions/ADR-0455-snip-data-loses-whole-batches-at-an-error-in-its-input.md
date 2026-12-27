# ADR-0455: snip data loses whole batches at an error in its input, and reads on, as mlr does

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-783)

## Context

An error in the input ended that input in snip. mlr 6.24.0 reads in batches of `--records-per-batch` (500), and what an error costs depends on the format.
Measured, and read in its source:

- **Formats with a header line** (CSV, CSV-lite, TSV, PPRINT in all its forms, Markdown, box): a row of the wrong length loses the rest of its batch. The records before it are kept
  and the next batch is read under the same header. A batch counts lines, for CSV rows, the header and comments included. Lines that are lost are not looked at: their
  comments are not passed on, an empty line among them starts no new header, and the line numbers of later errors leave them out. `NR` and `FNR` do not count them.
- **CSV with a quote that does not parse** ends the input. mlr splits a batch into rows before it looks at their lengths, so in one batch the wrong length is reported. In different batches either is reported, differing from run to run.
- **JSON and YAML:** the error ends the input and loses the records of the batch in hand, but `NR` and `FNR` count them, in an `end` block and in the next file.
- The next file is always read, the stream ends as usual, and the last error is the one reported, exit 1. With `-I` the file stays as it was.
- **`join`'s left file** is read a record at a time and stops at its first error, whatever the size of a batch, with `-s` too.

## Decision

- `LineBatches` counts the lines for every reader of a format with a header line. `RecordReaderOptions.GoesOnAfterRowError` is told of each error and says whether to go on. Without it the first error is
  thrown, which is what `join`'s left file needs.
- `WholeRecordBatches` holds JSON and YAML records back until their batch is whole, and `LostRecordCount` says how many an error cost.
- **Only the last error is kept**, and only a count of the lines: an input with an error on every row takes time in line with its size and no more memory. No room is set aside for a batch, whatever its size.
- **The output before an error is written at once.** Otherwise it would wait until 500 good records had been read, which on slow input with many wrong rows may be never.
- **After `head` is done, a lost batch counts as records read on** (ADR-0345), so an input of nothing but wrong rows is stopped too.

## Consequences

- `KnownDifferences.txt` loses two lines and gets one, for the quote in a later batch, where snip always reports the quote.
- A JSON batch is in memory as a whole before its first record goes on, as in mlr, so a very large `--records-per-batch` holds a very large part of the input.
