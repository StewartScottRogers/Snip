---
id: BL-963
title: Find files whose names are not UTF-8 in snip duplicates on Linux and macOS
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-744]
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Original/Duff/Snip.Duff.Verification.UnitLibrary/ControlCharacterText.cs, Original/Duff/Snip.Duff.Verification.UnitTests/ControlCharacterTextTests.cs, Conformance/Duff/Snip.Conformance.Duff.IntegrationTests, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-963 — Find files whose names are not UTF-8 in snip duplicates on Linux and macOS

## Goal

On Linux and macOS `snip duplicates` compares and reports a file whose name is not UTF-8 as duff 0.5.2 does, with the bytes of its name.

## Context

Found in BL-944 by running both in the container of `Sandbox/upstream-containers`. `DiskDuffFileSystem.ListNames` reads a name through .NET, which puts U+FFFD in the place of each such byte, so `DiskDuffFileSystem` then asks for a file of another name. Names given as arguments or on standard input lose the byte the same way.

With `ok`, `d/bad` + `FF` and `d/c1` + `9B` + `31m` all holding the same text, `duff -f '' -r ok d` lists all three. `snip duplicates` prints `duff: d/bad<U+FFFD>: No such file or directory` for each of the two, leaves them out and exits 0. That is so with `-r`, with arguments and with names on standard input.

**It can lose data.** With `d/bad` + `FF` holding `1111` and a file named `d/bad` + U+FFFD holding `2222`, duff reports nothing. `snip duplicates -r d`, also with `-t`, reads the second file twice and reports two copies, and `-re` names it as the one to delete.

`Shared/UnixPaths` (ADR-0297, ADR-0423) already holds such a byte as a lone surrogate, opens files by it and reads arguments by their bytes; `snip disk` and `snip list` use it. How a port writes the bytes to standard output and error is decided in BL-744, so this waits for it. At a terminal a byte 80 to 9F is written as `\x9B` (ADR-0415); on Windows half a surrogate pair is no byte and stays as it is.

## Acceptance criteria

- [x] Differential tests, run by `Test-CsvkitAndDuff.ps1`, match duff's bytes for a name with `FF` and one with `9B`: found by `-r`, given as an argument, read from standard input, with `-e`, `-0`, and in a warning about a missing file.
- [x] A differential test on Linux pins a directory that holds both `bad` + `FF` and a file named `bad` + U+FFFD with other content: no duplicate is reported.
- [x] A unit test pins that a byte 80 to 9F is text at a terminal, and that half a surrogate pair in a name on Windows is unchanged.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] `Documentation/Product/Upstreams/Duff.md` says how names that are not UTF-8 are read and written.

## Notes

- `touches` widened (no other task in Doing names these): `Snip.Duff.Verification.UnitLibrary` (`ClusterReport` writes names through a delegate), `Shared/StandardStreams` (`PathBytesOutput.TakesBytes`), ADR-0467 with its index row, and `KnownDifferences.txt`.
- ADR-0467: the .NET API, the MCP server, Windows half pairs and a given name with a real U+FFFD are still left out, where duff lists the last.
- `Test-CsvkitAndDuff.ps1 -Filter FullyQualifiedName~Duff`: 70 passed, 0 skipped.

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 80623a0c 87e2785e 68b9450f 45a3a303 37375918.
- 2026-12-26: Doing -> Done. snip duplicates compares and lists names that are not UTF-8 by their bytes on Linux and macOS (ADR-0467); differential tests 70 passed against duff 0.5.2; gates pass for the three libraries changed.
