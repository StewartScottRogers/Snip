# ADR-0035 — ripgrep's --json printer writes serde_json's bytes by hand

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-064)

## Context

`snip search --json` must write rg 16.0.0's bytes. rg serialises with serde_json, which writes
UTF-8 text raw and escapes only `"`, `\` and control characters (`\b \f \n \r \t`, others as
lowercase `\u00xx`). System.Text.Json's `Utf8JsonWriter` escapes non-ASCII and HTML-sensitive
characters by default, and even its relaxed encoder escapes some characters serde_json leaves
raw and writes uppercase hex. Measured against rg 16.0.0 (`rg --json -C1 alpha a.txt`,
`rg --json alpha b.txt` with a 0xFF byte, `rg --json zzz a.txt`, `rg --json -r X alpha a.txt`).

## Decision

- `Json/JsonMessageBuilder` writes each message by hand with serde_json's escaping, rather than
  with `Utf8JsonWriter`, so the bytes match without fighting an encoder.
- Keys keep rg's order: `begin`, `match`, `context` and `end` in declaration order; the `summary`
  message, which rg builds as a `serde_json::Value`, with every key sorted (`data` before `type`,
  `human`, `nanos`, `secs`).
- Paths, lines, matches and replacements are `{"text":...}` when valid UTF-8, else
  `{"bytes":...}` in standard base64. A path reaches the printer as a .NET string, so it is always
  written as text (as rg does on Windows, where it converts paths lossily).
- A file without a matching line writes no `begin` or `end` but counts in the summary.
  `bytes_printed` in `end` counts the file's `begin`, `match` and `context` messages, not the
  `end` itself; the summary's is the sum of the files' (measured: 462 + 229 = 691).
- `binary_offset` is where the first NUL byte was found (`FileSearchTotals.BinaryOffset`), or `null` when none was found or
  looked for (BL-483).
- Durations come from the records' `SearchElapsed` and an injected `TimeProvider`; `human` is
  the seconds to six places.
