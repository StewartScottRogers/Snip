# ADR-0088: Miller's formats read and write text through two seams and split separators as mlr 6.24.0 does

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-180)

## Context

`Snip.Miller.Formats` (ADR-0075) needs one reader and one writer contract that CSV, TSV, JSON,
XTAB, PPRINT, Markdown, DKVP and NIDX all implement, and one place for the separator and comment
options every format shares. Each rule below was measured with the pinned mlr 6.24.0 before it
was pinned in a unit test.

## Decision

- **Seams.** `IRecordReader.ReadRecords(TextReader input, TextWriter commentOutput)` yields
  `MillerMap` records lazily; `IRecordWriter` has `WriteRecord(record, output)` and
  `EndOfStream(output)`, so a format that must see every record (PPRINT, JSON's closing bracket)
  holds them until the end. The caller decodes the bytes: a byte order mark it leaves in is data
  (mlr keeps it in DKVP's first field name). Passed comment lines go to `commentOutput` - mlr
  writes them straight to standard output, always ending in a line feed whatever `--ors` is.
- **Errors.** A reader or writer that cannot go on throws `MillerFormatException`, whose message
  is mlr's whole stderr line (`mlr: empty IRS`); mlr then exits 1.
- **Options.** `RecordReaderOptions` and `RecordWriterOptions` hold separators already resolved;
  `null` takes the format's `FormatSeparatorDefaults`. `SeparatorNames.Resolve` maps mlr's 28
  separator names (`comma`, `tab`, `ascii_esc`, `usv_fs`...) and decodes backslash escapes one by
  one (`\t`, `\n`, `\xHH`, `\uHHHH`, `\UHHHHHHHH`, octal `\ooo` keeping its low byte); a backslash
  that starts no known escape stays as it is. `spaces`, `tabs` and `whitespace` are names only
  for `--ifs-regex` and `--ips-regex` (`SeparatorNames.ResolveRegex`); given to `--ifs` they are
  literal text.
- **Splitting.** A record ends at each line feed when `--irs` is a line feed or CR-LF, dropping
  a carriage return before it; any other `--irs` ends records exactly where it occurs; an empty
  piece after the last separator is not a record. A regular expression wins over a literal
  separator whatever the flag order, and splits as Go's `Regexp.Split` does (an empty match next
  to the previous match does not count). `--repifs` drops empty fields. An empty literal
  separator splits between characters, as Go does. NIDX with neither `--ifs` nor `--repifs`
  splits at runs of spaces and tabs (`([ \t])+`).
- **Field names.** A repeated name gets the first free `_2`, `_3`... suffix
  (`--no-dedupe-field-names` overwrites in place). DKVP names a field without a pair separator by
  its position from 1, counting empty fields, which it then skips.
- **Regular expression errors** are Go's. `GoRegexSyntax` reads every separator pattern as Go's parser
  does before .NET compiles it, and refuses what Go refuses with Go's message, lookarounds and
  backreferences included (changed by BL-232; until then four .NET error codes were mapped). A
  pattern Go accepts and .NET does not, such as `\p{Greek}` or `\Q...\E`, still fails, with the
  `mlr: error parsing regexp: ` prefix and .NET's description.

## Consequences

- Each format is one subfolder with a reader and a writer over these seams; sibling tasks never
  share a file.
- Separators are .NET strings, so an escape naming a single byte at or above 0x80 (`\xe9`,
  `\377`) gives that code point in UTF-8 where mlr writes the raw byte. Snip keeps that difference.
