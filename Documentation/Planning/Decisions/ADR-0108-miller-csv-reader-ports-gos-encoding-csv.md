# ADR-0108: Miller's CSV reader ports Go's encoding/csv, and CSV-lite never quotes

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-181)

## Context

BL-181 ports Miller's CSV and CSV-lite readers and writers into `Snip.Miller.Formats`. Measured
with the pinned mlr 6.24.0, CSV parse errors are Go `encoding/csv`'s own text and columns
(`parse error on line 2, column 11: extraneous or missing " in quoted-field`,
`bare " in non-quoted-field`, `record on line 2; parse error on line 3, ...`), so Miller reads
CSV with Go's reader (or a fork of it). Miller's measured behaviour differs from stock Go in two
ways: an empty line is a record with one empty field, not skipped; and a parse error after at
least one whole field ends the record there (`1,x"y"z` under a two-field header gives
`CSV header/data length mismatch 2 != 1`), while one before any field fails with Go's message.
CSV-lite, measured, does no quote handling at all on input (`"a b"` stays quoted) or output
(`--quote-all` is ignored).

## Decision

- `CsvFieldReader` translates Go's `readLine` and `readRecord` by hand, columns in UTF-8 bytes
  as Go counts them, with Miller's two differences above.
- The CSV reader takes comment lines only where a record starts, writes a passed comment as it
  is (no line feed added at the end of the input), counts rows by records, and refuses a
  field separator that is not one character or a record separator that is not LF or CR/LF with
  Miller's messages.
- The CSV writer follows Miller's measured "unsparsify": a record's names must match the
  header's where both have one (else `mlr: CSV schema change: ...` and
  `mlr: exiting due to data error`, joined by a line feed in one `MillerFormatException`);
  missing trailing fields are written empty and extra ones as they are. It quotes a field only
  when it holds the separator, a double quote, CR or LF (leading spaces and empty values are not
  quoted), or under `--quote-all`.
- CSV-lite splits lines with the shared separator splitter, so multi-character and regular
  expression separators work as measured; an empty line starts a new block with its own header.
- `--quote-original` is accepted by mlr 6.24.0 and changes nothing measured, so the CSV options
  have no member for it; the option parser is to accept it and change nothing.
- The CSV options (`--implicit-csv-header`, `--allow-ragged-csv-input`, `--lazy-quotes`,
  `--headerless-csv-output`, `--quote-all`) live in `CsvReaderOptions` and `CsvWriterOptions`
  in the `Csv` folder, beside the format, as JSON's writer options do.

## Consequences

The file name in the length mismatch error comes through a `ReadRecords` overload that takes it;
the interface method names standard input `(stdin)`. `--csv-trim-leading-space` is not ported
here.
