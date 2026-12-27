---
id: BL-967
title: Never read or write another file for an argument or working folder that is not UTF-8 in snip data, disk, view, json and csv
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Shared/UnixPaths, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Conformance/Harness/Snip.Conformance.IntegrationTests/NotUtf8ArgumentRefusalTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-967 — Never read or write another file for an argument or working folder that is not UTF-8 in snip data, disk, view, json and csv

## Goal

On Linux and macOS no `snip` command reads or writes the file beside the one it was given because an argument, or the working folder, is not UTF-8.

## Context

One cause in five commands: .NET gives a program its arguments with U+FFFD for each byte that is not UTF-8, and works out a relative path from a working folder read the same way.
Measured on Linux in BL-964, with `d/bad` + `FF` beside `d/bad` + U+FFFD:

- **`snip data -I put '$a=9' d/bad<FF>` rewrites the second file** and leaves the first. `snip data tee d/bad<FF>` writes over the second.
- **`cd e/bad<FF>; snip data -I cat f` rewrites `f` of the folder beside it,** though the argument is plain. `snip disk -npo out .` there writes `out` into that other folder.
- **`snip disk -npo d/bad<FF> e` writes its report over the second file;** gdu 6.0.0 writes the first.
- `snip view d/bad<FF>`, `snip json`, also with `--slurpfile`, `snip csv csvcut` and `snip data cat` show the second file without a word; bat 0.27.0 shows the first. Inside such a folder `snip view f` and `snip json f` show the file of the other. `snip csv csvcut` did not.

`ProcessArguments` and `PathBytes` in `Shared/UnixPaths` (ADR-0423) can tell such an argument. The simplest design is one check in the `snip` executable that refuses, before the command runs, an argument that is not
UTF-8, and a working folder that is not, unless the command reads them by their bytes (`snip list`, and `snip disk` for its roots). A real U+FFFD, valid UTF-8, must still work there. `snip find` (BL-968) and
`snip search` (BL-969) walk folders too and are their own tasks; whichever comes first may bring the check. Record the decision in an ADR.

## Acceptance criteria

- [x] Tests on Linux pin each case above, for an argument and for a working folder: the second file is neither read nor written, and the command reads the first or says why not and exits with an error.
- [x] A test on Linux pins that a file really named with U+FFFD is still read by `snip view`, `snip json`, `snip csv` and `snip data`.
- [x] `snip list` and `snip disk` still read a path given by its bytes, as ADR-0423 says.
- [x] A line in `KnownDifferences.txt` says what is still not as the upstreams do.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Delivered as ADR-0468: the executable refuses (exit 2) an argument or working folder that is not UTF-8, except for `disk`, `find`, `list` and `duplicates`; `disk` checks its own file options. `search` and `fuzzy` are refused too.
- `touches` widened: the Linux tests spawn `snip`, so they are Integration tests (Harness project); one comment of a Miller Integration test no longer said what happens; ADR and `KnownDifferences.txt`.
- Run on Linux in a .NET SDK container: the new tests and the Miller prepipe case. The gdu and Miller differential tests against the upstreams were not run here.
- Filed: BL-973 (names read from a list file), BL-974 (.NET API and MCP working folder). BL-969 got a note.

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 3becf6b5 8a8fab61 d568f3d6 04cd9a78 45a3a303.
- 2026-12-26: Doing -> Done. snip refuses an argument or working folder that is not UTF-8 unless the command reads by bytes (ADR-0468).
