# ADR-0058 — gdu's text listing formats plain lines, rounding one decimal as Go does

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-086)

## Context

gdu 6.0.0 prints its non-interactive listing from `internal/stdout/print.go` (`printItem`,
`printItemPath`, `printTotalItem`, `formatSize`) and `internal/common/ui.go` (`SplitSize`,
`SplitCount`, `FormatBlockSize`), MIT, at tag v6.0.0. `Snip.Gdu.Analysis` already chooses and
orders the entries (ADR-0044); what is left is the bytes of each line. Sizes and item counts use
Go's `%.1f`, which rounds the exact binary value and breaks a tie to even, where .NET's `F1`
breaks it away from zero. Measured with the pinned binary: 1280 B is `1.2 KiB`, 1250 B is
`1.2 kB`, 1350 B is `1.4 kB`, 2650 B is `2.6 kB`, 1250 items is `1.2k`.

## Decision

- `Snip.Gdu.Report.UnitLibrary/Text` holds `TextListingFormatter` (one `\n`-ended line per
  entry), `DiskSizeText` (`formatSize`: `--no-prefix`, block size, fixed unit, then the largest
  binary or `--si` prefix), `ItemCountText` (`SplitCount`) and `TextListingOptions`.
- A directory's children print as `%s %9s %s` (flag, size, name) or `%s %9s %11s %s` with `-C`,
  a directory's name after `/` unless the listed items are scanned roots; top files, items to a
  depth and the total print as `%9s %s`. `-C` counts a directory without itself.
- `GoOneDecimalText` formats with .NET's `F1` except at an exact tie (an odd number of
  quarters), which it rounds to even first, so every value matches Go's `%.1f`.
- Only the no-colour form is ported: it is what gdu prints to a pipe, and the form every
  measured row shows. gdu's terminal form (`UseColors`: wider columns, colour escapes) is
  left to its own task, as is reading `BLOCK_SIZE`/`BLOCKSIZE` (the formatter takes the parsed
  block size and suffix) and `--show-symlink-target`, which needs a link target the scanner does
  not keep yet.

## Consequences

The command hub maps `-a`, `-C`, `--no-prefix`, `--si` and `-k` onto `TextListingOptions` and
writes `TextListingFormatter.Format`'s text to standard output.
