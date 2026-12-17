# ADR-0112: Miller's XTAB follows mlr's stanza reader and uniseg display width

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-184)

## Context

BL-184 ports Miller 6.24.0's XTAB reader and writer (`pkg/input/record_reader_xtab.go`,
`pkg/output/record_writer_xtab.go`, BSD-2-Clause) into `Snip.Miller.Formats.UnitLibrary/Xtab`.
Measured on the pinned mlr:

- The reader ends lines at IFS (default line feed; `--irs` is not used) and parts records at blank
  lines. A line is split at the first IPS (default space) and every IPS after it is skipped one
  character at a time, so `--ips ab` reads `kk abab2` as `kk ` = `b2`. A line starting with IPS is an
  empty name; a line without IPS is a name with an empty value. `--ips-regex` splits at its first
  match. Passed comments of a stanza go out, each followed by IFS, before that stanza's record.
- An empty `--ips` hangs mlr (its splitter loops for ever); an empty `--ifs` panics with
  `Empty IRS`.
- The writer pads each name to the record's widest name with OPS when OPS is one character and
  writes a longer OPS once, ends every line with OFS (`--ors` is not used), and writes OFS alone
  between records. `--xvright` pads values on the left with spaces to the widest value; `--right`
  does not reach XTAB.
- Widths are `lib.DisplayWidth`, the uniseg library's `StringWidth`: two columns for East Asian wide
  characters, emoji and regional indicators, none for control, format and combining characters and a
  lone skin tone modifier, and two for a symbol followed by U+FE0F.

## Decision

- The reader and writer follow the measured behaviour above, byte for byte. `--xvright` is
  `XtabWriterOptions.RightAlignValues`, beside the shared `RecordWriterOptions`.
- An empty `--ips` reads each line as a name with an empty value instead of hanging, the same answer
  as a line with no separator; an empty `--ifs` throws the shared `mlr: empty IRS` error other
  line formats already give.
- `Abstractions/DisplayWidth` measures width per .NET grapheme cluster from its first code point, with
  the wide ranges, the zero-width categories and the U+FE0F rule above; "symbol" is
  `UnicodeCategory.OtherSymbol`, the BCL's nearest stand-in for Extended_Pictographic. PPRINT and
  Markdown (BL-185) align with the same class.

## Consequences

- A Devanagari conjunct such as `क्ष` is one .NET grapheme cluster (Unicode 15.1, GB9c) but two to the
  uniseg version mlr pins, so Snip measures it one column where mlr measures two. The gap is narrow and
  recorded here rather than porting uniseg's older segmentation tables.
- A multi-byte IPS skipped one Go byte at a time can leave a broken UTF-8 byte at the start of a value
  in mlr; Snip steps one UTF-16 character, so it differs only for a non-ASCII IPS repeated after a name.
