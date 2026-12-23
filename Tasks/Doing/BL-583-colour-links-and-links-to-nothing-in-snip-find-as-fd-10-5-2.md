---
id: BL-583
title: Colour links and links to nothing in snip find as fd 10.5.2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-427]
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary/FdColourTable.cs, Original/Fd/Snip.Fd.Output.UnitLibrary/FdResultFormatter.cs, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-583 — Colour links and links to nothing in snip find as fd 10.5.2 does

## Goal

`snip find --color always` colours a symbolic link, followed or not, and a link whose target is missing with fd 10.5.2's bytes.

## Context

ADR-0020. `FdColourTable` reads only `di`, `fi`, `ex` and suffixes from `LS_COLORS`, so a link is coloured as a plain file.
Measured on fd 10.5.2 for Windows, `LS_COLORS` not set: a link to a file or directory is `\e[38;5;203mdl\e[0m`; a link to nothing, or
one of two links to each other, is `\e[48;5;203;38;5;16mbroken\e[0m`, with and without `-L`. With `-L` a link that can be followed takes its
target's colour. With `LS_COLORS=or=31:ln=36:mi=35:fi=32`, a link is 36 and a link to nothing 31.

## Acceptance criteria

- [ ] Unit tests in Snip.Fd.Output.UnitTests pin the colours of a link and of a link to nothing, from fd's own table and from `ln` and `or` in `LS_COLORS`, measured on fd 10.5.2.
- [ ] Unit tests in Snip.Fd.UnitTests pin `snip find --color always` on a link, a link to nothing and, with `-L`, a followed link.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Output.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-427.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: eb114df8 6822fbbc ba4c5528.
