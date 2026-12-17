# ADR-0111: Miller's TSV reader and writer keep their own options and name their input

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-182)

## Context

BL-182 ports mlr 6.24.0's TSV reader and writer into `Snip.Miller.Formats` (`Tsv/`). BL-180's
seams (`RecordReaderOptions`, `RecordWriterOptions`, `IRecordReader`) carry no implicit header,
headerless output or ragged flag, and `IRecordReader.ReadRecords` takes no input name. Measured on
the pinned mlr:

- A data line whose field count differs from the header's fails with
  `mlr: TSV header/data length mismatch 3 != 2 at filename short.tsv line 3` (`(stdin)` for
  standard input); the line number counts every line, comments and the header included.
- `--allow-ragged-csv-input` fills a short line's missing fields with empty values (the names stay)
  and names a long line's extras by position from 1. An empty line has no fields.
- `--implicit-tsv-header` names fields 1, 2, 3... from the first line's width and skips empty lines.
- The header line is taken as written; data fields decode `\t`, `\n`, `\r` and `\\` left to right.
  The writer encodes backslash, tab, line feed and carriage return in names and values alike.
- `--ifs`/`--ifs-regex` other than a tab fail with `mlr: for TSV, IFS cannot be altered`; `--irs`
  other than LF or CRLF with `mlr: for TSV, IRS cannot be altered; LF vs CR/LF is autodetected`;
  `--ofs` other than a tab with `mlr: for TSV, OFS cannot be altered`; `--ors` other than LF or CRLF
  with `mlr: for TSV, ORS must be newline or carriage-return/newline`.
- The writer has no schema-change blocks: a record whose names match the header's over their
  common length is written (padded with empty values to the header's width); any other record
  fails with `mlr: TSV schema change: first keys "a<TAB>b<TAB>c"; current keys "a<TAB>c"`, after
  which mlr prints `mlr: exiting due to data error` and exits 1.

## Decision

- The TSV-only flags live in the `Tsv` folder, like `JsonWriterOptions`: `TsvInputOptions`
  (`ImplicitHeader`, `AllowRaggedInput`) beside `RecordReaderOptions`, and a `headerlessOutput`
  constructor argument on `TsvRecordWriter`. Changing the shared Abstractions would touch every
  sibling format task's seam; the CSV task (BL-181) needs the same flags and may promote them later.
- `TsvRecordReader` adds `ReadRecords(input, commentOutput, fileName)`; the interface method reads
  as `(stdin)` (`TsvFormat.StandardInputName`).
- Separator refusals throw `MillerFormatException` from the constructors; the schema change throws
  from `WriteRecord` with mlr's first stderr line. The second line, `mlr: exiting due to data
  error`, is the command hub's to print, since it follows any writer's data error.
- The schema-change message joins the raw names with a tab; mlr's escaping of names inside that
  message was not measured.

## Consequences

The command hub (BL-187's format lookup) builds the TSV reader with a `TsvInputOptions` and the
writer with the headerless flag, passes each file's name to the reader, and prints mlr's
"exiting due to data error" line after a writer's `MillerFormatException`.
