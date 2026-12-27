# ADR-0460 — gdu's analysis selects and orders the listing as entries before formatting

- **Status:** Accepted
- **Date:** 2026-12-26; the decision is of 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-085, recorded by BL-870)

## Context

BL-085 ported what gdu 6.0.0 (MIT, tag v6.0.0) prints without its terminal UI: `printAnalyzedDir`, `sortSettings`, `printTopFiles`,
`printDirWithDepth`, `TopList` and `sortFiles`. The index named this decision ADR-0044, but its file was never committed, and that
number is bat's. This records it from the code and from the pinned gdu, measured again on 2026-12-26 (Windows x64).

## Decision

- **Choosing is apart from formatting.** `DiskListingSelector.Select(root, ListingOptions)` in `Snip.Gdu.Analysis` gives a
  `DiskListing`: its `ListingKind` and its `ListingEntry` items (item, display path, depth) in gdu's order. `Snip.Gdu.Report` makes the
  text of them (ADR-0058). The entries are made when they are asked for since ADR-0363.
- **One report is chosen.** A file as the root is always its total. Otherwise `--top` wins over `--depth`, which wins over
  `--summarize`; without any of them the root's children are listed. A `--top` or `--depth` of 0 counts as not given.
- **`DiskItemOrder` sorts each directory** by disk usage, or by apparent size under `-a`, largest first. The configuration file's
  `sorting` can name `name`, `itemCount` or `mtime` instead, and `asc`; `--reverse-sort` turns the order round.
- **Equal items go by base name in natural order** (`NaturalOrder`, from maruel/natural 1.3.0), and descending is the exact reverse of
  ascending. So with the default order equal sizes list `s10` before `s2`.
- **`--depth` lists the root, then each directory before its children**, by whole path.
- **`--top` lists files only, largest first**, whatever `sorting` and `--reverse-sort` say. The walk takes each directory by disk usage,
  largest first, and a file as large as the smallest one kept does not displace it (`TopFileList`).
- **Several roots hang below a virtual top**, `(multiple)`, and are listed by whole path.

## Measured on gdu 6.0.0

`tie` holds `s2` and `s10` of 512 bytes, and `g`, `f10`, `f2`, `F1` and the folders `d1` and `d2` of 10; `z` holds files of 20 and 30
bytes. All with `-npa --no-prefix`:

| Command line | Lists |
|---|---|
| `tie` | `s10 s2 g f10 f2 /d2 /d1 F1` |
| `--reverse-sort tie`, or `sorting: {by: name, order: asc}` | `F1 /d1 /d2 f2 f10 g s2 s10` |
| `-t 3 tie`, also with `--reverse-sort` or that `sorting` | `s10 s2 g` |
| `-t 9 tie/d1 tie/d2` | `d2\same`, `d1\same` |
| `-t 1 --depth 1 -s z` | the largest file |
| `--depth 1 -s z` | `z`, then its files, by whole path |
| `-t 0 --depth 0 z` | the files of `z` |
| `-t 2 --depth 2 z/two` | the total, `two` |
| `-s z tie` | the total, `(multiple)` |

## Consequences

- The order can be tested on a tree in memory, without any text: `DiskListingSelectorTests` pins the rows above that BL-085 measured.
- gdu's sort is not stable, so `--top` can order more than twelve files of equal size otherwise than Snip (`KnownDifferences.txt`, BL-606).
