---
id: BL-787
title: Resolve links in a snip find -a search path and refuse one that is a link to nothing as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitLibrary/FdPathFiles.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchRootLinksTests.cs, Original/Fd/Snip.Fd.UnitTests/DirectoryJunction.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitTests/FdPrintingOptionsTests.cs, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-26
---
# BL-787 — Resolve links in a snip find -a search path and refuse one that is a link to nothing as fd does

## Goal

`snip find -a` prints results below a search path that is a link as fd 10.5.2 does, and a search path that is a link to nothing is refused as fd refuses it.

## Context

ADR-0017, ADR-0024. Measured on fd 10.5.2:

- Linux: with `ldir` a link to `dir`, `fd -a . ldir` prints `<current directory>/dir/deep.rs`: with `-a`, fd resolves every link in the search path. snip prints `<current directory>/ldir/deep.rs`. On Windows fd keeps `jdir`, a junction, as snip does.
- Windows: with `jnone` a junction to nothing, `fd . jnone` writes `[fd error]: Search path "jnone" is not a directory.`, then `[fd error]: No valid search paths given.`, and exits 1, as it does for a junction to itself. snip prints nothing and exits 0, because `Directory.Exists` says yes for such a junction.

## Acceptance criteria

- [x] Unit tests pin both cases, the first on Linux and macOS only and the second on Windows.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-583.
- `touches` widened: the platform arms belong in `FdPathFiles`; the link tests are in their own file with a junction maker; two tests with `-a` resolve their temporary folder, a link on macOS.
- Measured on fd 10.5.2 on Windows and Linux (ADR-0479). `--base-directory` is not ported, so not compared. `link/..` without `-a` is BL-978.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 6d93c4df 245868ff.
- 2026-12-26: Doing -> Done. snip find -a follows links in a search path off Windows, and a search path that leads to no directory is refused as fd refuses it.
