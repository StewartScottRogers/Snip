---
id: BL-510
title: Report a file in2csv cannot read or --write-sheets cannot create as Python's OSError
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvFiles.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvTool.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/SheetFilePath.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls/XlsRecordReader.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests, Documentation/Planning/Decisions/ADR-0305-in2csv-creates-a-sheets-file-where-open-does-also-for-a-name-that-leaves-the-folder.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-510 — Report a file in2csv cannot read or --write-sheets cannot create as Python's OSError

## Goal

`snip csv in2csv` reports an Excel, DBF or other binary input it cannot open, and a `--write-sheets` file it cannot create, as Python does, instead of ending `snip` with an unhandled .NET exception.

## Context

BL-478 fixed this for text input, in `PythonOpenError.From` (`Snip.Csvkit.Arguments`, `Input/`, ADR-0184). `In2csvFiles.ReadAllBytes` holds an older copy that translates only a missing file, a denied one and a directory, so on Windows `in2csv q*.xlsx` with no match throws an unhandled `IOException`. `In2csvBinaryConversion.WriteFile` calls `CreateFile` with no translation at all, so a read-only or locked sheet file crashes on every platform. Upstream opens it with `open(filename, 'w')`, whose errors have the same form.

## Acceptance criteria

- [x] Unit tests over fake `OpenFile` and `CreateFile` functions pin the standard error and exit code for an `IOException` with HResult 0x8007007B (an invalid name) from each, and for an `UnauthorizedAccessException` from `CreateFile`.
- [x] `In2csvFiles.cs` words no `[Errno` message itself.
- [x] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- `PythonOpenError.From` gives a directory on Windows `PermissionError`, or `FileNotFoundError` after a last backslash (BL-508, ADR-0304). The tests here that pin `IsADirectoryError` need an answer for each platform.
- `touches` widened: the real `CreateFile` is in `In2csvTool.cs`; `SheetFilePath.cs`, ADR-0305 and this library's `CLAUDE.md` follow from what was measured.
- Three members of `Xls/` were already outside the gates the last criterion names, and are fixed here: `VersionFrom` split for its complexity, and tests, measured from in2csv, for a BIFF2 `STRING` record and a master table marked empty with -1 or 0.
- Found by measuring: off Windows a sheet named `x/../../escaped` made snip write outside the folder where in2csv ends in `FileNotFoundError`, because .NET takes `x/..` out of the text. Fixed by `SheetFilePath` (ADR-0305).
- Compared `In2csvTool.Run` with in2csv (csvkit 2.2.0, Python 3.14.11, Linux, not root), exit code, both outputs, and the files left with their modes and contents, for `--write-sheets - --use-sheet-names`: 20 xls and 10 openpyxl-made xlsx workbooks with odd second sheet names; `..` through a directory, links, a loop and a missing one; directories, read-only and locked files in place; and missing, directory, denied, looping and too long xls, xlsx and dbf inputs. Two newline cases differed only in the comparison's own listing.
- Still different there: a path through a file (`NotADirectoryError`, known from ADR-0184), a directory before `..` that may not be searched (ADR-0305), a full disk (BL-751), `..` in the input's path (BL-752), the traceback of `-v`.
- Windows has no csvkit to compare: 24 names were opened with `_wopen` and .NET's `FileStream`. The same files appeared; the results agree once `PythonOpenError` words them, but for a name over 255 characters (ADR-0184). The NUL's text there is read from CPython's source. macOS was not measured.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e5e5c256 58160459 5e23bed6.
- 2026-12-23: Doing -> Done. in2csv words a file it cannot open or create as Python does, and a sheet's name leaves the folder only where in2csv lets it.
