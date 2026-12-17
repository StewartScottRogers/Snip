# ADR-0072 — gdu's JSON export and import use a hand-built reader and writer that match Go's bytes and messages

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-087)

## Context

gdu 6.0.0 writes its export in `pkg/analyze/encode.go` and `internal/report/export.go`, and
reads it back in `pkg/analyze/decode.go` and `internal/session/session.go` (MIT, tag v6.0.0).
Its import errors are Go's `encoding/json` messages (`invalid character 'x' after array element`,
``invalid escape sequence `\q` in string``, `unexpected end of JSON input`), measured with the
pinned binary, after `reading analysis: `; its names are written by `json.Marshal`, which escapes
`<`, `>` and `&` (measured: `a&b` is written `"a\u0026b"`). System.Text.Json reports neither
Go's messages nor where they arise, and its encoders do not write Go's escapes.

## Decision

- `Snip.Gdu.Report.UnitLibrary/Json` holds a small hand-built reader, `GoJsonParser`, that
  reads one document into dictionaries, lists, strings, `GoJsonNumber` literals, booleans and
  null, failing with the message gdu printed for each measured kind of malformed input, and
  `GoJsonString`, which writes a string as `json.Marshal` does. Neither uses System.Text.Json.
- `JsonAnalysisWriter` translates `EncodeJSON`: the header line with a timestamp from an
  injected `TimeProvider`, the root under its full path, one item per line. `JsonExportAttributes`
  reads `--output-attrs` (empty selects all, names trimmed, an unknown one is
  `unknown JSON output attribute "x"`).
- `JsonAnalysisReader` translates `ReadAnalysis` and the totals after it
  (`ImportedDiskUsageTotals`, gdu's `UpdateStats` with a directory kept whole when the export
  gives its totals and no entries), building `Snip.Gdu.Scanner`'s own `DiskDirectory` and
  `DiskFile` through the setters the scanner keeps internal (the scanner grants
  `Snip.Gdu.Report.UnitLibrary` its internals). An imported root is named by its full path, as the
  scanner names a root. `JsonAnalysisFile` adds gdu's `opening input file: open <file>: <OS text>`.
- A name is checked as gdu checks a path element; a backslash is refused only on Windows,
  where it was measured. Error paths join with the platform's separator, `/` turned to `\` on
  Windows (measured `\x\r: ...` for a top name `/x/r`); Go's `filepath.Clean` of `..` segments in
  the top name is not reproduced.
- Not yet written: `shsize` (the scanner keeps no shared usage) and `dev` on a directory (the
  scanner keeps no device for a directory); both are 0 on Windows and filed as their own task.

## Consequences

The command hub reads `-o`, `-f` and `--output-attrs`, prints `Error: ` before an import's
message and exits 1, and refuses `-f` with `-o` as gdu does.
