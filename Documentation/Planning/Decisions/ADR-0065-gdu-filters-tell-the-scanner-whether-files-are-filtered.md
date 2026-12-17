# ADR-0065 — gdu's filters tell the scanner whether files are filtered and whether file-less directories are hidden

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-129)

## Context

gdu 6.0.0 changes two things when a scan filters files. Its `resolveDirStats` (pkg/analyze/dir.go)
gives a directory whose entries are all directories counting one item each `totals.size +
EmptyDirSize` (512) and one item, but only when `Options.FilteringFiles()` is true (a type filter,
a time filter or `--min-size` above 0). And its walker (pkg/analyze/walk.go, `done`) discards from
its parent every directory below the root that holds no kept file at any depth and could be read,
but only when `--min-size` is above 0. Measured on fixture t: `--max-age 1d` lists `1.0 KiB /a`;
`--min-size 100` lists `/a` and `/.h` only. ADR-0053 made each filter option one `IScanFilter`,
composed by `AllOfScanFilter`; the totals (`DiskUsageTotals`) and the walk (`DirectoryScan`) knew
nothing of which options were given.

## Decision

`IScanFilter` gains two properties with default implementations returning `false`:
`FiltersFiles` (gdu's `FilteringFiles`) and `HidesDirectoriesWithoutFiles` (`--min-size` above 0).
`FileTypeFilter`, `FileTimeFilter` and `MinimumSizeFilter` turn them on when they have something to
filter by; `AllOfScanFilter` is on when any of its filters is. `DirectoryScanner` passes
`FiltersFiles` to `DiskUsageTotals.Compute`, which applies the only-empty-directories rule after a
directory's children are added; `DirectoryScan` leaves out a scanned child directory with no
children and no read error when `HidesDirectoriesWithoutFiles` is on (children are scanned first,
so a directory holding no kept file at any depth has none left).

## Consequences

- The facts gdu derives from its options travel with the filters built from those options, so a
  caller composing filters cannot set them inconsistently, and the directory filters need no change.
- Disk usage is never collapsed, as in gdu; only the apparent size and item count are.
- The virtual top over several roots and the root itself are never hidden, as gdu never discards a
  node without a parent.
