---
id: BL-132
title: Port gdu's coloured terminal listing into Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/Colour]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-132 — Port gdu's coloured terminal listing into Snip.Gdu.Report

## Goal

Snip.Gdu.Report prints gdu 6.0.0's coloured listing when gdu would (stdout a terminal, no -c): the wider columns and colour escapes of print.go.

## Context

gdu's print.go (internal/stdout at v6.0.0, MIT) uses `%s %23s %s`, `%s %23s %25s %s` and `%20s %s` when UseColors is on, with fatih/color escapes (orange size, red count, blue directory, cyan symlink). BL-086 ported only the no-colour form (ADR-0058): TextListingFormatter and TextListingOptions in Snip.Gdu.Report.UnitLibrary/Text. Measure the binary on a terminal (or with forced colour) before pinning bytes; widen touches to TextListingFormatter.cs and TextListingOptions.cs when the colour form needs a flag there.

## Acceptance criteria

- [x] A unit test pins the coloured bytes of each of the listing kinds (children, -C, top files, depth, total) as measured from gdu 6.0.0.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Measured 2026-12-18 with the pinned v6.0.0 Linux release (`gdu_linux_amd64`) in WSL Ubuntu on a pseudo-terminal: `script -q -e -c "stty -onlcr; TERM=xterm-256color gdu --config-file <empty> -npa ..." /dev/null` (`stty -onlcr` keeps gdu's own `\n`). Escapes: `ESC[33;1m` size number, `ESC[31;1m` count number, `ESC[34;1m` directory, each ended `ESC[0;22m`; padding counts the escapes. `NO_COLOR`/`TERM=dumb` keep the wide columns without escapes. Recorded in ADR-0147.
- Added `Text/Colour`: `ColouredTextListingFormatter`, `ColouredSizeText`, `BoldColourText`; `TextListingFormatter.cs`/`TextListingOptions.cs` did not need widening. Wiring into `snip disk` is BL-308. Cyan symlink names wait for `--show-symlink-target` (ADR-0058).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 5e11de22 45a3a303.
- 2026-12-18: Doing -> Done. Snip.Gdu.Report prints gdu 6.0.0's coloured listing (all five kinds) byte for byte as measured on a pty
