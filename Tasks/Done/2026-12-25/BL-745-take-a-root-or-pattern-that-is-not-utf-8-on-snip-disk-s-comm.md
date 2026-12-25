---
id: BL-745
title: Take a path that is not UTF-8 on the command line of snip disk and snip list off Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Shared/UnixPaths, Original/Gdu, Original/Eza, Conformance/Gdu, Conformance/Eza, Snip.slnx, Directory.Build.props, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, .claude/skills/new-project/SKILL.md, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-745 — Take a path that is not UTF-8 on the command line of snip disk and snip list off Windows

## Goal

On Linux and macOS `snip disk` scans a root whose path is not UTF-8, given on the command line or as the working directory, as gdu 6.0.0 does, and `snip list` lists such a FILE argument as eza 0.23.5 does.

## Context

BL-731 (ADR-0297) reads such names below a root, but .NET gives a program its arguments and its working directory with U+FFFD in place of each such byte, so the root is not found. Linux has the bytes in `/proc/self/cmdline` and `getcwd`; macOS has them in `getcwd` and in `_NSGetArgv`. The same holds for `-i`, whose path never equals a scanned one, and for mount points under `--no-cross`. `PathBytes.TextOf` gives the text to use.

BL-926 asked the same for `snip list` and was merged into this task on 2026-12-24 (BL-928). Measured with eza 0.23.5 on Linux in BL-887 (never read its source, ADR-0003): with a file whose name is `b`, the byte 0xFF and `.txt`, `eza -1 <name>` lists it with exit 0, and `snip list -1 <name>` reports it as missing with exit 2, under every option. Entries of a listed directory with such names do not fail, but show U+FFFD. `Original/Fd/Snip.Fd.UnitLibrary/FdWalkedEntryForColour.cs` notes the same limit for `snip find`. What two ports need goes in `Shared/`.

## Acceptance criteria

- [x] On Linux, `snip disk -np` with a root named `d` + `FF`, and without a root inside it, lists what the pinned gdu lists.
- [x] On Linux, `-i` with such a path leaves out that directory and not one named with U+FFFD beside it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] A differential test on Linux compares such a file and such a directory as arguments of `snip list`, under `-1`, `-l` and `-T`, with eza byte for byte.

## Notes

- `touches` widened on 2026-12-24: `PathBytes` moved to the new shared library `Snip.UnixPaths` (ADR-0423), which changes a `using` line in most gdu
  projects, and eza's sorting, tree, code and metadata libraries all carry a path. No task in Doing named any of these.
- Measured on Linux by hand with the framework-dependent and the native AOT snip: 28 `snip disk` runs with such roots, `-i` paths and working directories answer as gdu
  6.0.0 (each byte that is not UTF-8 read as U+FFFD on both sides, BL-744), and `snip list` answers as eza but for the git columns, `-I` and message wording that
  `KnownDifferences.txt` names. In a chroot without `/proc` both report the path as missing. macOS was not run by hand.
- `snip find` has the same limit still. Its walk (`Snip.Walk`) reads names through .NET, so it needs more than one call to `ProcessArguments`.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f755c29a 2019fa6e 45a3a303 6ccb7178.
- 2026-12-24: Doing -> Done. snip disk roots and -i, and snip list FILE arguments, are read by their bytes on Linux and macOS
