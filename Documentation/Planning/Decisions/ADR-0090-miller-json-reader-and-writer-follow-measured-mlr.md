# ADR-0090: Miller's JSON and JSON Lines readers and writers follow mlr 6.24.0 as measured

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-183)

## Context

`Snip.Miller.Formats` (ADR-0075, ADR-0088) needs JSON and JSON Lines on both sides. Every rule
below was measured with the pinned mlr 6.24.0 (`Get-UpstreamBinaries.ps1`) before a unit test
pinned it. The BCL's `System.Text.Json` reformats numbers and has its own messages, so the parser
and writer are hand-built in `Original/Miller/Snip.Miller.Formats.UnitLibrary/Json`.

## Decision

- **One grammar for both inputs.** `--ijsonl` reads exactly as `--ijson` does (measured: an
  object may span lines, several may share a line, a top-level array of objects is read), so
  `JsonLinesRecordReader` delegates to `JsonRecordReader`.
- **Values.** A JSON string stays a string (`"3"` is written back quoted, `typeof` says
  `string`); a number is inferred from its text and keeps it (`1.50`, `-0.0e5`); `true` and
  `false` are booleans; a repeated key keeps its last value in its first place.
- **`null`.** `MillerValueKind` has no null, and mlr prints `null` in every format. The reader
  gives one shared string value, `JsonNull.Value`, which prints `null` everywhere and which the
  JSON writers recognise by reference to write unquoted. Giving Miller a real null kind belongs to
  `Snip.Miller.Records` and to the DSL tasks that need `typeof` to say `null`.
- **Messages.** mlr's parser reports Go-scanner messages: `mlr: invalid character 'X' <context>`
  naming the first UTF-8 byte of the character as Go's `quoteChar` does (the byte order mark is
  `'ï'`), a bare `mlr: invalid character 'X'` where an object key should start after `{`,
  `mlr: unexpected EOF` when the input ends inside a string, literal or number, and
  `mlr: JSON parser: unexpected premature EOF` when it ends between tokens. A top-level value
  that is not an object - or an array element that is not one - is
  `mlr: valid but unmillerable JSON. Expected map (JSON object); got <int|float|string|empty|bool|null|array>`;
  a top-level array is parsed whole before its elements are checked (`[1,` is the EOF message).
- **Comments.** With `--pass-comments` or `--skip-comments` a line that starts with the prefix is
  taken out before parsing; a passed one is written with its line ending made a single line feed.
- **Writer layout.** `--jvstack` (default) puts each field on its own line, indented two spaces
  per level; an array stays on one line unless it holds a map or an array; empty collections are
  `{}` and `[]`. `--no-jvstack` writes `{"a": 1, "b": [1, 2]}`. `--jlistwrap` (default for
  `--ojson`) writes `[`, the records joined by `,` and a line feed, then `]`; with no records it
  writes `[` and `]` only when the input held a top-level array (`JsonListInput`, marked by the
  reader and read by the writer), else nothing. `--ojsonl` is always one line per record,
  measured to ignore `--jvstack` and `--jlistwrap`.
- **Scalars.** Strings are quoted with `"` and `\` escaped, `\b \f \n \r \t` short, other control
  characters `\u00xx`, everything else (`/`, non-ASCII, U+2028) as it is. A number whose text is
  already a JSON number is written as read; one that is not (`0x1F`, `.5`, `5.`, `+3`) is written
  as Miller formats its value (`31`, `0.5`, `5`, `3`); computed `+Inf`, `-Inf`, `NaN` and
  `(error)` are written bare. `--jvquoteall` quotes every scalar's printed text (`"0x1F"`).

## Consequences

- The command layer must give the JSON reader and writer the same `JsonListInput`.
- `typeof` of a JSON `null` says `string` until Records gains a null kind.
