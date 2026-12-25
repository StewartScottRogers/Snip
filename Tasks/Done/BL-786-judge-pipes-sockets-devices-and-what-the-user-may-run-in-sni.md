---
id: BL-786
title: Judge pipes, sockets, devices and what the user may run in snip find -t as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary/EntryFilter.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/FilterEntry.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/TypeFilter.cs, Original/Fd/Snip.Fd.Filters.UnitTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdTypeDifferentialTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, Documentation/Product/Upstreams/Fd.md, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-786 — Judge pipes, sockets, devices and what the user may run in snip find -t as fd does

## Goal

`snip find -t f`, `-t x`, `-t e`, `-t p`, `-t s`, `-t b` and `-t c` list the entries fd 10.5.2 lists on Linux and macOS, and `-t x` the ones it lists on Windows.

## Context

ADR-0018, ADR-0324. `FdEntryInspector` calls every entry that is no directory or link a file. Measured on fd 10.5.2 for Linux as an ordinary user:

- `-t p`, `-t s`, `-t b` and `-t c` list pipes, sockets and devices (with `-L` links to them too); snip lists nothing;
- `-t f` and `-t e` list no pipe, socket or device; snip lists them all;
- `-t x` lists only regular files the user running fd may execute: not a file of mode 610 the user owns, a pipe or a socket of mode 755. snip lists all three.
- on Windows `-t x` lists `run.exe` and a text file named `file`, but not `a.rs`; snip lists nothing. Measure which names count.

`UnixFdFileStatusReader` already reads an entry's kind. Read nothing more when no `-t` needs it.

## Acceptance criteria

- [x] Unit tests, run on the platform each case names, pin each case above.
- [x] A comparison with fd 10.5.2 for Linux on a tree holding a pipe, a socket, a device and links to them, with and without `-L`, shows no difference for each type; the command is in Notes.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-583.
- `touches` widened: the filters say what a `-t` asks and check the name first; the side-effect audit must know `faccessat` and an open for execution; fd's `faccess` crate needed its licence recorded. No other task in Doing names these files.
- The decision and what fd does on each platform are in ADR-0445. fd's Linux binary comes from `Get-UpstreamBinaries.ps1` in the container.
- The comparison with fd on Linux: `dotnet test Conformance/Fd/Snip.Conformance.Fd.IntegrationTests --filter "FullyQualifiedName~FdType"` with `SNIP_UPSTREAM_FD` set. As root its tree holds a block and a character device too.
- Speed, by strace on 300 files in 3 folders, before and after: no -t 334 and 334 status reads; `-t f` 934 and 634; `-t d` 934 and 334; a name and `-t f` 934 and 370. `-t x` adds one access check for each file.
- Fixed on the spot: `--changed-within` and `--changed-before` crashed at an entry whose status may not be read, and `-t l` left out a link in a folder that may only be listed.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 09965fcf cc07c402 245868ff.
- 2026-12-25: Doing -> Done. find -t matches fd 10.5.2 on Windows and Linux, as a user and as root; macOS waits for CI
