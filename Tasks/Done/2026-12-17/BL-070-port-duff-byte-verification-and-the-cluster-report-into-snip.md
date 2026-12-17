---
id: BL-070
title: Port duff byte verification and the cluster report into Snip.Duff.Verification
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-021]
touches: [Original/Duff/Snip.Duff.Verification.UnitLibrary, Original/Duff/Snip.Duff.Verification.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-070 — Port duff byte verification and the cluster report into Snip.Duff.Verification

## Goal

Snip.Duff.Verification confirms clusters byte by byte under -t and writes duff's cluster report: headers from -f, -e excess mode and -0 null terminators.

## Context

duff 0.5.2 is zlib-licensed and its source may be read and translated (Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md). No pinned binary exists: the oracle is the 0.5.2 source tag (ADR-0032), inventory in Documentation/Product/Upstreams/Duff.md. Source: https://github.com/elmindreda/duff/tree/0.5.2/src (duffutil.c print_cluster_header and the cluster report in duffdriver.c). It takes clusters through a type it defines (or Grouping's, through a project reference if Grouping has landed; record which under Notes) and writes to a TextWriter.

## Acceptance criteria

- [x] With thorough mode (-t) files of a candidate cluster are compared byte by byte and split into clusters of truly identical files.
- [x] Headers expand %n, %i (from 1), %s, %d and %c (lower-case hex digest) and %%; any other escape prints as written; the default formats with and without -t are duff's.
- [x] Excess mode (-e) prints all but one file of each cluster and no headers; -0 ends each file name with a null character instead of a newline.
- [x] Each output text is pinned by a unit test citing the 0.5.2 source line it comes from.
- [x] The library meets the 100% line and branch coverage, complexity and CRAP gates (Measure-CodeQuality.ps1).

## Notes

- Takes clusters through its own `DuffFile(Path, Size)` record, not Grouping's: BL-069 (Grouping) was still in Doing with no type to reference. The command maps Grouping's candidates to it (ADR-0038).
- Oracle: duff 0.5.2 source (`src/duff.c`, `duffdriver.c`, `dufffile.c`, `duffutil.c` read from the 0.5.2 tag); every output test cites its source line.
- `ByteComparisonClusterSplitter` ports `process_clusters` + `compare_files`/`compare_file_contents`: size mismatch unequal, empty files equal unopened, open/read failures warn `duff: <path>: <message>` (silent with -q) and drop the file. Sample comparison and the same-inode shortcut are left out: they only skip work and never change the result.
- Files open through a `Func<string, Stream>` seam; the warning prints the exception's message, so the command's opener supplies strerror's text (left to the command wiring, BL-071).
- Header: unknown escape before isgraph/isspace (C locale) prints as written, before anything else (control or any non-ASCII char) prints nothing; trailing `%` prints a newline and ends the header.
- Measure-CodeQuality.ps1 -Library Snip.Duff.Verification.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. 36 unit tests; full fast suite green. Tests use in-memory streams only, so they are platform-neutral (CI on Linux/macOS criterion is met by that).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8313a524 c8c05f7c d31b19dc 78dfd480 f31f6850.
- 2026-12-17: Doing -> Done. Snip.Duff.Verification splits -t candidates byte by byte and writes duff's cluster report (-f headers, -e, -0)
