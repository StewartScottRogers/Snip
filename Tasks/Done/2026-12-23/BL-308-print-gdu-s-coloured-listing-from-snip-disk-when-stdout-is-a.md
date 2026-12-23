---
id: BL-308
title: Print gdu's coloured listing from snip disk when stdout is a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-132]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Text/Colour/BoldColourText.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Devices/MountedDiskTableFormatter.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Text/Colour/BoldColourTextTests.cs, Original/Gdu/Snip.Gdu.Report.UnitTests/Devices/MountedDiskTableFormatterTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0294-snip-disk-colours-its-listing-at-a-terminal-as-gdu-does-and-writes-names-unchanged.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-308 — Print gdu's coloured listing from snip disk when stdout is a terminal

## Goal

`snip disk` prints gdu 6.0.0's coloured listing (ColouredTextListingFormatter) when standard output is a terminal and `-c`/`--no-color` is not given, and the plain listing otherwise, as gdu does.

## Context

BL-132 (ADR-0148) ported the coloured form into `Snip.Gdu.Report.UnitLibrary/Text/Colour`: `ColouredTextListingFormatter.Format(listing, options, colours)` with `BoldColourText.Escaped` (escapes) or `BoldColourText.Plain` (wide columns, no escapes: what gdu prints to a terminal when `NO_COLOR` is set or `TERM` is `dumb`). gdu's `cmd/gdu/app/settings.go` colours the stdout frontend when `!NoColor && Istty`. The hub needs a seam saying whether standard output is a terminal (so units stay testable), and reads `NO_COLOR` and `TERM` through `GduEnvironment`. The progress line gdu writes to a terminal without `-p` is separate work.

## Acceptance criteria

- [x] A unit test with standard output reported as a terminal pins the coloured bytes of `snip disk -npa <fixture>` (ADR-0148's measured form).
- [x] A unit test pins that `-c` on a terminal prints the plain listing, and that `NO_COLOR=1` on a terminal prints the wide columns without escapes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-22 (BL-280): `--show-disks -n` at a terminal is coloured too (measured): sizes bold yellow before the unit, the percentage bold red, padded to 20 and 16 characters with the escapes counted, while the heading keeps 9 and 5; `NO_COLOR` keeps the wide columns without escapes and `-c` gives the piped table. `MountedDiskTableFormatter` (`Snip.Gdu.Report/Devices`) prints only the piped form.

- 2026-12-23: `touches` widened to the disk table (its coloured form is this task too), the terminal differential tests and the documents; no other task in Doing touches gdu.
- 2026-12-23: found and filed: BL-730 (progress line), BL-731 (a name that is not UTF-8 drops its directory), BL-732 (names written raw, as gdu does), BL-728 (Windows console mode for the other commands).

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 3345959c 38fd5020 45a3a303.
- 2026-12-23: Doing -> Done. snip disk prints gdu's coloured listing and disk table at a terminal (ADR-0294); 21 pseudo-terminal cases match gdu on Linux
