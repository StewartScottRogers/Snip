# ADR-0189: Miller's box format and fixed-width PPRINT input reuse the PPRINT table code, and columns are shared between inputs

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-257)

## Context

ADR-0114 left mlr 6.24.0's box format (`--ibox`, `--obox`, `--box`) and fixed-width PPRINT input
(`--fixed`, `--fw`) as their own task. Upstream builds box output into its PPRINT writer and box
input on its barred PPRINT reader (`record_writer_box.go`, `record_reader_box.go`), and gives
fixed-width input a reader of its own (`record_reader_pprint.go`, `fixed_width_splitter.go`).

## Decision

- `BoxRecordWriter` is the PPRINT writer with the internal option `PprintWriterOptions.Boxed`:
  a rule after every row, the top rule even under `--headerless-csv-output`, and `│` in a value
  written as `\│`. A `│` in a field name is not escaped, as in upstream.
- `BoxRecordReader` and `FixedWidthRecordReader` are both `TableRowReader` with a row format of
  their own. `TableRowFormat` gains `BlockEnded`, because an empty line also makes a fixed-width
  reader find its columns again.
- mlr keeps the columns it found in one file for the next file, unless an empty line comes
  between (measured). Snip makes one reader per input, so the columns live in a
  `FixedWidthColumns` that every reader of a run is given, as `JsonListInput` is.
- Column boundaries are UTF-8 byte offsets, as upstream's are, so an accented letter counts two.

## Consequences

- mlr panics (exit 2, a Go stack trace) on a `--fixed` value shorter than seven characters. Snip
  gives `mlr: unknown spec: left`, the error mlr gives longer unknown values, and exit 1.
- A boundary that falls inside a character makes mlr write the character's bytes in two fields.
  Snip's values are text, so each part reads as U+FFFD.
- `--implicit-csv-header` over box input with a line that has no `│` panics in mlr; Snip skips
  the line, as ADR-0114 decided for barred PPRINT and Markdown.
- `snip data` reaches these readers and writers through the format catalogues, `RecordReaderCatalogue` and
  `RecordWriterCatalogue` (BL-519). `join`'s left file takes the main `--fixed` or `--fw` as well as `join`'s own, with
  columns of its own (measured).
