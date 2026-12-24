---
id: BL-880
title: Keep the existing file when snip disk's -o cannot finish its export
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduOutputFile.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitTests/GduOutputFileTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduOutputFileDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-880 — Keep the existing file when snip disk's -o cannot finish its export

## Goal

`snip disk -o FILE` leaves an existing FILE as it was when the export cannot be written to its end, and writes to a pipe, a link and a directory as gdu 6.0.0 does.

## Context

Measured on Linux with the pinned gdu 6.0.0 (BL-861), each on throw-away files:

- With the disk full, gdu leaves the existing export, removes its temporary file, prints `Error: scanning dir: write <temporary file>: no space
  left on device` and the message once more, and exits 1. Snip deletes the existing export and ends with an unhandled `IOException`.
- A directory: gdu prints `Error: scanning dir: opening output file: open dir: is a directory` and `opening output file: open dir: is a
  directory`, exit 1. Snip ends with an unhandled `UnauthorizedAccessException`.
- A link to a file: gdu puts a new file in the place of the file it leads to. A link to nothing: gdu puts the export in the place of the link.
  Snip writes to the end of the link in both.
- A socket: gdu prints `opening output file: open sock: no such device or address` in the same two lines. Snip prints .NET's text, with the path.

gdu's `cmd/gdu/app/output.go` (MIT, recorded in `Documentation/Product/Upstreams/Gdu.md`) writes a temporary file beside the target with the
target's permissions and renames it over it. It writes in place when no file can be made there, and into anything but a regular file. It does
not open a pipe or a device before the scan; `GduOutputFile.CheckWritable` does, so a program reading the pipe is told that it ended before the
export begins (read from the code, not measured).

`DatabaseFileWriter` and `DatabasePathCheck` in `Snip.Gdu.Storage` show the look just before the renaming (ADR-0366).

## Acceptance criteria

- [ ] A write that fails half way leaves the existing file's bytes and permissions, leaves no temporary file and gives gdu's message and exit code, in a unit test.
- [ ] A directory, a socket, a link to a file, a link to nothing and a pipe with a reader give gdu's streams, exit code and files on Linux, in a differential test.
- [ ] A refused side effect leaves nothing behind, in a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Gdu.UnitLibrary.

## Notes

- Never try it on a real device.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a795c1e1 afe3af2f 96375dc5 bb0baceb.
