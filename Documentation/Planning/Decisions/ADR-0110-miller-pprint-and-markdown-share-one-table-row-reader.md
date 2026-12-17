# ADR-0110: Miller's PPRINT and Markdown share one table row reader, and measure width as terminal columns

Status: Accepted. Decided by Claude under Stewart's delegation, 2026-12-17 (BL-185).

## Context

`Snip.Miller.Formats` ports mlr 6.24.0's PPRINT and Markdown readers and writers
(`pkg/input/record_reader_pprint.go`, `record_reader_markdown.go`, `record_reader_csvlite.go`,
`pkg/output/record_writer_pprint.go`, `record_writer_markdown.go`). Upstream reads plain PPRINT
with its CSV-lite reader (with `-` read as empty), and barred PPRINT and Markdown with one
"barred or Markdown" reader. Column widths come from `uniseg.StringWidth`. The CSV-lite reader
itself is BL-181's, built at the same time in another folder of the same library.

## Decision

- One internal `TableRowReader` in `Pprint/` holds the block logic all three share: line
  numbers, comments, an empty line ending a block, explicit or implicit headers, ragged input,
  field-name dedupe, and the `<format> header/data length mismatch` error. A `TableRowFormat`
  gives each format's row splitter, empty-value text (`-` for plain PPRINT only), byte order mark
  handling (plain only, as CSV-lite) and error name (`CSV`, `PPRINT-barred`, `Markdown`). Plain
  PPRINT does not wait for BL-181's CSV-lite reader: the shared part is small and the two lanes
  never touch one file.
- The readers take a `TableReaderOptions` (`--implicit-csv-header`, `--allow-ragged-csv-input`,
  and the file name the mismatch error names, `(stdin)` by default), since `IRecordReader` does
  not carry a file name.
- Border and separator lines are recognised by character checks equal to upstream's
  `^\+[-+]*\+$` and `^\|[-\| ]+\|$`, with no regular expression.
- Upstream's implicit-header barred and Markdown readers panic on a line with no `|`; Snip skips
  such a line, as the explicit-header path does.
- Widths are terminal columns: East Asian wide and fullwidth characters and emoji count two;
  control, combining and format characters none. The table is Snip.Bat's, copied rather than
  referenced (ADR-0004). It sums per character, where uniseg measures grapheme clusters; the two
  differ only for clusters such as emoji joined by ZWJ.
- The writers take `PprintWriterOptions` (`--barred`, `--barred-unicode`, `--right`,
  `--right-align-numeric`, `--headerless-csv-output`) and `MarkdownWriterOptions`
  (`--omd-aligned`, `--right-align-numeric`). Box output (`--obox`, `--ibox`) and fixed-width
  PPRINT input (`--fixed`, `--fw`) are filed as their own task.

## Consequences

Every expected output in the unit tests was measured with the pinned mlr 6.24.0. The command hub
builds one reader per input to give each its file name.
