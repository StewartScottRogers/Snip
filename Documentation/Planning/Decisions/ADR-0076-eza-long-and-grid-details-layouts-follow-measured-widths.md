# ADR-0076: eza's long and grid-details layouts follow the measured widths

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-123)

## Context

`-l` prints a table of the long-view columns, `-h` adds a header line, and `-l -G` with a known width
(a terminal, or `-w`) prints grid-details: several long-view entries per line. eza is EUPL-1.2, so the
rules below were worked out only from the pinned eza 0.23.5 binaries: the Windows x64 release on a
fixture of four entries (two to nine for grid-details, every width from 10 to 300 swept), and the
Linux x86_64 release under WSL for the Unix-only columns (inode, octal, links, blocks, user, group,
security context, Git and Git repository).

## Decision

- `Snip.Eza.Render.Long` takes the columns, the styled cells and the header settings as plain
  parameters (`LongListing`, `LongColumnChoice`); no reference to `Snip.Eza.Options`.
- Column order: inode, octal, permissions, links, size, blocks, user, group, flags, security context,
  modified, changed, created, accessed, Git, Git repository; the name always last. On Windows eza
  prints no inode, octal, links, blocks, user, group or security context column even when asked,
  and heads the attributes column `Mode`.
- Long table: each column is as wide as its widest cell, the header included; inode, links, size,
  blocks and Git are right-aligned, the rest left-aligned; columns are one space apart and the name
  is not padded. An empty listing prints nothing, not even the header. Under colour each header is
  wrapped in `ESC[4m` and `ESC[0m`, the padding outside the escapes.
- Grid-details: each entry is one cell: its padded long-view cells, each followed by a space, then
  one more space and the name; under `-h` the name is padded to the width of `Name`. The cells fill
  down each column and columns are four spaces apart; the last cell of a line is not padded. The
  column count is `n` when `n` copies of the widest cell plus separators fit; otherwise the most
  columns from `n - 1` down to two whose column widths (an empty trailing column counting zero) plus
  four spaces between every pair of them fit; otherwise one. `-x` is not a grid-details direction:
  `-l -x` prints the long table and `-l -x -G` fills down.
- Grid-details header: one header cell per column counted, empty trailing columns included. A header
  over a filled column is padded to that column and followed by four spaces, the last one too; a
  header over an empty column is printed bare. This reproduces every measured header line, including
  the ones with more headers than filled columns.

## Consequences

- The command hub (BL-124) builds each cell from `Snip.Eza.Metadata`'s formatters and the name from
  the Names part, picks the columns with `LongColumnSelection.Select`, and calls `LongOutput.Render`.
- `EZA_GRID_ROWS` (the fewest rows before grid-details is used) is not applied here; the hub decides
  whether to ask for grid-details.
