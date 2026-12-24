---
id: BL-749
title: Report a blank or NUL-holding input file name in every csvkit tool as Python does
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-508, BL-509]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/PythonOpenError.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion/DiskArgumentFileSystem.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/PythonOpenErrorTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Common/WindowsArgumentExpansion/DiskArgumentFileSystemTests.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyFileOpening.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvFiles.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvFilesTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvSheetFileTests.cs, Original/Csvkit/Snip.Csvkit.UnitTests/InputNameNetRefusesTests.cs, Documentation/Planning/Decisions/ADR-0300-snip-csv-reports-a-file-name-net-refuses-as-python-does-and-never-runs-a-query-files-name-as-sql.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-749 — Report a blank or NUL-holding input file name in every csvkit tool as Python does

## Goal

Every `snip csv` tool given a blank input file name, or one holding NUL, reports Python's error and exits 1 instead of ending `snip` with an unhandled .NET `ArgumentException`.

## Context

`CsvkitInputFile.ReadAllBytes` translates `IOException` and `UnauthorizedAccessException` only. .NET throws `ArgumentException` for a name holding NUL on every platform and for a blank one (`" "`) on Windows. BL-509 fixed this for `csvgrep -f` and `csvpy`; ADR-0300 holds the measured answers: `FileNotFoundError: [Errno 2] No such file or directory: ' '` and `ValueError: embedded null character`. `CsvpyFileOpening.Open` shows the mapping.

## Acceptance criteria

- [x] Unit tests in `CsvkitInputFileTests` pin the exception's type and message for a name holding NUL on every platform, and for a blank name over a fake `openFile` that throws `ArgumentException`.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- `touches` widened: in2csv reads xls, xlsx and dbf through `In2csvFiles`, not `CsvkitInputFile`, and crashed the same way. The
  mapping now lives in `PythonOpenError`, which csvpy, in2csv and `CsvkitInputFile` share.
- `InputNameNetRefusesTests` runs every tool through the real command: all but csvpy ended in `ArgumentException` before.
- Fixed on the spot: csvpy gave the Windows NUL text on every platform (ADR-0305 measured `embedded null byte` on Linux; ADR-0300
  corrected), and on Windows a wildcard under a blank directory (`' /*'`) ended `snip` in the argument expansion.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e4531669 a7d6ebd3.
- 2026-12-24: Doing -> Done. Every snip csv tool reports Python's error and exits 1 for a blank or NUL-holding input file name.
