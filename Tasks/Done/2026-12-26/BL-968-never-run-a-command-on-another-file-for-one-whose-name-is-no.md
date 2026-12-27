---
id: BL-968
title: Never run a command on another file for one whose name is not UTF-8 in snip find
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Shared/Walk, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests, Documentation/Product/Upstreams/Fd.md]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-968 — Never run a command on another file for one whose name is not UTF-8 in snip find

## Goal

On Linux and macOS `snip find` never gives a program, or a filter, another file than the one it found.

## Context

Measured on Linux in BL-964, against fd 10.5.2, with `bad` + `FF` beside `bad` + U+FFFD. .NET reads the byte as U+FFFD, which is the name of the other file:

- **It deletes the wrong files.** `snip find -t f . e/bad<FF> -x rm` empties the folder `e/bad<U+FFFD>` and leaves the one given; so does `cd e/bad<FF>; snip find -t f -a . -x rm`. fd deletes in the folder given.
- `-x cat` and `-X cat` on the folder above read the second file twice. When no such file is there the command is given a name that does not exist.
- `-t f -S -6b . d -x rm`, with 5 bytes in the first file and 9 in the second, deletes nothing: the size is asked of the wrong file. fd deletes the first.

ADR-0447 has the rule `snip duplicates` keeps: a name that could be another file's is left out with a warning. `Shared/UnixPaths` reads names, arguments and the working directory by
their bytes (ADR-0297, ADR-0423). `Snip.Walk` lists folders for `snip find`, `snip search` and `snip fuzzy`: if it must change, file that as its own task first, as the board asks. BL-744 is about the bytes
`snip find` prints and does not cover what it runs.

## Acceptance criteria

- [x] Differential tests on Linux pin the three cases above, with `-x` and `-X`, against fd: each command runs on the file fd gives it, or is not run at all and a warning says why.
- [x] A test on Linux pins that no file outside the folder given is deleted, for a root and for a working folder that is not UTF-8.
- [x] A line in `KnownDifferences.txt` says what is still not as fd does, if anything.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- The names are walked, sized and typed by their bytes since BL-744, so only what `-x` and `-X` start had to change: `ByteKeepingCommandLine` (ADR-0469). `Shared/Walk` is unchanged.
- Also changed: `KnownDifferences.txt` (one line) and ADR-0469 with its index row.
- Measured on Linux against fd 10.5.2: FdNameBytesDifferentialTests and FdNameBytesExecDifferentialTests, 52 of 52 passed.
- Found beside it: what a command writes is decoded as UTF-8 on its way out, so bytes that are not UTF-8 become U+FFFD (BL-973).

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 870e476e 36f8a4d5 ef2950f1 45a3a303.
- 2026-12-26: Doing -> Done. snip find -x and -X hand a program names that are not UTF-8 by their bytes (ADR-0469)
