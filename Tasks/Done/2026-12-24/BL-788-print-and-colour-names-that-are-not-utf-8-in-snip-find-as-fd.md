---
id: BL-788
title: Print and colour names that are not UTF-8 in snip find as fd does on Linux and macOS
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-788 — Print and colour names that are not UTF-8 in snip find as fd does on Linux and macOS

## Goal

On Linux and macOS `snip find` prints a name that is not UTF-8 with fd 10.5.2's bytes, and colours and judges it as fd does.

## Context

ADR-0324. .NET reads such a name with U+FFFD in it and cannot find the file again. Measured on fd 10.5.2 for Linux with names holding the byte FF:

- to a pipe without colour fd writes the byte FF; snip writes U+FFFD, so `snip find -0 | xargs -0` cannot open the file;
- with `--color always` both write U+FFFD, but fd colours a link of such a name as a link and snip leaves it plain;
- `-t x` lists such a file in snip although it is not executable; fd does not list it.

ADR-0297 says how `snip disk` reads names by their bytes. If `Snip.Walk` must change, file that as its own task first.

## Acceptance criteria

- [x] BL-744 holds this task's work and criteria.

## Notes

- Found while finishing BL-583.

Merged into BL-744 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- Unit tests, run on Linux, pin the three cases to fd 10.5.2's bytes.
- Measure-CodeQuality.ps1 passes for every library changed.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 26e96c96.
- 2026-12-24: Doing -> Done. Not built: merged into BL-744 (ADR-0395, BL-928).
