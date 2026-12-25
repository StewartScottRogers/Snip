---
id: BL-940
title: Show control characters in names as text when snip disk writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732, BL-730]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests/GduConfigLoaderTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduTerminalDifferentialTests.cs, Tasks/Backlog/BL-744-write-the-bytes-of-a-name-that-is-not-utf-8-from-snip-disk-a.md, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices/MountedDiskTableFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text, Original/Gdu/Snip.Gdu.Report.UnitTests/Devices/MountedDiskTableFormatterTests.cs, Original/Gdu/Snip.Gdu.UnitTests, Documentation/Product/Upstreams/Gdu.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-940 — Show control characters in names as text when snip disk writes to a terminal

## Goal

At a terminal, a file name or path cannot send `snip disk`'s user an escape sequence or forge a line. To a pipe or a file every byte stays gdu's.

## Context

Decided in ADR-0415. gdu 6.0.0 writes names raw (ADR-0294), and so does snip. At a terminal, each control character of a name but a tab is to be written as Go quotes it: `\x1b`, `\a`, `\n`, `\r`, `\x7f`, `\u009b`. `GoQuotedText` in `Snip.Gdu.Report` has the notation. A backslash in a name stays single, and bidirectional and other format characters stay as they are.

- A listing in every form: coloured, `NO_COLOR`, `TERM=dumb` and `-c`; names, paths, the total's name and the target of `--show-symlink-target`. `TextListingOptions` can carry the choice, made from `GduEnvironment.OutputIsTerminal`, not from whether there are colours.
- `-d`: device and mount point.
- Standard error, when standard error itself is a terminal: `gdu: cannot access`, `gdu: cannot read directory` and every `Error: ` line that quotes a path or an argument. `GduEnvironment` has no such question yet. A line feed that is gdu's own, as in an error about the config file, stays.
- Unchanged: `-o-`, the log file, and the terminal UI, which already leaves control characters out. The .NET API and the MCP server never write to a terminal.

BL-744 would let a raw byte 80 to 9F through; at a terminal it is `\x9b` (see its Notes).

## Acceptance criteria

- [x] With a fake terminal, unit tests pin a listing whose names hold ESC, BEL, a line feed, a carriage return, DEL and U+009B: the plain form (`-c`), the coloured form, `-s`, `-t`, a link target and the `-d` table.
- [x] Unit tests pin that a tab, U+202E and a backslash in a name are unchanged at a terminal.
- [x] Unit tests pin that the same listing and errors keep every byte when the stream is not a terminal, and that output and error are asked about separately.
- [x] A unit test pins `gdu: cannot read directory` and an `Error: ` line with such a path at a terminal.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

- `touches` was widened after checking that no other task in Doing names these files. Every caller of `GduExit.Failure` passes the machine, to ask whether standard error is a terminal. An error about the config file, or about writing the export, now comes as its lines, so that a line feed in a path is told from gdu's own. The differential test at a pseudo-terminal expects the difference.
- A byte 80 to 9F that is not UTF-8 is already written as `\x9b` at a terminal. What the terminal UI prints after it closes is noted in BL-744.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6393f5d4 d0cbc7f4 2f974a6b b0343795 45a3a303 4ee1942c.
- 2026-12-24: Doing -> Done. At a terminal, snip disk writes control characters in names and messages as text; output and standard error are asked about separately.
