---
id: BL-308
title: Print gdu's coloured listing from snip disk when stdout is a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-132]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Gdu/Snip.Gdu.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-308 — Print gdu's coloured listing from snip disk when stdout is a terminal

## Goal

`snip disk` prints gdu 6.0.0's coloured listing (ColouredTextListingFormatter) when standard output is a terminal and `-c`/`--no-color` is not given, and the plain listing otherwise, as gdu does.

## Context

BL-132 (ADR-0148) ported the coloured form into `Snip.Gdu.Report.UnitLibrary/Text/Colour`: `ColouredTextListingFormatter.Format(listing, options, colours)` with `BoldColourText.Escaped` (escapes) or `BoldColourText.Plain` (wide columns, no escapes: what gdu prints to a terminal when `NO_COLOR` is set or `TERM` is `dumb`). gdu's `cmd/gdu/app/settings.go` colours the stdout frontend when `!NoColor && Istty`. The hub needs a seam saying whether standard output is a terminal (so units stay testable), and reads `NO_COLOR` and `TERM` through `GduEnvironment`. The progress line gdu writes to a terminal without `-p` is separate work.

## Acceptance criteria

- [ ] A unit test with standard output reported as a terminal pins the coloured bytes of `snip disk -npa <fixture>` (ADR-0148's measured form).
- [ ] A unit test pins that `-c` on a terminal prints the plain listing, and that `NO_COLOR=1` on a terminal prints the wide columns without escapes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-22 (BL-280): `--show-disks -n` at a terminal is coloured too (measured): sizes bold yellow before the unit, the percentage bold red, padded to 20 and 16 characters with the escapes counted, while the heading keeps 9 and 5; `NO_COLOR` keeps the wide columns without escapes and `-c` gives the piped table. `MountedDiskTableFormatter` (`Snip.Gdu.Report/Devices`) prints only the piped form.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3345959c 38fd5020 45a3a303.
