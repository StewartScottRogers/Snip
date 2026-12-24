---
id: BL-745
title: Take a path that is not UTF-8 on the command line of snip disk and snip list off Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/Unix, Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-745 — Take a path that is not UTF-8 on the command line of snip disk and snip list off Windows

## Goal

On Linux and macOS `snip disk` scans a root whose path is not UTF-8, given on the command line or as the working directory, as gdu 6.0.0 does, and `snip list` lists such a FILE argument as eza 0.23.5 does.

## Context

BL-731 (ADR-0297) reads such names below a root, but .NET gives a program its arguments and its working directory with U+FFFD in place of each such byte, so the root is not found. Linux has the bytes in `/proc/self/cmdline` and `getcwd`; macOS has them in `getcwd` and in `_NSGetArgv`. The same holds for `-i`, whose path never equals a scanned one, and for mount points under `--no-cross`. `PathBytes.TextOf` gives the text to use.

BL-926 asked the same for `snip list` and was merged into this task on 2026-12-24 (BL-928). Measured with eza 0.23.5 on Linux in BL-887 (never read its source, ADR-0003): with a file whose name is `b`, the byte 0xFF and `.txt`, `eza -1 <name>` lists it with exit 0, and `snip list -1 <name>` reports it as missing with exit 2, under every option. Entries of a listed directory with such names do not fail, but show U+FFFD. `Original/Fd/Snip.Fd.UnitLibrary/FdWalkedEntryForColour.cs` notes the same limit for `snip find`. What two ports need goes in `Shared/`.

## Acceptance criteria

- [ ] On Linux, `snip disk -np` with a root named `d` + `FF`, and without a root inside it, lists what the pinned gdu lists.
- [ ] On Linux, `-i` with such a path leaves out that directory and not one named with U+FFFD beside it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [ ] A differential test on Linux compares such a file and such a directory as arguments of `snip list`, under `-1`, `-l` and `-T`, with eza byte for byte.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f755c29a 2019fa6e 45a3a303 6ccb7178.
