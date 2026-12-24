---
id: BL-671
title: Answer over-long ignore patterns and over-large size totals in snip disk as gdu does instead of an unhandled exception
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Storage.UnitTests/StoredTreeTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Filters, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json/GoJsonNumber.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/GoJsonNumberTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Devices/DiskTableView.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Devices/DiskTableViewTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0365-snip-disk-reads-ignore-files-and-extreme-sizes-as-go-does-on-x64.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-671 — Answer over-long ignore patterns and over-large size totals in snip disk as gdu does instead of an unhandled exception

## Goal

`snip disk` answers an ignore pattern longer than a path may be, and sizes whose total does not fit an int64, as gdu 6.0.0 does, instead of ending with an unhandled exception.

## Context

Found while doing BL-657. On Windows `-X FILE` with one line of 100,000 characters ended snip with a `PathTooLongException` from `GoPathTwin.Of`; gdu printed `Error: bufio.Scanner: token too long` (measured on 2026-12-23), as Go's scanner refuses a line over 64 KB. A pattern between Windows's path limit and 64 KB is not measured. `DirectoryBrowser` in the terminal UI adds up sizes with the checked `Enumerable.Sum`, which by reading the code throws for a crafted export of two files of 9e18 bytes; the import itself wraps around since BL-657.

## Acceptance criteria

- [x] An `-X` file with a line over Go's limit gives gdu's measured error, and a pattern of 40,000 characters gives what gdu gives.
- [x] A directory whose entries' sizes add up to more than an int64 holds is shown by `DirectoryBrowser` without an exception, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` was widened during the work: `SystemScanFileSystem.cs` turns .NET's exception into Go's error, `GoJsonNumber.cs` reads an export's out-of-range sizes as gdu does, the bars and the disks' footer add up the same untrusted sizes, and the ADR, the project notes, `KnownDifferences.txt` and the differential tests record it.
- Measured with gdu 6.0.0 on Windows and on Linux: 65,535 bytes in a line are read, 65,536 are `Error: bufio.Scanner: token too long`, a carriage return counted. A pattern of 40,000 characters is used as any other. ADR-0365 has the rest.
- Two files of 9e18 bytes are shown as gdu shows them, with a total that wraps around, in `GduExtremeSizeScreenDifferentialTests` (Windows only, as every screen comparison).
- Follow-up tasks: BL-850 (patterns that are not UTF-8, error texts), BL-851 (`-G` patterns with a class), BL-852 (speed of large patterns), BL-853 (error text of a root with a long name, Low).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e366762c 4e2b656f 96de3cbe.
- 2026-12-24: Doing -> Done. Long ignore patterns and extreme sizes are answered as gdu 6.0.0 does on x64 (ADR-0365).
