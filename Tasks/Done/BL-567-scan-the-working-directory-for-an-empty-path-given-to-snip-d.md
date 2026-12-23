---
id: BL-567
title: Scan the working directory for an empty path given to snip disk, as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/AbsolutePathException.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Unix/UnixWorkingDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/AbsolutePathExceptionTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix/UnixWorkingDirectoryTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/InMemoryScanFileSystem.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-567 — Scan the working directory for an empty path given to snip disk, as gdu does

## Goal

`snip disk ''` scans the working directory and exits 0, as gdu 6.0.0 does, instead of ending with an unhandled exception.

## Context

Found while delivering BL-283 (which did not cause it). Measured on Windows: `gdu -np ''` lists the working directory and exits 0; `gdu -np t ''` prints `Error: directory ...\t is nested in ..., scanning both would count it twice` and exits 1. snip ends both with `Unhandled exception. System.ArgumentException: The path is empty.` from `SystemScanFileSystem.GetFullPath`, because .NET's `Path.GetFullPath` refuses an empty path and Go's `filepath.Abs` returns the working directory. Measure `gdu -np ''` on Linux too if a binary is at hand: gdu may stat the empty path there.

## Acceptance criteria

- [x] `snip disk -np ''` prints what the pinned gdu prints in the same directory and exits 0.
- [x] `snip disk -np t ''` prints gdu's nested-directory error and exits 1.
- [x] A unit test in SystemScanFileSystemTests covers the empty path; dotnet build is clean and the fast tests are green.

## Notes

- The crash on `''` was already fixed, with its unit test, by the commit that ported `--log-file` and `--write-config`. This run compared it with gdu 6.0.0 and fixed what the comparison found in roots:
  - Linux: a relative or empty root now keeps the name `PWD` has for the working directory (gdu's error names the link it was entered through). A deleted working directory gives `getwd: no such file or directory`, and one that may not be searched `stat .: permission denied`, both exit 1.
  - Windows: a root of only spaces gives gdu's error and exit 1 instead of an unhandled exception.
  - A NUL in a root, which only the .NET API and the MCP server can pass, gives `invalid argument`. The text is what Go is expected to say and was not compared: no command line can carry a NUL to gdu.
- `touches` widened: a path that cannot be made absolute needs an exception from the scanner and `GduDiskRun` to print it. No other task in Doing named those files.
- Compared, exit code and both streams byte for byte, on Windows and on Linux in a container (the unreadable directories as an unprivileged user): `''` alone, twice, and beside `t`, `.`, `./` and `../u`; spaces; a drive's root and a junction (Windows); `/`, linked, deleted and unreadable working directories (Linux). Windows with a symbolic link as working directory was not run (it needs administrator rights), nor was macOS.
- Console, .NET API and MCP server gave the same answer for ten root and `-i` cases in one working directory on Linux, and for nine of them on Windows; the tenth, `-i ' '`, is BL-778.
- Filed: BL-778 (the same fault in options), BL-777 (error texts for names Windows refuses).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 39fca432 ed19f420 a7589a1e.
- 2026-12-23: Doing -> Done. snip disk answers an empty root as gdu does, and finds its working directory as gdu does through a link, deleted or unreadable
