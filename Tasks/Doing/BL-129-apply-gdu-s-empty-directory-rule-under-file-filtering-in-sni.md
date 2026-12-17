---
id: BL-129
title: Apply gdu's empty-directory rule under file filtering in Snip.Gdu.Scanner's totals
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-084]
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskUsageTotals.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskUsageTotalsTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanFilter.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-129 — Apply gdu's empty-directory rule under file filtering in Snip.Gdu.Scanner's totals

## Goal

When a scan filters files (--type, --exclude-type, a time filter or --min-size), Snip.Gdu.Scanner's totals give a directory holding only emptied directories gdu's sizes, and --min-size leaves directories without a kept file out of the tree as gdu 6.0.0 does.

## Context

gdu's `resolveDirStats` (pkg/analyze/dir.go at v6.0.0; MIT, may be read) collapses a directory whose entries are all empty directories to one item with `totals.size + EmptyDirSize` when file filtering is on (`Options.FilteringFiles()`), so fixture t's `/a` lists as `1.0 KiB` (its 512 B plus b's 512 B) under `-npa --max-age 1d t` and `-npa --until 2021-01-01 t`; `DiskUsageTotals` today gives 512 B. The totals need to know whether files are filtered: add that to the `IScanFilter` seam or to `DiskUsageTotals.Compute` (BL-084's filters are in `Snip.Gdu.Scanner.UnitLibrary/Filters`). Separately, `--min-size` hides directories without a kept file: measured `-npa --min-size 500 t` lists only `/a`, `--min-size 100 t` lists `/a` and `/.h` (`/c`, whose only file is 1 B, is left out), `--min-size 1001 t` lists `4.9 KiB /a` - while `-T json t` keeps `512 B /c` and `512 B /.h`. Find where gdu does this (pkg/analyze or the stdout UI) and port it to the right Gdu part; widen `touches` if it is the report. Measured with gdu 6.0.0 on 2026-12-17 (BL-084's Notes).

## Acceptance criteria

- [ ] A unit test scanning fixture t with a time filter that empties /a/b gives /a an apparent size of 1024 on the Windows-flavoured file system, as gdu's `1.0 KiB /a`.
- [ ] Unit tests reproduce the measured --min-size 100, 500 and 1001 listings on fixture t (which directories appear).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7d3c35d1 bbe6a6c0 45a3a303.
