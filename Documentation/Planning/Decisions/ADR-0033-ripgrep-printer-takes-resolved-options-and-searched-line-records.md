# ADR-0033 — ripgrep's printer takes resolved options and its own searched-line records

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-063)

## Context

`snip search` prints through `Snip.Ripgrep.Printer.UnitLibrary`, built before the Searcher that
feeds it. ripgrep 16.0.0 was measured (`UpstreamVersions.json`) for the standard printer, the
summary modes and `--stats`.

## Decision

- The printer (`Standard/StandardPrinter`) reads its own records: `FileSearchResult` (path, lines,
  bytes searched, time spent searching) of `SearchedLine` (line number, absolute offset, bytes with
  terminator, `MatchSpan`s, context flag). A `MatchSpan` carries its `-r` replacement, already
  expanded by the matcher, so the printer never interprets `$1`.
- `StandardPrinterOptions` holds options already resolved by the command: `--column` turning on
  `-n`, `-c -o` meaning `--count-matches`, the default of `-H` by path count. Only `--vimgrep`
  forces line number and column inside the printer, as rg does even under `-I` (measured).
- Context groups are separated where line numbers are not consecutive, when context was asked for.
  Between files the separator is a blank line under `--heading`, else the context separator when
  context was asked for (measured).
- Columns and `-b` offsets under `-r` follow the replaced line (measured: `--vimgrep -r Y` gives
  column 8 for the second match of `Y beta Y`).
- `-M` counts the line's bytes with its terminator (`alpha\n` is omitted at `-M 5`, kept at `-M 6`);
  `--max-columns-preview` keeps that many characters (code points stand in for rg's graphemes).
- `--path-separator` replaces `/`, and `\` where `BackslashIsPathSeparator` is set (Windows by
  default), so tests choose the platform explicitly.
- `--stats`' bytes printed counts only the standard printer's bytes (summary modes give 0, measured);
  the total time is read from an injected `TimeProvider`, the time spent searching is the sum of the
  searcher's per-file times. Both print with six decimals.

## Consequences

The Searcher and the command wiring build these records and resolve the options; the printer has no
dependency on either. Colours, `--json`, `--passthru` and the binary-file message are left to their
own tasks.
