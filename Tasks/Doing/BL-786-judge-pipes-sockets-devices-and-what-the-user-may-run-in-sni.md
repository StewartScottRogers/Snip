---
id: BL-786
title: Judge pipes, sockets, devices and what the user may run in snip find -t as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdEntryInspector.cs, Original/Fd/Snip.Fd.UnitLibrary/UnixFdFileStatusReader.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-23
completed:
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

- [ ] Unit tests, run on the platform each case names, pin each case above.
- [ ] A comparison with fd 10.5.2 for Linux on a tree holding a pipe, a socket, a device and links to them, with and without `-L`, shows no difference for each type; the command is in Notes.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-583.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 09965fcf cc07c402 245868ff.
