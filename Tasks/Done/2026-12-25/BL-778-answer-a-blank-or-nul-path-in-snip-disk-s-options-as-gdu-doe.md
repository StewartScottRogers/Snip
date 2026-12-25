---
id: BL-778
title: Answer a blank or NUL path in snip disk's options as gdu does, without a crash
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/GoPathTwin.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/IgnoredDirectoryPathsFilter.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/IgnoreFileLines.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/JsonAnalysisFile.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisFileTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduOutputFile.cs, Original/Gdu/Snip.Gdu.UnitTests/GduOutputFileTests.cs, Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs, Original/Gdu/Snip.Gdu.Storage.UnitTests/ScanDatabaseTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/UnusablePath.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/UnusablePathTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTruncatedFileTests.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientDiskUnusablePathTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueDiskUnusablePathTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduDatabasePathDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduIgnoreFileDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduOutputFileDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-778 — Answer a blank or NUL path in snip disk's options as gdu does, without a crash

## Goal

A path of only spaces, or one that cannot be made absolute, given to an option of `snip disk` gives what gdu 6.0.0 gives, and never an unhandled exception.

## Context

Measured while delivering BL-567, with `-np` and an empty config file. The roots themselves are done: `IScanFileSystem.GetFullPath` raises `AbsolutePathException` with gdu's text, and `GduDiskRun` prints it.

On Windows each of these ends snip with an unhandled `ArgumentException` or `AbsolutePathException` (the .NET API throws it, the MCP server answers `isError`), where gdu:

- `-i ' '` lists the directory and exits 0: a path that has no absolute form is only matched as given (`GoPathTwin`).
- `-f ' '` prints `Error: opening input file: open  : The system cannot find the path specified.` and exits 1.
- `-X ' '` prints `Error: open  : The system cannot find the path specified.` and exits 1.
- `--db ' ' --read-from-storage` prints `Error: reading the database: GetFileAttributesEx  : The system cannot find the path specified.` and exits 1 (`ScanDatabase.ParentOf`).
- `-o ' '` prints `Error: scanning dir: writing output file: rename .\. .<random number>.tmp  : The system cannot find the path specified.` and exits 1.

On Linux those five give gdu's answer already. There, `-i rel /x/w` run in a working directory that was deleted exits 0 in gdu and crashes snip, from the same call in `GoPathTwin`. The empty path matches gdu in every one of these options on Windows, and in `-f` and `-o` on Linux.

Not measured: a path holding a NUL in these options, which only the .NET API and the MCP server can pass, and `--db ' '` without `--read-from-storage`.

## Acceptance criteria

- [x] On Windows `-i ' '`, `-f ' '`, `-X ' '`, `--db ' ' --read-from-storage` and `-o ' '` print and exit as the pinned gdu does (for `-o`, all but the random number).
- [x] On Linux `-i rel` with an absolute root, in a working directory that was deleted, lists the root and exits 0.
- [x] A path holding a NUL in each of these options gives an exit code and an error text through the .NET API, not an exception.
- [x] Each fix has a unit test in its own library; dotnet build is clean and the fast tests are green.

## Notes

- `GoPathTwin` (`-i`, also in a deleted working directory) and `-o` with only spaces had been fixed by earlier tasks; both were measured again here, and `-i` got a unit test in the scanner.
- `touches` widened: the cause is one, so `UnusablePath` in the scanner tells it for every option, and `SystemScanFileSystem` finds nothing at such a path. On Linux
  `lstat` took what is before a NUL for the path, so an entry was found that the path does not name. No file was ever overwritten so: the run ended with .NET's
  `ArgumentException` at the next step (checked with the old code on Linux).
- Measured on Windows: `--db ' '` without `--read-from-storage` prints `Error: creating sqlite analyzer: unable to open database file (14)`, exit 1.
- gdu cannot be given a NUL on a command line: those texts carry Go's `invalid argument` and are not compared with gdu.
- Fixed on the spot: `--log-file` and `--config-file` of only spaces on Windows now name the path, as gdu does. One line added to `KnownDifferences.txt`.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: c2ff77e1 bdd87999 66dffbe6 5f5f5268.
- 2026-12-24: Doing -> Backlog. Put back before a reboot: claimed minutes before, and no file changed.
- 2026-12-24: Backlog -> Doing. Criteria at claim: c2ff77e1 bdd87999 66dffbe6 5f5f5268.
- 2026-12-24: Doing -> Done. A path of only spaces, or with a NUL, in -i, -f, -X, -G, --db and -o of snip disk gives gdu's error and exit code, and touches no file.
