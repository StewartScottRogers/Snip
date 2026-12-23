---
id: BL-511
title: Open csvkit input files that another process is writing, as Python does
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitToolEnvironment.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitToolEnvironmentTests.cs, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitProcessEnvironment.cs, Original/Csvkit/Snip.Csvkit.UnitTests, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/PythonFileOpening.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/PythonFileOpeningTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0308-csvkit-tools-open-an-input-file-with-the-sharing-cpython-s-open-has.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-511 — Open csvkit input files that another process is writing, as Python does

## Goal

A csvkit tool reads a file that another process has open for writing, as csvkit does, instead of refusing it with `PermissionError`.

## Context

Found by BL-478. `CsvkitToolEnvironment.FromProcess` and `CsvkitProcessEnvironment` open files with `File.OpenRead`, which shares only reading. Measured on Windows 11: a file another process holds open for reading and writing with `FileShare.Read` makes `File.OpenRead` throw a sharing violation, while the C runtime's `_wopen`, which CPython's `open` calls, opens it. A log or an export still being written is the usual case. Off Windows .NET takes an advisory lock for `File.OpenRead`, which CPython never does, so a file another .NET process holds with `FileShare.None` gives errno 11 on Linux; check whether `FileShare.ReadWrite | FileShare.Delete` avoids that lock.

## Acceptance criteria

- [x] A test on Windows opens a temporary file for writing with `FileShare.Read`, then reads it through each environment's `OpenFile`.
- [x] Snip.Csvkit.Arguments.UnitLibrary and Snip.Csvkit.UnitLibrary meet the coverage and complexity gates.

## Notes

- Decided in ADR-0308: `PythonFileOpening.OpenForReading` opens the file for both environments. `touches` was widened by that new class, its tests, the project's `CLAUDE.md`, the ADR and its index row; no other task in Doing names them.
- Windows 11, `_wopen` against .NET with nine kinds of holder: `FileShare.ReadWrite` gave `_wopen`'s answer for all nine. Adding `FileShare.Delete` did not: it opens a file its holder deletes on closing, which `_wopen` refuses.
- The Context's question: no. On Linux .NET takes the lock with every `FileShare` value, and its reader keeps a `FileShare.None` writer out. The file is opened through the runtime's own `open` wrapper there instead.
- Compared with csvkit 2.2.0 (Python 3.14.11) in a Linux container, `csvcut` only: exit code, stdout and stderr are the same for a file another process holds with `flock -x`, a directory, a missing file, an empty file, `/dev/null`, a path through a link and one through a missing directory; and for a denied file as a normal user. Output is also the same for a named pipe and `/dev/stdin`.
- Growing, shrinking and deletion during a read are unit tests of the opened stream. On Linux Python's own `open` also reads what was appended, ends early and reads a deleted file to its end; how much a shrunk file still gives differs with the buffer size. On Windows only the sharing was compared, with `_wopen`, not with Python.
- macOS was not measured; CI runs the unit tests there.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8d821094 9f655fc0.
- 2026-12-23: Doing -> Done. csvkit tools read a file still open for writing, with the sharing Python's open has (ADR-0308).
